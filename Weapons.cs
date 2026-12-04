using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.Attributes;
using MotherBase.ActionFramework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace AbilityWheel;

// The second wheel, and switching weapons. The second wheel: hold the wheel button, then LB, and
// press Y/X/B/A (keyboard: the keys of slots 5-8). LB is the potion, which is hold-to-drink, so it
// can't be a tap-or-hold button of its own: by default it only opens the second wheel when pressed
// while the wheel button is already down. SecondButton can instead give the second wheel a button
// of its own, which works like the wheel button (a tap replays its action), except LB, whose tap
// can't drink: in that mode LB never drinks.
//
// A slot with a weapon switches to it. The weapon stays equipped, as if picked in the Equipment
// menu, and attacks stay on X. Equipping unloads the old weapon's assets and destroys its
// attachments (Inventory.EquipWeaponFromInventory -> UnequipWeaponInternal -> ItemData.UnloadRefs,
// ActiveItemData.OnUnequipItem), which the game itself only ever does from the paused menu. So a
// switch waits until every weapon action of Rose's is past its swing, and ends what's left of them
// first.
public partial class Wheel
{
    // A switch waits at most this long on one attack's swing (not counting while the attack
    // button is held: a charge lasts as long as the player wants), and this long overall.
    // Past either it's dropped, not forced.
    private const float WeaponWaitSeconds = 2f;
    private const float WeaponWaitMaxSeconds = 10f;

    private readonly WeaponItemData[] _slotWeapons = new WeaponItemData[SlotCount];
    private bool _pageOpen;            // the wheel that isn't the wheel button's own is held open
    private int _pendingWeaponSlot = -1;
    private WeaponItemData _waitingWeapon;
    private int _waitingSlot;
    private float _waitingSince;
    private float _waitClock;          // when the current blocking attack started counting
    private string _waitingAction;     // that attack's name
    private string _waitingFor;        // the same, with its frames, for the log
    private ActionInputState _attackState;

    // A button of the second wheel's own (SecondButton other than the wheel button then LB).
    private bool _weaponDown;
    private float _weaponDownAt;
    private int _weaponDownFrame;
    private readonly List<string> _weaponHeldBack = new();
    private bool _warnedSameButton;
    private bool _wheelTurned;   // TapToSwitch changed SwapWheels and the config file doesn't have it yet

    // The second wheel is on and has something to offer. Until then its button keeps its normal
    // action, LB included. A slot whose item the game unloaded with the room still counts.
    [HideFromIl2Cpp]
    private bool HasSecond
    {
        get
        {
            if (!Plugin.SecondWheel.Value)
                return false;
            for (int slot = PerWheel; slot < SlotCount; slot++)
            {
                if (_slotItems[slot] is not null)
                    return true;
            }
            return false;
        }
    }

    // A combination (default: the wheel button, then LB): its second button, while the second wheel
    // is on, has something to offer and isn't the wheel button itself.
    [HideFromIl2Cpp]
    private ButtonControl PageButton()
    {
        var (held, pressed) = Bindings.SecondCombo();
        if (Merged || held == null || held != Plugin.Modifier.Value || pressed == Plugin.Modifier.Value || !HasSecond)
            return null;
        return PadButton(pressed);
    }

    // The second wheel's own button, if it has one and something to offer.
    [HideFromIl2Cpp]
    private ButtonControl SecondButton()
    {
        var (held, name) = Bindings.SecondCombo();
        if (Merged || held != null || !HasSecond)
            return null;
        if (name == Plugin.Modifier.Value)
        {
            if (!_warnedSameButton)
                Plugin.Logger.LogWarning($"[wheel] the second wheel's button is the wheel button ({name}): second wheel off");
            _warnedSameButton = true;
            return null;
        }
        _warnedSameButton = false;
        return PadButton(name);
    }

    // Default mode: the second wheel closes when either button is let go. LB stays held back from
    // the game until it's released (see LetThrough), so letting go of the wheel button first never
    // drinks a potion. Own button: the second wheel is open while it's held, unless the wheel
    // button was pressed after it.
    [HideFromIl2Cpp]
    private void TrackPage()
    {
        var button = SecondButton();
        bool down = button != null && button.isPressed;
        if (down != _weaponDown)
        {
            _weaponDown = down;
            if (down)
            {
                _weaponDownAt = Time.unscaledTime;
                _weaponDownFrame = Time.frameCount;
                RefreshSlots();
            }
            else
            {
                // LB's own action is the hold-to-drink potion, which a tap can't do.
                EndHold(_weaponHeldBack, _weaponDownAt, _weaponDownFrame, Bindings.SecondCombo().Pressed != "leftShoulder");
            }
        }
        if (Merged)
        {
            _pageOpen = false;
            return;
        }
        if (Bindings.SecondCombo().Held == null)
        {
            bool open = _weaponDown && (!_modifierDown || _weaponDownFrame > _modifierDownFrame);
            if (open != _pageOpen)
                Plugin.Logger.LogDebug($"[wheel] second wheel {(open ? "open" : "closed")}");
            _pageOpen = open;
            return;
        }

        var page = PageButton();
        bool pressed = page != null && page.wasPressedThisFrame && _modifierDown && !MenuOpen && GameplayInputActive();
        if (Plugin.TapToSwitch.Value)
        {
            _pageOpen = false;
            if (pressed)
                TurnWheel();
            return;
        }
        if (!_pageOpen)
        {
            // Also opened here: a second button the game has no action on never reaches LetThrough.
            if (pressed)
            {
                _pageOpen = true;
                _lastWheelPressFrame = Time.frameCount;
                Plugin.Logger.LogDebug("[wheel] second wheel open");
            }
            return;
        }
        if (page == null || !page.isPressed || !_modifierDown)
        {
            _pageOpen = false;
            Plugin.Logger.LogDebug("[wheel] second wheel closed");
        }
    }

    // TapToSwitch: the wheel button's wheel becomes the other one and stays. That is what
    // SwapWheels says, so the setting itself is turned, and the settings page shows it. Written to
    // the config file when the wheel button is let go rather than here, in the middle of a fight.
    [HideFromIl2Cpp]
    private void TurnWheel()
    {
        bool save = Plugin.Settings.SaveOnConfigSet;
        Plugin.Settings.SaveOnConfigSet = false;
        try
        {
            Plugin.SwapWheels.Value = !Plugin.SwapWheels.Value;
        }
        finally
        {
            Plugin.Settings.SaveOnConfigSet = save;
        }
        _wheelTurned = true;
        _lastWheelPressFrame = Time.frameCount;
        // What was just used no longer decides which wheel shows.
        _usedUntil = 0f;
        Plugin.Logger.LogInfo($"[wheel] turned: the wheel button now opens the {(Swapped ? "second" : "first")} wheel");
    }

    [HideFromIl2Cpp]
    private void SaveWheelTurn()
    {
        if (!_wheelTurned)
            return;
        _wheelTurned = false;
        try
        {
            long before = System.Diagnostics.Stopwatch.GetTimestamp();
            Plugin.Settings.Save();
            Plugin.Logger.LogDebug($"[perf] settings file written in {Ms(before, System.Diagnostics.Stopwatch.GetTimestamp()):0.0} ms");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"[wheel] the turned wheel wasn't saved: {e.Message}");
        }
    }

    [HideFromIl2Cpp]
    private void RequestWeapon(int slot)
    {
        RefreshSlots();
        var weapon = _slotWeapons[slot];
        if (weapon == null)
        {
            Plugin.Logger.LogInfo($"[weapon] {SlotName(slot)}: no weapon in this slot");
            return;
        }
        if (Cards.Same(weapon, Inventory.GetEquippedWeapon()))
        {
            if (_waitingWeapon != null)
                Plugin.Logger.LogInfo($"[weapon] {_waitingWeapon.itemID} dropped: {weapon.itemID} is already equipped");
            _waitingWeapon = null;
            Plugin.Logger.LogDebug($"[weapon] {SlotName(slot)} {weapon.itemID}: already equipped");
            WatchFrames("no switch (already equipped)");
            return;
        }
        _waitingWeapon = weapon;
        _waitingSlot = slot;
        _waitingSince = _waitClock = Time.unscaledTime;
        _waitingAction = null;
        _waitingFor = null;
        NoteUse(slot, true);
        UpdateWeaponSwitch();
    }

    [HideFromIl2Cpp]
    private void UpdateWeaponSwitch()
    {
        if (_waitingWeapon == null)
            return;
        var inventory = Inventory;
        string what = $"{SlotName(_waitingSlot)} {_waitingWeapon.itemID}";
        float waited = Time.unscaledTime - _waitingSince;
        if (Cards.Same(inventory.GetEquippedWeapon(), _waitingWeapon))
        {
            Plugin.Logger.LogInfo($"[weapon] {what}: equipped some other way meanwhile");
            _waitingWeapon = null;
            return;
        }

        var recovering = new List<ActionInstance>();
        string busy = SwingingWeaponAction(recovering, out string busyName);
        if (busy != null)
        {
            float now = Time.unscaledTime;
            if (busyName != _waitingAction || AttackHeld())
                _waitClock = now;
            if (busyName != _waitingAction)
                Plugin.Logger.LogDebug($"[weapon] {what} waits for {busy}");
            _waitingAction = busyName;
            _waitingFor = busy;
            if (now - _waitClock < WeaponWaitSeconds && waited < WeaponWaitMaxSeconds)
                return;
            Plugin.Logger.LogInfo($"[weapon] {what} dropped: {busy} after {waited:0.0}s");
            _waitingWeapon = null;
            return;
        }

        // An attack past its chainable frame is only its recovery pose (Whip Attack3 runs to frame
        // 99 but is chainable from 37). The game's CancelWithMovementFeature ends it the same way
        // when the player moves.
        foreach (var action in recovering)
        {
            Plugin.Logger.LogInfo(
                $"[weapon] {what}: ending {action.data.name} at frame {action.frameInfo.integerFrame} " +
                $"(chainable from {action.data.chainableFrame})");
            _actor.StopAction(_entity, action, null);
        }

        var previous = inventory.GetEquippedWeapon();
        var weapon = Cards.Live<WeaponItemData>(_waitingWeapon);
        if (weapon == null)
        {
            Plugin.Logger.LogInfo($"[weapon] {what} dropped: the game unloaded it and it can't be loaded again");
            _waitingWeapon = null;
            return;
        }
        // A weapon of the wheel stays loaded when it is taken off (Warm.cs).
        bool keep = KeepsItemsLoaded && InWheel(previous);
        long before = System.Diagnostics.Stopwatch.GetTimestamp();
        KeepLoaded = keep;
        try
        {
            inventory.EquipWeaponFromInventory(weapon);
        }
        finally
        {
            KeepLoaded = false;
        }
        double equipMs = Ms(before, System.Diagnostics.Stopwatch.GetTimestamp());
        bool ok = Cards.Same(inventory.GetEquippedWeapon(), _waitingWeapon);
        Plugin.Logger.LogInfo(
            $"[weapon] {what} {(ok ? "equipped" : "NOT equipped")}, was {previous?.itemID ?? "none"}" +
            (_waitingAction != null ? $" (waited {waited:0.00}s, last for {_waitingAction})" : ""));
        WatchFrames($"switch to {_waitingWeapon.itemID} (the game's equip call took {equipMs:0.0} ms" +
            $"{(keep ? "" : ", the weapon taken off was unloaded")})");
        NoteEquip(previous, weapon, keep);
        _waitingWeapon = null;
        NoteUse(_waitingSlot, true);   // again from here, so the new weapon can be seen
        if (Plugin.TraceActions.Value)
            _traceUntil = Time.unscaledTime + TraceSeconds;
    }

    // Weapon attack actions are named after the weapon family ("WeaponTwoHandedBase_Attack1_Prepare",
    // "WeaponWhipTier1_Attack3"), not after the item ID. Returns the first one still before its
    // chainable frame (the swing itself); the ones past it go into recovering.
    [HideFromIl2Cpp]
    private string SwingingWeaponAction(List<ActionInstance> recovering, out string blockingName)
    {
        blockingName = null;
        var active = _actor.activeActions;
        for (int i = 0; i < active.Count; i++)
        {
            var action = active[i];
            var data = action?.data;
            string name = data?.name;
            if (name == null || !name.StartsWith("Weapon", StringComparison.Ordinal))
                continue;
            int frame = action.frameInfo.integerFrame;
            if (data.chainableFrame > 0 && frame >= data.chainableFrame)
            {
                recovering.Add(action);
                continue;
            }
            blockingName = name;
            return $"{name} (frame {frame}, chainable from {data.chainableFrame})";
        }
        return null;
    }

    // Attack is held (X / left mouse button), as the game's charge features read it.
    [HideFromIl2Cpp]
    private bool AttackHeld()
    {
        if (_attackState == null)
        {
            foreach (var state in _input.data.inputStates)
            {
                if (state?.input?.action?.name == "AttackPrimary")
                    _attackState = state.state;
            }
            if (_attackState == null)
                return false;
        }
        return _input.GetInputState(_attackState).isDown;
    }

    [HideFromIl2Cpp]
    private void ForgetWeapons()
    {
        _pageOpen = false;
        _weaponDown = false;
        _weaponHeldBack.Clear();
        _attackState = null;
        _pendingWeaponSlot = -1;
        _waitingWeapon = null;
        ForgetLoaded();
    }

    // Which wheel the HUD shows when it shows one: in a menu the one a slot button would fill, in
    // gameplay the wheel button's own, and the other one while it's open, a weapon switch on it
    // waits, or one of its slots was just used.
    [HideFromIl2Cpp]
    private int ShownWheel
    {
        get
        {
            if (MenuOpen)
                return _menuWheel;
            int main = MainWheel;
            if (_pageOpen)
                return 1 - main;
            if (_waitingWeapon != null)
                return _waitingSlot / PerWheel;
            return Time.unscaledTime < _usedUntil ? _usedWheel : main;
        }
    }
}
