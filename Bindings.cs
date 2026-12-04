using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;

namespace AbilityWheel;

// The buttons and keys the wheel uses, checked together: a slot on the wheel button or the second
// wheel's button, two slots of one wheel on the same button, two slot keys on one key, or a slot on
// the D-pad while the D-pad switches cards and weapons would make a press ambiguous. Belmont UI
// 0.4's binding rows ask Check before taking a press, and refuse it with the reason. Any other
// change that breaks the rules (the plain lists of Belmont UI 0.3) is undone at once, so the menu
// shows the old value again, with a warning in the log. A config file edited by hand is only
// reported; the first matching slot wins there.
internal static class Bindings
{
    internal enum Trouble { None, InUse, WheelFirst, NotAllowed }

    private static readonly Dictionary<ConfigEntryBase, object> Last = new();
    // Slots this session moved off the D-pad when the D-pad started switching, with where from and
    // where to: they go back when it stops.
    private static readonly Dictionary<ConfigEntry<string>, (string From, string To)> MovedOffDpad = new();
    private static bool _busy;

    private static IEnumerable<ConfigEntryBase> Watched()
    {
        yield return Plugin.Modifier;
        yield return Plugin.SecondWheel;
        yield return Plugin.SecondButton;
        yield return Plugin.MergedWheels;
        yield return Plugin.DpadCycle;
        foreach (var entry in Plugin.SlotButtons)
            yield return entry;
        foreach (var entry in Plugin.SlotKeys)
            yield return entry;
    }

    internal static void Watch()
    {
        Remember();
        var (trouble, problem) = Problem(null, null);
        if (trouble != Trouble.None)
            Plugin.Logger.LogWarning($"[buttons] in the config file: {problem}");
        // Keys are free text now: one that isn't a key does nothing.
        foreach (var entry in Plugin.SlotKeys.Append(Plugin.AssignKey))
        {
            if (!Keys.Known(entry.Value.Trim()))
                Plugin.Logger.LogWarning($"[buttons] {entry.Definition.Key} = '{entry.Value}' isn't a key name (examples: Digit1, F, LeftShift, Numpad1, Mouse4)");
        }
        Plugin.Settings.SettingChanged += (_, args) => OnChanged(args.ChangedSetting);
    }

    // For a binding row: what's wrong with giving entry this value, everything else as it is.
    internal static Trouble Check(ConfigEntryBase entry, string value) => Problem(entry, value).Trouble;

    private static void Remember()
    {
        foreach (var entry in Watched())
            Last[entry] = entry.BoxedValue;
    }

    private static void OnChanged(ConfigEntryBase changed)
    {
        if (_busy || !Last.ContainsKey(changed))
            return;
        _busy = true;
        try
        {
            if (changed == Plugin.MergedWheels)
            {
                MoveSecondSlots(Plugin.MergedWheels.Value);
                // The second wheel's toggle is hidden while merged, so it can't be left off.
                if (Plugin.MergedWheels.Value)
                    Plugin.SecondWheel.Value = true;
            }
            if (changed == Plugin.DpadCycle)
                MoveSlotsOffDpad(Plugin.DpadCycle.Value != Plugin.CycleOff);
            // A combination follows the wheel button it starts with.
            if (changed == Plugin.Modifier && SecondCombo() is { Held: { } held } combo &&
                held == (string)Last[Plugin.Modifier] && Plugin.SecondButton.Value != Plugin.WheelThenLB)
                Plugin.SecondButton.Value = Plugin.Modifier.Value + "+" + combo.Pressed;
            var (trouble, problem) = Problem(null, null);
            if (trouble == Trouble.None)
            {
                Remember();
                return;
            }
            foreach (var entry in Watched())
                entry.BoxedValue = Last[entry];
            Plugin.Logger.LogWarning($"[buttons] {changed.Definition.Key} not changed: {problem}");
        }
        finally
        {
            _busy = false;
        }
    }

    // Merged, the second wheel's slots can't share the face buttons with the first's: the ones
    // still on their default buttons move to the D-pad (to the right stick while the D-pad
    // switches cards and weapons), and back when the wheels are split again.
    private static void MoveSecondSlots(bool merged)
    {
        var away = Plugin.DpadCycle.Value != Plugin.CycleOff ? Plugin.StickButtons : Plugin.DpadButtons;
        var from = merged ? Plugin.FaceButtons : away;
        var to = merged ? away : Plugin.FaceButtons;
        for (int i = 0; i < Wheel.PerWheel; i++)
        {
            var entry = Plugin.SlotButtons[Wheel.PerWheel + i];
            if (entry.Value == from[i])
                entry.Value = to[i];
        }
    }

    // While the D-pad switches cards and weapons no slot can be on it: each one there moves to the
    // same direction of the right stick, or to that direction's face button (up is Y) if a slot
    // already has the stick's. One that can't move either way stays: Problem then refuses the
    // change. They go back to the D-pad when the switching is turned off again, if they are still
    // where they were put (only the ones moved here, in this session).
    private static void MoveSlotsOffDpad(bool cycling)
    {
        if (!cycling)
        {
            foreach (var pair in MovedOffDpad)
            {
                int slot = Array.IndexOf(Plugin.SlotButtons, pair.Key);
                if (pair.Key.Value == pair.Value.To && Free(pair.Value.From, slot))
                    pair.Key.Value = pair.Value.From;
            }
            MovedOffDpad.Clear();
            return;
        }
        for (int slot = 0; slot < Plugin.SlotButtons.Length; slot++)
        {
            var entry = Plugin.SlotButtons[slot];
            int direction = Array.IndexOf(Plugin.DpadButtons, entry.Value);
            if (direction < 0)
                continue;
            string to = Free(Plugin.StickButtons[direction], slot) ? Plugin.StickButtons[direction]
                : Free(Plugin.FaceButtons[direction], slot) ? Plugin.FaceButtons[direction]
                : null;
            if (to == null)
                continue;
            Plugin.Logger.LogInfo($"[buttons] the D-pad switches cards and weapons: {entry.Definition.Key} moved from {Name(entry.Value)} to {Name(to)}");
            MovedOffDpad[entry] = (entry.Value, to);
            entry.Value = to;
        }
    }

    // No other slot that can be live along with this one has the button: a slot of its wheel, or
    // any slot with the wheels on one button.
    private static bool Free(string control, int slot)
    {
        bool merged = Plugin.MergedWheels.Value && Plugin.SecondWheel.Value;
        for (int other = 0; other < Plugin.SlotButtons.Length; other++)
        {
            if (other != slot && (merged || other / Wheel.PerWheel == slot / Wheel.PerWheel) &&
                Plugin.SlotButtons[other].Value == control)
                return false;
        }
        return true;
    }

    // The second wheel's button: one button of its own (Held null), or a combination whose held
    // part must be the wheel button, like the default, the wheel button then LB.
    // "wheelButtonThenLB", from 1.5 and older and from the plain list on Belmont UI 0.3, means that
    // default.
    internal static (string Held, string Pressed) SecondCombo() => Combo(Plugin.SecondButton.Value, Plugin.Modifier.Value);

    private static (string Held, string Pressed) Combo(string value, string wheel)
    {
        value = (value ?? "").Trim();
        if (value == Plugin.WheelThenLB)
            return (wheel, "leftShoulder");
        int plus = value.IndexOf('+');
        return plus < 0 ? (null, value) : (value.Substring(0, plus), value.Substring(plus + 1));
    }

    // Buttons that can hold a wheel open: not the face buttons or the D-pad (slots and Move), not
    // Start (the menu), not a stick.
    internal static bool CanHoldWheel(string control) => Array.IndexOf(Plugin.ModifierChoices, control) >= 0;

    private static string SecondWheelButton(Func<ConfigEntryBase, object> value)
    {
        if ((bool)value(Plugin.MergedWheels) || !(bool)value(Plugin.SecondWheel))
            return null;
        string wheel = (string)value(Plugin.Modifier);
        var (held, pressed) = Combo((string)value(Plugin.SecondButton), wheel);
        if ((held != null && held != wheel) || pressed == wheel)
            return null;
        return pressed;
    }

    // From 1.5's "wheelButtonThenLB" to the combination itself, for the binding row to show.
    internal static void Migrate()
    {
        if (Plugin.SecondButton.Value != Plugin.WheelThenLB)
            return;
        Plugin.SecondButton.Value = Plugin.Modifier.Value + "+leftShoulder";
        Plugin.Logger.LogInfo($"[buttons] second wheel button: {Plugin.WheelThenLB} is now {Plugin.SecondButton.Value}");
    }

    // Each entry's value, or the candidate for the one being checked. A new wheel button carries
    // the second wheel's combination along, as OnChanged does.
    private static Func<ConfigEntryBase, object> V(ConfigEntryBase candidate, string value) => entry =>
    {
        if (entry == candidate)
            return value;
        if (candidate == Plugin.Modifier && entry == Plugin.SecondButton && SecondCombo() is { Held: { } held } combo &&
            held == Plugin.Modifier.Value && Plugin.SecondButton.Value != Plugin.WheelThenLB)
            return value + "+" + combo.Pressed;
        return entry.BoxedValue;
    };

    private static (Trouble Trouble, string Message) Problem(ConfigEntryBase candidate, string candidateValue)
    {
        var value = V(candidate, candidateValue);
        string wheel = (string)value(Plugin.Modifier);
        if (!CanHoldWheel(wheel))
            return (Trouble.NotAllowed, $"{Name(wheel)} can't be the wheel button");
        bool second = (bool)value(Plugin.SecondWheel);
        bool merged = (bool)value(Plugin.MergedWheels) && second;
        if (second && !merged)
        {
            var (held, pressed) = Combo((string)value(Plugin.SecondButton), wheel);
            if (held != null && held != wheel)
                return (Trouble.WheelFirst, $"the second wheel button's combination must start with the wheel button ({Name(wheel)})");
            if (!CanHoldWheel(pressed))
                return (Trouble.NotAllowed, $"{Name(pressed)} can't be the second wheel's button");
            if (pressed == wheel)
                return (Trouble.InUse, $"the second wheel's button can't be the wheel button ({Name(wheel)})");
        }
        string secondButton = SecondWheelButton(value);
        bool cycling = (string)value(Plugin.DpadCycle) != Plugin.CycleOff;

        var seen = new Dictionary<string, string>();
        string Overlap(ConfigEntry<string>[] slots, int wheelIndex, string kind, bool keepSeen, bool buttons)
        {
            if (!keepSeen)
                seen.Clear();
            for (int slot = wheelIndex * Wheel.PerWheel; slot < (wheelIndex + 1) * Wheel.PerWheel; slot++)
            {
                string control = (string)value(slots[slot]);
                string what = $"{kind} {slot + 1}";
                if (buttons && control == wheel)
                    return $"{what} is on the wheel button ({Name(control)})";
                if (buttons && control == secondButton)
                    return $"{what} is on the second wheel's button ({Name(control)})";
                if (buttons && cycling && control.StartsWith("dpad/", StringComparison.Ordinal))
                    return $"{what} is on the D-pad ({Name(control)}), which switches cards and weapons (DpadCycle)";
                if (seen.TryGetValue(control, out var other))
                    return $"{what} and {other} are both on {Name(control)}";
                seen[control] = what;
            }
            return null;
        }

        // Keys need no hold, so all 8 of them are live at once.
        string overlap = Overlap(Plugin.SlotButtons, 0, "slot", false, true) ??
            (second ? Overlap(Plugin.SlotButtons, 1, "slot", merged, true) : null) ??
            Overlap(Plugin.SlotKeys, 0, "the key of slot", false, false) ??
            (second ? Overlap(Plugin.SlotKeys, 1, "the key of slot", true, false) : null);
        return overlap == null ? (Trouble.None, null) : (Trouble.InUse, overlap);
    }

    // For the log.
    internal static string Name(string control) => control switch
    {
        "buttonNorth" => "Y",
        "buttonWest" => "X",
        "buttonEast" => "B",
        "buttonSouth" => "A",
        "dpad/up" => "D-pad up",
        "dpad/left" => "D-pad left",
        "dpad/right" => "D-pad right",
        "dpad/down" => "D-pad down",
        "rightStick/up" => "Right stick up",
        "rightStick/left" => "Right stick left",
        "rightStick/right" => "Right stick right",
        "rightStick/down" => "Right stick down",
        "leftShoulder" => "LB",
        "rightShoulder" => "RB",
        "leftTrigger" => "LT",
        "rightTrigger" => "RT",
        "leftStickPress" => "L3",
        "rightStickPress" => "R3",
        "select" => "View",
        _ => control,
    };
}
