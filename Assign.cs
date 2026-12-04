using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace AbilityWheel;

// Putting cards (Tarot menu) and weapons (Equipment menu) on the wheel, where L3 is free. Any of
// the 8 slots takes either. While a slot is being chosen, the menu's own actions on those buttons
// and keys are switched off so the press only assigns; they come back once it's released.
//
// With the wheels on one button every slot has a button of its own, and both wheels show. Apart,
// both wheels use the same four buttons: the menu shows one wheel (the first in the Tarot menu, the
// second in the Equipment menu, where each kept its items before 1.9), and the second wheel's
// button turns to the other one while a slot is being chosen. The 8 keyboard keys always differ.
public partial class Wheel
{
    // From the game's Player_InputBindings: face buttons, Esc, tabs (Q/E, LB/RB) and sub-tabs
    // (1/3, LT/RT), which double as keyboard slot keys, and navigation, for slots on the D-pad.
    internal static readonly (string Map, string Action)[] BlockedWhileAssigning =
    {
        ("UI", "Validate"), ("UI", "Close"), ("UI", "GameMenuClose"), ("UI", "MenuContextualValidate"),
        ("UI", "MenuContextualCancel"), ("UI", "MenuContextualReset"), ("UI", "Map_PlaceMarker"),
        ("UI", "Map_Interact"), ("UI", "Map_UpperMap"), ("UI", "PreviousTab"), ("UI", "NextTab"),
        ("UI", "PreviousSubTab"), ("UI", "NextSubTab"), ("UI", "OpenInventory"), ("Menu", "OpenInventory"),
        ("UI", "Navigate"), ("UI", "NavigateUp"), ("UI", "NavigateDown"), ("UI", "NavigateLeft"), ("UI", "NavigateRight"),
    };

    private InventorySpellMenuManager _spellsMenu;
    private InventoryWeaponMenuManager _weaponsMenu;
    private bool _assigning;
    private ItemData _assignCard;
    private bool _assignWeapon;    // it is a weapon, from the Equipment menu
    private int _menuKind;         // 0 no menu, 1 Tarot, 2 Equipment
    private int _menuWheel;        // the wheel the menu shows and, with the wheels apart, a slot button fills
    private bool _waitFaceRelease;
    private readonly List<InputAction> _blockedUiActions = new();

    private MenuPrompts _spellPrompts;
    private MenuPrompts _weaponPrompts;
    private bool _nativePrompts;    // the open menu's own footer shows the wheel's prompts
    private bool _promptsBroken;    // it can't: the HUD's plain hint line does, for the session

    [HideFromIl2Cpp]
    internal void OnSpellsMenuOpened(InventorySpellMenuManager menu) => _spellsMenu = menu;

    [HideFromIl2Cpp]
    internal void OnWeaponsMenuOpened(InventoryWeaponMenuManager menu) => _weaponsMenu = menu;

    [HideFromIl2Cpp]
    internal bool BlocksMenuClicks => _assigning || _waitFaceRelease;

    [HideFromIl2Cpp]
    private bool SpellsMenuOpen =>
        _spellsMenu != null && _spellsMenu.opened && _spellsMenu.gameObject.activeInHierarchy;

    [HideFromIl2Cpp]
    private bool WeaponsMenuOpen =>
        _weaponsMenu != null && _weaponsMenu.opened && _weaponsMenu.gameObject.activeInHierarchy;

    [HideFromIl2Cpp]
    private bool MenuOpen => SpellsMenuOpen || WeaponsMenuOpen;

    // The highlighted card or weapon, if the player owns it.
    [HideFromIl2Cpp]
    private ItemData Highlighted =>
        SpellsMenuOpen ? _spellsMenu.selectedInventoryItemSlot?._item
        : WeaponsMenuOpen ? _weaponsMenu.selectedInventoryItemSlot?._item
        : null;

    // In the menus every slot has an input of its own with the wheels on one button, and with the
    // keyboard, which has a key for each: both wheels show then, and any slot can be picked.
    [HideFromIl2Cpp]
    private static bool AllSlotsInMenu => Merged || (Keys.KeyboardMode && Plugin.SecondWheel.Value);

    // With the wheels apart: the button that turns the menu to the other wheel while a slot is
    // being chosen, the second wheel's own (LB by default). None when it would be L3, which cancels.
    [HideFromIl2Cpp]
    private static ButtonControl OtherWheelButton(out string control)
    {
        control = null;
        if (Merged || !Plugin.SecondWheel.Value)
            return null;
        string pressed = Bindings.SecondCombo().Pressed;
        if (pressed == "leftStickPress" || pressed == Plugin.Modifier.Value)
            return null;
        var button = PadButton(pressed);
        if (button != null)
            control = pressed;
        return button;
    }

    [HideFromIl2Cpp]
    private void UpdateAssign()
    {
        var pad = Gamepad.current;
        // Each menu opens on the wheel its items went to before any slot took either kind.
        int kind = SpellsMenuOpen ? 1 : WeaponsMenuOpen ? 2 : 0;
        if (kind != _menuKind)
        {
            _menuKind = kind;
            _menuWheel = kind == 2 && Plugin.SecondWheel.Value ? 1 : 0;
        }
        if (_menuWheel == 1 && !Plugin.SecondWheel.Value)
            _menuWheel = 0;

        if (_waitFaceRelease)
        {
            if (!AnyAssignInputHeld(pad))
            {
                _waitFaceRelease = false;
                UnblockUi();
            }
            return;
        }

        if (kind == 0)
        {
            if (_assigning)
                EndAssign("the menu closed");
            return;
        }

        bool assignPressed = (pad != null && pad.leftStickButton.wasPressedThisFrame) || Keys.Pressed(Plugin.AssignKey.Value);
        if (!_assigning)
        {
            if (assignPressed)
                StartAssign(Highlighted, kind == 2);
            return;
        }

        // Slot keys first: the assign key may also be a slot key. On the gamepad, the buttons of the
        // wheel that shows, or of both when every slot has its own.
        bool both = Merged;
        for (int slot = 0; slot < SlotCount; slot++)
        {
            if (!SlotInUse(slot))
                continue;
            bool shown = both || slot / PerWheel == _menuWheel;
            if ((shown && (PadButton(Plugin.SlotButtons[slot].Value)?.wasPressedThisFrame ?? false)) ||
                Keys.Pressed(Plugin.SlotKeys[slot].Value))
            {
                Assign(slot);
                return;
            }
        }
        var other = OtherWheelButton(out _);
        if (other != null && other.wasPressedThisFrame)
        {
            _menuWheel = 1 - _menuWheel;
            PlayMenuSound(MenuSound.Pick);
            Plugin.Logger.LogDebug($"[assign] turned to the {(_menuWheel == 1 ? "second" : "first")} wheel");
            return;
        }
        if (assignPressed || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
            EndAssign("cancelled");
    }

    [HideFromIl2Cpp]
    private void StartAssign(ItemData card, bool weapon)
    {
        if (card == null)
        {
            Plugin.Logger.LogInfo("[assign] nothing highlighted");
            return;
        }
        // The Equipment menu also lists weapons not found yet.
        if (weapon && !Inventory.HasItemInInventoryOrEquipped(card))
        {
            Plugin.Logger.LogInfo($"[assign] {card.itemID}: not owned");
            return;
        }
        BlockUi(BlockedWhileAssigning);
        _assigning = true;
        _assignCard = card;
        _assignWeapon = weapon;
        // An item already on the wheel shows where it is.
        int had = SlotHolding(card.itemID);
        if (had >= 0 && (had < PerWheel || Plugin.SecondWheel.Value))
            _menuWheel = had / PerWheel;
        PlayMenuSound(MenuSound.Pick);
        Plugin.Logger.LogInfo($"[assign] {card.itemID}: waiting for a slot button");
    }

    [HideFromIl2Cpp]
    private static int SlotHolding(string id) =>
        Array.FindIndex(Plugin.Slots, s => string.Equals(s.Value.Trim(), id, StringComparison.OrdinalIgnoreCase));

    [HideFromIl2Cpp]
    private void EndAssign(string reason)
    {
        Plugin.Logger.LogInfo($"[assign] {_assignCard?.itemID ?? "-"} not assigned: {reason}");
        if (MenuOpen)
            PlayMenuSound(MenuSound.Cancel);
        _assigning = false;
        _assignCard = null;
        if (AnyAssignInputHeld(Gamepad.current))
            _waitFaceRelease = true;
        else
            UnblockUi();
    }

    // The item goes into the slot; what was there goes to the slot the item came from, if it was
    // on the wheel already (the two trade places), and off the wheel otherwise.
    [HideFromIl2Cpp]
    private void Assign(int slot)
    {
        var slots = Plugin.Slots;
        string id = _assignCard.itemID;
        string old = slots[slot].Value.Trim();
        int had = SlotHolding(id);

        string note = "";
        if (had == slot)
        {
            note = " (already there)";
        }
        else
        {
            if (had >= 0)
            {
                slots[had].Value = old;   // saves the config file
                note = $", {SlotName(had)} now {(old.Length == 0 ? "empty" : old)}";
            }
            slots[slot].Value = id;
        }

        Plugin.Logger.LogInfo($"[assign] {SlotName(slot)} = {id}{note}");
        PlayMenuSound(MenuSound.Place);
        _assigning = false;
        _assignCard = null;
        _menuWheel = slot / PerWheel;   // a key can fill the wheel that wasn't showing
        _waitFaceRelease = true;   // unblock the menu once the slot button is up
        RefreshSlots();
    }

    private enum MenuSound { Pick, Place, Cancel }

    // The open menu's own sounds: moving onto an item for "Add to wheel", equipping for a slot
    // taken, leaving the inventory for a cancel. They follow the game's sound volume.
    [HideFromIl2Cpp]
    private void PlayMenuSound(MenuSound sound)
    {
        try
        {
            bool played;
            if (_assignWeapon && _weaponsMenu != null)
                played = Play(sound == MenuSound.Pick ? _weaponsMenu.onSelectItemSfx
                    : sound == MenuSound.Place ? _weaponsMenu.equipWeaponSfx : _weaponsMenu.onCloseInventorySfx);
            else if (_spellsMenu != null)
                played = Play(sound == MenuSound.Pick ? _spellsMenu.onSelectItemSfx
                    : sound == MenuSound.Place ? _spellsMenu.onEquipSpellSfx : _spellsMenu.onCloseInventorySfx);
            else
                return;
            Plugin.Logger.LogDebug($"[assign] sound {sound}: {(played ? "played" : "the menu has none set")}");
        }
        catch (Exception e)
        {
            Plugin.Logger.LogDebug($"[assign] menu sound failed: {e.Message}");
        }
    }

    [HideFromIl2Cpp]
    private static bool Play(FMODUnity.EventReference sound)
    {
        if (sound.IsNull)
            return false;
        FMODUnity.RuntimeManager.PlayOneShot(sound, Vector3.zero);
        return true;
    }

    // Only actions that are on, so unblocking restores exactly what was there.
    [HideFromIl2Cpp]
    private void BlockUi((string Map, string Action)[] blocked)
    {
        _blockedUiActions.Clear();
        var asset = _input?.data?.moveInput?.asset;
        if (asset == null)
        {
            Plugin.Logger.LogWarning("[assign] menu controls not found, menu buttons stay active");
            return;
        }
        foreach (var (mapName, actionName) in blocked)
        {
            var action = asset.FindActionMap(mapName, false)?.FindAction(actionName, false);
            if (action != null && action.enabled)
            {
                action.Disable();
                _blockedUiActions.Add(action);
            }
        }
    }

    // Not while their map is off (menu closed): the game turns them on with the map.
    [HideFromIl2Cpp]
    private void UnblockUi()
    {
        foreach (var action in _blockedUiActions)
        {
            if (action.actionMap != null && action.actionMap.enabled)
                action.Enable();
        }
        _blockedUiActions.Clear();
    }

    [HideFromIl2Cpp]
    private void CancelAssign()
    {
        _assigning = false;
        _assignCard = null;
        _waitFaceRelease = false;
        UnblockUi();
    }

    // What a press picks while a slot is being chosen: the keys or button icons of the wheel that
    // shows, or of both when both do.
    [HideFromIl2Cpp]
    private string SlotInputs(bool keyboard, string separator)
    {
        bool both = AllSlotsInMenu;
        var parts = new List<string>();
        for (int slot = 0; slot < SlotCount; slot++)
        {
            if (!SlotInUse(slot) || (!both && slot / PerWheel != _menuWheel))
                continue;
            parts.Add(keyboard ? Keys.Label(Plugin.SlotKeys[slot].Value) : Glyphs.Tag(Plugin.SlotButtons[slot].Value));
        }
        return string.Join(separator, parts);
    }

    // "Add to wheel (L3)", or "Choose a slot (Y)(X)(B)(A)", "Other wheel (LB)" and "Cancel (L3)",
    // in the open menu's footer, next to the game's own prompts.
    [HideFromIl2Cpp]
    private void UpdateMenuPrompts(bool inMenu)
    {
        _nativePrompts = false;
        if (!inMenu || _promptsBroken)
            return;
        try
        {
            bool spellsMenu = SpellsMenuOpen;
            var prompts = spellsMenu ? _spellPrompts : _weaponPrompts;
            if (prompts == null || !prompts.Alive)
            {
                prompts = MenuPrompts.Create(spellsMenu ? _spellsMenu.transform : _weaponsMenu.transform, 3);
                if (prompts == null)
                {
                    _promptsBroken = true;
                    return;
                }
                if (spellsMenu)
                    _spellPrompts = prompts;
                else
                    _weaponPrompts = prompts;
            }

            bool keyboard = Keys.KeyboardMode;
            string assign = keyboard ? Keys.Label(Plugin.AssignKey.Value) : Glyphs.Tag("leftStickPress");
            if (_assigning)
            {
                // Several keys share one key cap, as the game's own "W/S/A/D".
                prompts.Set(0, Texts.Get(Texts.ChooseSlot), SlotInputs(keyboard, keyboard ? "/" : ""), keyboard);
                // The keyboard has a key for each of the 8 slots, so it never needs the other wheel.
                string other = null;
                bool canTurn = !keyboard && OtherWheelButton(out other) != null;
                prompts.Set(1, canTurn ? Texts.Get(Texts.OtherWheel) : null, canTurn ? Glyphs.Tag(other) : null, false);
                prompts.Set(2, Texts.Get(Texts.Cancel), keyboard ? "Esc" : assign, keyboard);
            }
            else
            {
                // The Armoury also lists weapons not found yet, which can't go on the wheel.
                var card = Highlighted;
                bool canAdd = card != null && (spellsMenu || Inventory.HasItemInInventoryOrEquipped(card));
                prompts.Set(0, canAdd ? Texts.Get(Texts.AddToWheel) : null, assign, keyboard);
                prompts.Set(1, null, null, false);
                prompts.Set(2, null, null, false);
            }
            _nativePrompts = true;
        }
        catch (Exception e)
        {
            _promptsBroken = true;
            Plugin.Logger.LogWarning($"[prompt] the footer prompts failed, showing the plain hint line instead: {e}");
        }
    }

    // The plain line the HUD shows when the game's footer can't carry the prompts.
    [HideFromIl2Cpp]
    private string MenuHint()
    {
        bool keyboard = Keys.KeyboardMode;
        if (_assigning)
        {
            string turn = !keyboard && OtherWheelButton(out string other) != null
                ? $"      {Texts.Get(Texts.OtherWheel)}  {Glyphs.Tag(other)}" : "";
            return $"{Texts.Get(Texts.ChooseSlot)}  {SlotInputs(keyboard, " ")}{turn}      {Texts.Get(Texts.Cancel)}  {(keyboard ? "Esc" : Glyphs.Tag("leftStickPress"))}";
        }
        return Highlighted == null ? "" :
            $"{Texts.Get(Texts.AddToWheel)}  {(keyboard ? Keys.Label(Plugin.AssignKey.Value) : Glyphs.Tag("leftStickPress"))}";
    }

    [HideFromIl2Cpp]
    private static bool AnyAssignInputHeld(Gamepad pad)
    {
        for (int slot = 0; slot < SlotCount; slot++)
        {
            if ((PadButton(Plugin.SlotButtons[slot].Value)?.isPressed ?? false) || Keys.Held(Plugin.SlotKeys[slot].Value))
                return true;
        }
        if (OtherWheelButton(out _)?.isPressed ?? false)
            return true;
        return Keys.Held(Plugin.AssignKey.Value) || (Keyboard.current?.escapeKey.isPressed ?? false);
    }
}
