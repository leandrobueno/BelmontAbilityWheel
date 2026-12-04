using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace AbilityWheel;

[BepInPlugin(Guid, "Ability Wheel", Version)]
[BepInDependency(MenuGlue.LibGuid, BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BasePlugin
{
    public const string Guid = "leandrobueno.abilitywheel";
    public const string Version = "1.9.0";

    // Input System control names.
    internal static readonly string[] ModifierChoices =
        { "rightShoulder", "leftShoulder", "rightTrigger", "leftTrigger", "leftStickPress", "rightStickPress", "select" };
    // The second wheel: the wheel button then LB (the default), or a button of its own.
    internal const string WheelThenLB = "wheelButtonThenLB";
    internal static readonly string[] SecondButtonChoices =
    {
        WheelThenLB, "rightShoulder", "leftShoulder", "rightTrigger", "leftTrigger", "leftStickPress", "rightStickPress",
        "select",
    };
    // Gamepad buttons a wheel slot can use, as Input System control paths on a gamepad.
    internal static readonly string[] FaceButtons = { "buttonNorth", "buttonWest", "buttonEast", "buttonSouth" };
    internal static readonly string[] DpadButtons = { "dpad/up", "dpad/left", "dpad/right", "dpad/down" };
    // The right stick pushed in a direction counts as a button.
    internal static readonly string[] StickButtons = { "rightStick/up", "rightStick/left", "rightStick/right", "rightStick/down" };
    internal static readonly string[] SlotButtonChoices =
    {
        "buttonNorth", "buttonWest", "buttonEast", "buttonSouth", "dpad/up", "dpad/left", "dpad/right", "dpad/down",
        "rightStick/up", "rightStick/left", "rightStick/right", "rightStick/down",
        "leftShoulder", "rightShoulder", "leftTrigger", "rightTrigger", "leftStickPress", "rightStickPress",
    };
    // DpadCycle.
    internal const string CycleOff = "Off";
    internal const string CycleWhileHeld = "WhileHeld";
    internal const string CycleAlways = "Always";

    internal static ManualLogSource Logger;
    internal static ConfigFile Settings;
    internal static ConfigEntry<string> Modifier;
    internal static ConfigEntry<float> TapSeconds;
    internal static ConfigEntry<bool> MergedWheels;
    internal static ConfigEntry<bool> SwapWheels;
    internal static ConfigEntry<bool> NoHold;
    internal static ConfigEntry<string> DpadCycle;
    internal static ConfigEntry<bool> SelectOnly;
    // Slots 1-8: the first wheel's four, then the second wheel's. The config keys keep the names
    // they had while the first wheel only took cards and the second only weapons.
    internal static ConfigEntry<string>[] Slots;         // what is in each slot: a card's or a weapon's ID
    internal static ConfigEntry<string>[] SlotButtons;
    internal static ConfigEntry<string>[] SlotKeys;
    internal static ConfigEntry<string> AssignKey;
    internal static ConfigEntry<bool> SecondWheel;
    internal static ConfigEntry<string> SecondButton;
    internal static ConfigEntry<bool> TapToSwitch;
    internal static ConfigEntry<bool> AutoFillSlots;
    internal static ConfigEntry<bool> KeepHomeCard;
    internal static ConfigEntry<string> StayEquipped;
    internal static ConfigEntry<string> HudVisibility;
    internal static ConfigEntry<string> ButtonLabels;
    internal static ConfigEntry<bool> FollowGameHud;
    internal static ConfigEntry<float> HudOpacity;
    internal static ConfigEntry<float> HudScale;
    internal static ConfigEntry<float> HudOffsetX;
    internal static ConfigEntry<float> HudOffsetY;
    internal static ConfigEntry<float> WheelGap;
    internal static ConfigEntry<bool> TraceActions;

    // Listed rather than found with Assembly.GetTypes(): UniverseLib 1.5.1 (bundled with
    // BepInExConfigManager) puts a Harmony finalizer on Assembly.GetTypes, and calling it then
    // crashed the runtime here ("Internal CLR error" in MonoMod's CompileMethodHook).
    private static readonly System.Type[] PatchClasses =
    {
        typeof(FilterActionInput), typeof(FilterMoveInput), typeof(FilterAimInput), typeof(SpellHeldByWheel),
        typeof(SpellsMenuOpened),
        typeof(NoEquipWhileAssigning), typeof(WeaponsMenuOpened), typeof(NoWeaponEquipWhileAssigning),
        typeof(HomeCardInSaves), typeof(KeepWeaponLoaded),
    };

    public override void Load()
    {
        Logger = Log;
        Settings = Config;
        const int per = Wheel.PerWheel;
        const string anyItem =
            "the ID of a card (for example CursedFireBall, BoomerangCross, FireSeismicWave or PetrifyingRay) or of a " +
            "weapon (for example WeaponOneHandedTier2 or WeaponSpearTier4). The IDs of what you own are listed in " +
            "BepInEx\\LogOutput.log ([cards] owned, [weapons] owned).\n" +
            "Easier: in the Tarot or Equipment menu, highlight a card or weapon, click L3 (keyboard: AssignKey) and " +
            "press the slot's button.";

        Modifier = Config.Bind("Controls", "Modifier", "rightShoulder",
            new ConfigDescription(
                "The gamepad button to hold for the wheel (rightShoulder is RB / R1).\n" +
                "Whatever this button normally does still happens when you tap it, on release.",
                new AcceptableValueList<string>(ModifierChoices)));
        TapSeconds = Config.Bind("Controls", "TapSeconds", 0.3f,
            new ConfigDescription(
                "Releasing the modifier within this many seconds, without casting, counts as a tap " +
                "and does the button's normal action (Interact for RB).",
                new AcceptableValueRange<float>(0.05f, 2f)));
        MergedWheels = Config.Bind("Controls", "MergedWheels", false,
            "On: holding the wheel button shows both wheels side by side, each with its own 4 slot buttons (when " +
            "this is turned on, slots 5 to 8 still on Y/X/B/A move to the D-pad). All 8 slot buttons must differ, " +
            "and WeaponButton doesn't apply.");
        SwapWheels = Config.Bind("Controls", "SwapWheels", false,
            "On: the wheel button alone opens the second wheel (slots 5 to 8), and the second wheel's button (by " +
            "default the wheel button, then LB) opens the first. Off: the other way round. Only applies once a slot " +
            "of the second wheel is filled, and not with MergedWheels.");
        NoHold = Config.Bind("Controls", "SlotsWithoutHolding", false,
            "On: slot buttons on the D-pad or the right stick work at once, without holding the wheel button. " +
            "Slots on other buttons still need the hold. Works best with MergedWheels and one wheel on the D-pad, " +
            "the other on the right stick; with the wheels apart, a button both wheels use goes to the wheel " +
            "button's own wheel. The game's own use of those inputs is then off on the gamepad: the D-pad no " +
            "longer moves Rose (the left stick does), and the right stick no longer moves the camera.");
        DpadCycle = Config.Bind("Controls", "DpadCycle", CycleOff,
            new ConfigDescription(
                "The D-pad turns to the previous / next card on the wheel (up / down; your spell button casts it) " +
                "and to the previous / next weapon on the wheel (left / right), as in games with quick slots.\n" +
                "Off, WhileHeld (only while the wheel button is held) or Always (the D-pad then no longer moves " +
                "Rose; the left stick does).\n" +
                "No slot can be on the D-pad while this is on: when it is turned on, slots on the D-pad move to " +
                "the right stick.",
                new AcceptableValueList<string>(CycleOff, CycleWhileHeld, CycleAlways)));
        SlotButtons = new ConfigEntry<string>[Wheel.SlotCount];
        for (int slot = 0; slot < per; slot++)
        {
            SlotButtons[slot] = Config.Bind("Controls", $"SlotButton{slot + 1}", FaceButtons[slot],
                new ConfigDescription(
                    $"Gamepad button for slot {slot + 1} (first wheel) while the wheel button is held: it casts the " +
                    "slot's card or switches to its weapon. rightStick/up, /left, /right and /down are the right " +
                    "stick pushed that way.",
                    new AcceptableValueList<string>(SlotButtonChoices)));
            SlotButtons[per + slot] = Config.Bind("Controls", $"WeaponSlotButton{slot + 1}", FaceButtons[slot],
                new ConfigDescription(
                    $"Gamepad button for slot {per + slot + 1} (second wheel) while the second wheel is open. (The " +
                    "name is from when this wheel only took weapons.)",
                    new AcceptableValueList<string>(SlotButtonChoices)));
        }

        Slots = new ConfigEntry<string>[Wheel.SlotCount];
        SlotKeys = new ConfigEntry<string>[Wheel.SlotCount];
        for (int slot = 0; slot < per; slot++)
        {
            Slots[slot] = Config.Bind("Cards", "Slot" + Wheel.SlotLabels[slot], "",
                $"What is in slot {slot + 1} (first wheel; its gamepad button is SlotButton{slot + 1}): {anyItem}");
            SlotKeys[slot] = Config.Bind("Keyboard", "SlotKey" + Wheel.SlotLabels[slot], "Digit" + (slot + 1),
                $"Keyboard key for slot {slot + 1}: it casts the slot's card or switches to its weapon. No hold needed " +
                "on keyboard. Any key, by its Input System name (Digit1, F, LeftShift, Numpad1, F5...), or Mouse4 / " +
                "Mouse5 for the mouse side buttons. A key the game also uses does both things.");
        }
        AssignKey = Config.Bind("Keyboard", "AssignKey", "F",
            "In the Tarot or Equipment menu: puts the highlighted card or weapon on the wheel (then press a " +
            "slot key). The gamepad uses L3. Any key the menus don't use themselves (they use Q, E, 1, 3, R, " +
            "Enter, Space, Backspace, Delete, Alt, Esc, Tab, WASD and the arrows).");

        SecondWheel = Config.Bind("Weapons", "WeaponPage", true,
            "The second wheel: four more slots (5 to 8), for cards or weapons. Hold its button (see WeaponButton) " +
            "and press a slot's button. Nothing changes until one of its slots is filled. (This section's names " +
            "are from when the second wheel only took weapons.)");
        SecondButton = Config.Bind("Weapons", "WeaponButton", WheelThenLB,
            "The gamepad button for the second wheel, as an Input System control name, or two joined by + " +
            "(hold the first, then press the second).\n" +
            "wheelButtonThenLB (default) or <wheel button>+leftShoulder, e.g. rightShoulder+leftShoulder: hold the " +
            "wheel button, then also hold LB. LB pressed on its own (or before the wheel button) is still the " +
            "potion. A combination must start with the wheel button.\n" +
            "One button (rightShoulder, leftShoulder, rightTrigger, leftTrigger, leftStickPress, rightStickPress or " +
            "select): hold it on its own and press a slot's button, like the wheel button for the first wheel; a " +
            "tap still does the button's normal action. leftShoulder (LB) is the exception: the potion is " +
            "hold-to-drink, so with LB here, LB never drinks a potion (handy with a relic that blocks potions). " +
            "With both buttons held, the slot buttons go to the one pressed last. It can't be the wheel button.");
        TapToSwitch = Config.Bind("Weapons", "TapToSwitch", false,
            "For a WeaponButton that is a combination (the default, the wheel button then LB).\n" +
            "On: while the wheel button is held, a tap of the combination's second button turns the wheel to the " +
            "other one, and it stays there until the next tap, also after the wheel button is let go and the next " +
            "time you play (SwapWheels follows it). So only one button is ever held with a slot's button.\n" +
            "Off: the other wheel is open while both buttons are held.");
        for (int slot = 0; slot < per; slot++)
        {
            Slots[per + slot] = Config.Bind("Weapons", "Slot" + Wheel.SlotLabels[slot], "",
                $"What is in slot {per + slot + 1} (second wheel; its gamepad button is WeaponSlotButton{slot + 1}): " +
                anyItem);
            SlotKeys[per + slot] = Config.Bind("Keyboard", "WeaponKey" + Wheel.SlotLabels[slot], "Digit" + (per + slot + 1),
                $"Keyboard key for slot {per + slot + 1}. Any key, as for slots 1 to 4.");
        }

        AutoFillSlots = Config.Bind("Cards", "AutoFillSlots", true,
            "Fill empty slots of the first wheel with owned cards that aren't on the wheel yet.");
        KeepHomeCard = Config.Bind("Cards", "KeepHomeCard", true,
            "On: the card equipped in the Tarot menu stays equipped. A wheel card is only equipped " +
            "while its own spell plays, then your card goes back on.\n" +
            "Off: the last card cast from the wheel stays equipped, so your spell button casts it again.\n" +
            "Cards with passives or arcana tasks that need the card equipped only count it while it's on.");
        SelectOnly = Config.Bind("Cards", "SelectOnly", false,
            "On: the button of a slot with a card only equips the card, as if picked in the Tarot menu; your spell " +
            "button then casts it. Off: the slot's button casts the card at once. KeepHomeCard has nothing to do " +
            "while this is on.");

        StayEquipped = Config.Bind("Cards", "StayEquipped", "PocketMirror",
            "With KeepHomeCard: cards whose effect stays out in the world, vanishes when the card is " +
            "unequipped, and leaves nothing running on Rose (Mirror Walk's mirror, card ID PocketMirror). " +
            "After a wheel cast they stay equipped until their next cast (the follow-up: teleporting to the " +
            "mirror) has played, you press Y, cast another card from the wheel, or the game saves. " +
            "Card IDs, separated by commas. (Wheel of Chaos doesn't need this: its wheels keep an action " +
            "running on Rose, which already keeps the card on.)");

        HudVisibility = Config.Bind("Display", "HudVisibility", "Always",
            new ConfigDescription(
                "When to show the wheel in the bottom-right corner during gameplay: Always, " +
                "WhileHeld (only while the modifier is held) or Never.",
                new AcceptableValueList<string>("Always", "WhileHeld", "Never")));
        ButtonLabels = Config.Bind("Display", "ButtonLabels", "Always",
            new ConfigDescription(
                "When to show each slot's button (Y/X/B/A, or its key after using the keyboard): Always, " +
                "WhileHeld (only while the modifier is held) or Never. Always shown while putting a card or " +
                "weapon on the wheel, since they say which slot a press picks.",
                new AcceptableValueList<string>("Always", "WhileHeld", "Never")));
        FollowGameHud = Config.Bind("Display", "FollowGameHud", true,
            "Fade the wheel out while the game's own HUD (health and mana, top left) is hidden, for example " +
            "by the HUD Auto Hide mod. Holding the modifier, assigning a card and the Tarot menu always show it.");
        HudOpacity = Config.Bind("Display", "HudOpacity", 1f,
            new ConfigDescription("Opacity of the wheel's tiles (1 = solid).", new AcceptableValueRange<float>(0.2f, 1f)));
        HudScale = Config.Bind("Display", "HudScale", 1f,
            new ConfigDescription("Size of the wheel's tiles.", new AcceptableValueRange<float>(0.5f, 2f)));
        HudOffsetX = Config.Bind("Display", "HudOffsetX", 48f,
            new ConfigDescription("Distance from the right edge of the screen, in pixels at 1080p.",
                new AcceptableValueRange<float>(0f, 1600f)));
        HudOffsetY = Config.Bind("Display", "HudOffsetY", 48f,
            new ConfigDescription("Distance from the bottom edge of the screen, in pixels at 1080p.",
                new AcceptableValueRange<float>(0f, 800f)));
        WheelGap = Config.Bind("Display", "WheelGap", 0f,
            new ConfigDescription(
                "How far apart the two wheels are when both show (MergedWheels). 0: side by side. 1: the second " +
                "wheel on the left side of the screen, as far from the left edge as the first wheel is from the " +
                "right edge. Anything between: that share of the way there.",
                new AcceptableValueRange<float>(0f, 1f)));

        TraceActions = Config.Bind("Debug", "TraceActions", false,
            "Log the actions Rose starts and stops for a few seconds after each cast, weapon switch or Y press " +
            "([trace] in BepInEx\\LogOutput.log). For checking how a card or weapon behaves on the wheel.");

        Bindings.Watch();
        MenuGlue.Register();
        AddComponent<Wheel>();

        // One patch class at a time, so one that fails (after a game update, say) only turns off
        // its own feature instead of every patch after it.
        var harmony = new Harmony(Guid);
        foreach (var type in PatchClasses)
        {
            try
            {
                harmony.CreateClassProcessor(type).Patch();
                if (type == typeof(KeepWeaponLoaded))
                    Wheel.CanKeepLoaded = true;
            }
            catch (System.Exception e)
            {
                Log.LogError($"[patch] {type.Name} failed, that part of the mod is off: {e}");
            }
        }
        Log.LogInfo($"Ability Wheel loaded (hold {Modifier.Value} + a slot's button" +
            (!SecondWheel.Value ? ")"
                : MergedWheels.Value ? ", the same button for the second wheel)"
                : $", {SecondButton.Value} for the second wheel)"));
    }
}
