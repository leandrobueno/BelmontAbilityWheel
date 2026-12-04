using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using T = System.Collections.Generic.Dictionary<string, string>;

namespace AbilityWheel;

// One setting as Belmont UI's settings page shows it, with its texts in the game's languages
// (Texts*.cs).
internal sealed class SettingRow
{
    internal ConfigEntryBase Entry;
    // "bool", "float" or "enum"; "pad" and "key" are buttons and keys, a press-to-bind row on Belmont
    // UI 0.4 and a list (Values) before it; "header" starts a section.
    internal string Kind;
    internal T Label, Hint;
    internal T BindHint;    // the hint of the press-to-bind row, when it says more than Hint
    internal bool Combos;   // the press-to-bind row also takes "held+pressed"
    internal bool AnyControl;      // the press-to-bind row takes every control of its device, not just Values
    internal string[] Reserved;    // except these
    // Apart: only means something with each wheel on its own button. Merged: only with both on one.
    internal enum When { Always, Apart, Merged }
    internal When Shown;
    internal float Min, Max, Step;
    internal string Format;
    internal string[] Values;
    internal T[] Choices;   // per value; null: the value names below are shown in every language

    private string[] _names;

    internal string LabelEn => Texts.Resolve(Label, "en");
    internal string HintEn => Texts.Resolve(Hint, "en");
    internal string[] ChoicesEn => ChoiceNames("en");

    internal string[] ChoiceNames(string locale) =>
        Choices != null ? Array.ConvertAll(Choices, c => Texts.Resolve(c, locale)) : _names;

    internal SettingRow WithNames(string[] names)
    {
        _names = names;
        return this;
    }
}

internal static class SettingRows
{
    private static readonly string[] ShowValues = { "Always", "WhileHeld", "Never" };
    private static readonly string[] CycleValues = { Plugin.CycleOff, Plugin.CycleWhileHeld, Plugin.CycleAlways };

    // Wheel visuals first, then the gamepad, then the keyboard.
    internal static List<SettingRow> All()
    {
        var shown = new[] { Texts.Always, Texts.WhileHeld, Texts.Never };
        var rows = new List<SettingRow>
        {
            Header(Texts.HeaderWheel),
            Choice(Plugin.HudVisibility, Texts.ShowWheel, Texts.ShowWheelHint, ShowValues, shown),
            Toggle(Plugin.FollowGameHud, Texts.FadeWithHud, Texts.FadeWithHudHint),
            Choice(Plugin.ButtonLabels, Texts.ButtonLabels, Texts.ButtonLabelsHint, ShowValues, shown),
            Slider(Plugin.HudOpacity, Texts.Opacity, Texts.OpacityHint, 0.2f, 1f, 0.05f, "{0:0%}"),
            Slider(Plugin.HudScale, Texts.Size, Texts.SizeHint, 0.5f, 2f, 0.05f, "{0:0.00}x"),
            Slider(Plugin.HudOffsetX, Texts.RightEdge, Texts.PixelsHint, 0f, 1600f, 8f, "{0:0}"),
            Slider(Plugin.HudOffsetY, Texts.BottomEdge, Texts.PixelsHint, 0f, 800f, 8f, "{0:0}"),
            Toggle(Plugin.KeepHomeCard, Texts.PinY, Texts.PinYHint),
            Toggle(Plugin.SelectOnly, Texts.SelectOnly, Texts.SelectOnlyHint),

            Header(Texts.HeaderGamepad),
            Pad(Plugin.Modifier, Texts.WheelButton, Texts.WheelButtonHint, Plugin.ModifierChoices, Texts.WheelButtonBindHint)
                .WithNames(Array.ConvertAll(Plugin.ModifierChoices, Bindings.Name)),
            Toggle(Plugin.MergedWheels, Texts.Merged, Texts.MergedHint),
        };
        // Both wheels only show together on one button.
        var gap = Slider(Plugin.WheelGap, Texts.Gap, Texts.GapHint, 0f, 1f, 0.05f, "{0:0%}");
        gap.Shown = SettingRow.When.Merged;
        rows.Add(gap);
        rows.Add(Toggle(Plugin.NoHold, Texts.NoHold, Texts.NoHoldHint));
        rows.Add(Choice(Plugin.DpadCycle, Texts.DpadCycle, Texts.DpadCycleHint, CycleValues,
            new[] { Texts.Off, Texts.WhileHeld, Texts.Always }));
        var secondWheel = Toggle(Plugin.SecondWheel, Texts.SecondWheel, Texts.SecondWheelHint);
        secondWheel.Shown = SettingRow.When.Apart;
        rows.Add(secondWheel);
        var swap = Toggle(Plugin.SwapWheels, Texts.SwapWheels, Texts.SwapWheelsHint);
        swap.Shown = SettingRow.When.Apart;
        rows.Add(swap);

        var secondButtons = new T[Plugin.SecondButtonChoices.Length];
        secondButtons[0] = Texts.WheelThenLB;
        for (int i = 1; i < secondButtons.Length; i++)
            secondButtons[i] = new T { ["en"] = Bindings.Name(Plugin.SecondButtonChoices[i]) };
        var secondButton = Pad(Plugin.SecondButton, Texts.SecondButton, Texts.SecondButtonHint, Plugin.SecondButtonChoices,
            Texts.SecondButtonBindHint);
        secondButton.Choices = secondButtons;
        secondButton.Combos = true;
        secondButton.Shown = SettingRow.When.Apart;
        rows.Add(secondButton);
        var tapToSwitch = Toggle(Plugin.TapToSwitch, Texts.TapToSwitch, Texts.TapToSwitchHint);
        tapToSwitch.Shown = SettingRow.When.Apart;
        rows.Add(tapToSwitch);

        string[] buttonNames = Array.ConvertAll(Plugin.SlotButtonChoices, Bindings.Name);
        for (int slot = 0; slot < Wheel.SlotCount; slot++)
        {
            rows.Add(Pad(Plugin.SlotButtons[slot], Texts.Format(Texts.SlotButton, Number(slot)),
                slot < Wheel.PerWheel ? Texts.SlotButtonHint : Texts.Slot2ButtonHint, Plugin.SlotButtonChoices)
                .WithNames(buttonNames));
        }

        // Any key can be bound by pressing it. The lists are for Belmont UI 0.3, which only has
        // lists: a key set some other way is added, so the list can show it.
        rows.Add(Header(Texts.HeaderKeyboard));
        string[] slotKeys = WithCurrent(Keys.SlotKeyChoices, Plugin.SlotKeys);
        string[] keyNames = slotKeys.Select(KeyName).ToArray();
        var slotKeyBindHint = Texts.Join(Texts.SlotKeyHint, Texts.AnyKey);
        for (int slot = 0; slot < Wheel.SlotCount; slot++)
        {
            rows.Add(Key(Plugin.SlotKeys[slot], Texts.Format(Texts.SlotKey, Number(slot)), Texts.SlotKeyHint,
                slotKeys, slotKeyBindHint).WithNames(keyNames));
        }
        string[] assignKeys = WithCurrent(Keys.AssignKeyChoices, new[] { Plugin.AssignKey });
        var assignKey = Key(Plugin.AssignKey, Texts.AssignKey, Texts.AssignKeyHint, assignKeys,
            Texts.Join(Texts.AssignKeyHint, Texts.AnyMenuKey)).WithNames(assignKeys.Select(KeyName).ToArray());
        assignKey.Reserved = Keys.MenuKeys;
        rows.Add(assignKey);

        return rows;
    }

    // Slots are numbered 1-8 on the page (the first wheel's four, then the second's); the config
    // keeps its Y/X/B/A names.
    private static string Number(int slot) => (slot + 1).ToString();

    private static SettingRow Toggle(ConfigEntryBase entry, T label, T hint) =>
        new() { Entry = entry, Kind = "bool", Label = label, Hint = hint };

    private static SettingRow Slider(ConfigEntryBase entry, T label, T hint, float min, float max, float step,
        string format) =>
        new() { Entry = entry, Kind = "float", Label = label, Hint = hint, Min = min, Max = max, Step = step, Format = format };

    private static SettingRow Choice(ConfigEntryBase entry, T label, T hint, string[] values, T[] choices = null) =>
        new() { Entry = entry, Kind = "enum", Label = label, Hint = hint, Values = values, Choices = choices };

    private static SettingRow Pad(ConfigEntryBase entry, T label, T hint, string[] values, T bindHint = null) =>
        new() { Entry = entry, Kind = "pad", Label = label, Hint = hint, BindHint = bindHint, Values = values };

    private static SettingRow Key(ConfigEntryBase entry, T label, T hint, string[] values, T bindHint) =>
        new() { Entry = entry, Kind = "key", Label = label, Hint = hint, BindHint = bindHint, Values = values, AnyControl = true };

    private static string[] WithCurrent(string[] choices, IEnumerable<ConfigEntry<string>> entries) =>
        choices.Concat(entries.Select(e => e.Value.Trim()).Where(Keys.Known)).Distinct().ToArray();

    private static SettingRow Header(T title) => new() { Kind = "header", Label = title };

    private static string KeyName(string key) =>
        key.StartsWith("Mouse", StringComparison.Ordinal) ? "Mouse " + key.Substring(5) : Keys.Label(key);
}
