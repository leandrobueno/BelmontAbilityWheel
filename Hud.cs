using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using RedWine.ResourceManagement;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;
using GameResources = RedWine.ResourceManagement.ResourceManager;

namespace AbilityWheel;

internal sealed class Hud
{
    private const float Tile = 96f;
    private const float Gap = 8f;

    private const float Border = 3f;
    private static readonly float Tip = Tile / Mathf.Sqrt(2f) - 12f;   // letter and cost, from the center
    private const float SpikeDrop = 16f;   // the gold card's cost, moved down off its top spike
    private const float ClusterGap = 40f;  // between the two wheels, side by side
    // The 4 diamonds of a wheel touch edge to edge, apart by Gap.
    private static readonly float D = (Tile + Gap) / Mathf.Sqrt(2f);    // from the wheel's center to a diamond's
    private static readonly float Half = D + Tile / Mathf.Sqrt(2f);     // from the wheel's center to a diamond's outer tip
    private static readonly float Side = 2f * Half;

    // What the HUD shows: one wheel (turning between the two dips the tiles), both side by side,
    // or only what Rose holds, a weapon and a card (the D-pad view).
    internal enum View { First, Second, Both, Held }
    // The D-pad view's two tiles, of the first cluster's four: the left and the right one.
    internal const int HeldWeaponSlot = 1;
    internal const int HeldCardSlot = 2;

    private const float FadeOutSeconds = 0.3f;   // from solid to hidden, when the game HUD fades
    // The wheel fades and grows in when it appears, fades out when it goes, dips when it turns
    // from one wheel to the other, and eases into its held size.
    private const float ShowSeconds = 0.14f;
    private const float HideSeconds = 0.2f;
    private const float PageSeconds = 0.16f;
    private const float HeldSeconds = 0.09f;
    private const float AppearScale = 0.93f;
    private const float HeldScale = 1.08f;
    private const float PageDip = 0.2f;

    private static readonly Color TileColor = new(0.07f, 0.05f, 0.09f, 1f);
    private static readonly Color FrameColor = new(0.02f, 0.01f, 0.03f, 1f);
    private static readonly Color GoldColor = new(0.78f, 0.6f, 0.3f, 1f);      // the Y card
    private static readonly Color ActiveColor = new(0.4f, 0.65f, 0.95f, 1f);   // a StayEquipped card that is out
    private static readonly Color GrayedIcon = new(0.25f, 0.25f, 0.25f, 1f);
    // The game's own slot art (Art), as the Equipment and Arcanas menus draw it.
    private static readonly Color DimFrame = new(0.55f, 0.55f, 0.55f, 1f);
    private static readonly Color RimColor = new(0.55f, 0.78f, 1f, 1f);       // blue rim of a StayEquipped card that is out
    private static readonly Color MaskColor = new(0.085f, 0.085f, 0.085f, 0.063f);   // as the relic slots' icon mask
    private static readonly Color BackdropColor = new(0.55f, 0.55f, 0.55f, 1f);       // a weapon icon's blurred colours
    private const int SoftEdge = 6;   // pixels over which a weapon icon's square edge fades into its backdrop
    // A weapon's full illustration is a tall card: narrower than the diamond, so its length fits,
    // with its sides faded into the blur of its own colours.
    private const float PictureWidth = 0.72f;   // of the diamond mask
    private const int PictureEdge = 14;
    private static readonly Color[] LetterColors =   // Y, X, B, A as on an Xbox pad
    {
        new(1f, 0.8f, 0.2f), new(0.35f, 0.6f, 1f), new(1f, 0.35f, 0.35f), new(0.45f, 0.85f, 0.35f),
    };

    private sealed class Slot
    {
        internal GameObject Root;
        internal Image[] Frame;           // plain tiles
        internal Image Diamond;           // native art: the frame, plus a blue rim and gold spikes
        internal Image Rim;
        internal Image Spikes;
        internal Image Icon;
        internal RawImage Backdrop;       // native art, weapons: the picture's blurred colours behind it
        internal RawImage Picture;        // native art, weapons: the full illustration, instead of Icon
        internal RenderTexture PictureTexture;
        internal RectMask2D IconEdge;     // the icon's rect, with soft edges for weapons
        internal TextMeshProUGUI Letter;
        internal TextMeshProUGUI Name;
        internal TextMeshProUGUI Cost;
        internal ItemData Card;           // a spell card or a weapon
        internal int State = -1;           // to touch the UI only on changes
    }

    private readonly GameObject _canvas;
    private readonly RectTransform _canvasRect;
    private readonly RectTransform _panel;
    private readonly CanvasGroup _group;
    // 0-3: the wheel shown alone, or the first of two; 4-7: the second wheel, left of it when both show.
    private readonly Slot[] _slots = new Slot[8];
    private readonly RectTransform _first;
    private readonly RectTransform _second;
    private View _view = View.First;
    private readonly TextMeshProUGUI _hint;
    private string _hintText = "";
    private readonly Dictionary<string, Sprite> _icons = new();
    private readonly HashSet<string> _iconFailed = new();
    private bool _visible = true;
    private bool _canvasOn = true;
    private float _shown;            // 0 hidden .. 1 fully there
    private float _pageFade = 1f;
    private float _heldScale = 1f;
    private (float, float, float, float, float, bool) _layout = (-1f, 0f, 0f, 0f, 0f, false);
    private float _fade = 1f;
    private float _alpha = -1f;
    private readonly string[] _letters = { "", "" };
    private bool _lettersShown = true;

    // False once Unity has destroyed the canvas, so Wheel builds a new one.
    internal bool Alive => _canvas != null;

    // Drawn fully transparent: a new HUD's first frames, shown to nobody (Wheel.UpdateHud).
    internal bool Silent;

    internal Hud()
    {
        _canvas = Ui.NewCanvas("AbilityWheelHud", 20000);   // above the game's menus, for the Tarot menu
        Art.Load();
        // The game's gold-leaf shader reads these.
        _canvas.GetComponent<Canvas>().additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;

        _canvasRect = _canvas.GetComponent<RectTransform>();
        // The panel is where the wheel goes: a wheel's size, in the bottom-right corner. Each wheel
        // is sized (HudScale, a held wheel, appearing) from its own bottom-right corner, so the
        // second one can stand anywhere left of the first (Frame).
        var corner = new Vector2(1f, 0f);
        _panel = Ui.NewRect("Panel", _canvas.transform, Vector2.zero, new Vector2(Side, Side));
        _panel.anchorMin = _panel.anchorMax = _panel.pivot = corner;
        _group = _panel.gameObject.AddComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;

        Vector2[] centers = { new(0f, D), new(-D, 0f), new(D, 0f), new(0f, -D) };

        var font = Ui.FindFont();
        _first = Ui.NewRect("Wheel", _panel, Vector2.zero, _panel.sizeDelta);
        _second = Ui.NewRect("SecondWheel", _panel, Vector2.zero, _panel.sizeDelta);
        _first.anchorMin = _first.anchorMax = _first.pivot = corner;
        _second.anchorMin = _second.anchorMax = _second.pivot = corner;
        _first.anchoredPosition = Vector2.zero;
        _second.anchoredPosition = new Vector2(-Side - ClusterGap, 0f);
        _second.gameObject.SetActive(false);
        for (int slot = 0; slot < _slots.Length; slot++)
            _slots[slot] = NewSlot(slot % 4, slot < 4 ? _first : _second, centers[slot % 4], font);

        // In the Spells menu's bottom bar, left of the game's own "Back" prompt.
        _hint = Ui.NewText("Hint", _panel, new Vector2(-430f, -Half - 24f), new Vector2(760f, 34f), font, 26f, Ui.TextColor);
        _hint.alignment = TextAlignmentOptions.Right;
        _hint.gameObject.SetActive(false);

        Plugin.Logger.LogInfo($"[hud] created, font {(font != null ? font.name : "none (TextMeshPro default)")}");
    }

    internal void SetHint(string text)
    {
        if (text == _hintText)
            return;
        _hintText = text;
        _hint.text = text;
        _hint.gameObject.SetActive(text.Length > 0);
    }

    // Each tile's button or key: cluster 0 is the wheel shown alone (or the first of two), 1 the second.
    internal void SetLetters(int cluster, string[] labels, Color[] colors)
    {
        string joined = cluster + ":" + string.Join("|", labels);
        if (joined == _letters[cluster])
            return;
        _letters[cluster] = joined;
        for (int i = 0; i < 4; i++)
        {
            _slots[cluster * 4 + i].Letter.text = labels[i];
            _slots[cluster * 4 + i].Letter.color = colors[i];
        }
    }

    internal void ShowLetters(bool show)
    {
        if (show == _lettersShown)
            return;
        _lettersShown = show;
        foreach (var slot in _slots)
            slot.Letter.gameObject.SetActive(show);
    }

    // The wheel fades in and out; instant is for when there's no game to show it over (Rose is gone).
    internal void SetVisible(bool visible, bool instant = false)
    {
        _visible = visible;
        if (instant)
            _shown = visible ? 1f : 0f;
        if (visible && !_canvasOn)
        {
            _canvasOn = true;
            _canvas.SetActive(true);
        }
        else if (!visible && instant && _canvasOn)
        {
            _canvasOn = false;
            _canvas.SetActive(false);
        }
    }

    // Changing what shows dips the tiles. The first cluster's tiles then get the other wheel's
    // items, or what Rose holds, from Refresh.
    internal void SetView(View view)
    {
        if (view == _view)
            return;
        _view = view;
        _second.gameObject.SetActive(view == View.Both);
        // The D-pad view is the left and right tiles only.
        _slots[0].Root.SetActive(view != View.Held);
        _slots[3].Root.SetActive(view != View.Held);
        if (_shown > 0f)
            _pageFade = 0f;
    }

    // fade: how visible the game's HUD is (1 = fully). The tiles follow it down over at least
    // FadeOutSeconds, so letting go of the modifier doesn't make them vanish at once, and come
    // back at once. spread: the second wheel stands as far left as WheelGap says, rather than
    // right beside the first (which it does in the menus, whose footer is in the way).
    internal void Frame(bool held, float fade, bool spread)
    {
        float dt = Time.unscaledDeltaTime;
        _heldScale = Mathf.MoveTowards(_heldScale, held ? HeldScale : 1f, dt * (HeldScale - 1f) / HeldSeconds);
        float appear = Mathf.Lerp(AppearScale, 1f, Ease(_shown));
        // Set only on changes: touching the layout every frame makes Unity rebuild the UI.
        var layout = (Plugin.HudScale.Value * _heldScale * appear, Plugin.HudOffsetX.Value, Plugin.HudOffsetY.Value,
            spread ? Plugin.WheelGap.Value : 0f, _canvasRect.rect.width, _view == View.Held);
        if (layout != _layout)
        {
            _layout = layout;
            var (scale, offsetX, offsetY, gap, width, heldView) = layout;
            _panel.anchoredPosition = new Vector2(-offsetX, offsetY);
            _first.localScale = _second.localScale = new Vector3(scale, scale, 1f);
            // The D-pad view's two tiles sit on the bottom edge, where the wheel's lowest tile ends.
            _first.anchoredPosition = new Vector2(0f, heldView ? -D * scale : 0f);
            // From right beside the first wheel (0) to the left side of the screen (1), where it is
            // as far from the left edge as the first wheel is from the right edge.
            float near = (Side + ClusterGap) * scale;
            float far = width - 2f * offsetX - Side * scale;
            _second.anchoredPosition = new Vector2(-(far > near ? Mathf.Lerp(near, far, gap) : near), 0f);
        }

        fade = Mathf.Clamp01(fade);
        _fade = fade >= _fade ? fade : Mathf.Max(fade, _fade - dt / FadeOutSeconds);
        Animate();
    }

    // Every frame, also while hidden: the fade-out plays on what the wheel last showed, and the
    // canvas goes off when it's done.
    internal void Animate()
    {
        float dt = Time.unscaledDeltaTime;
        _shown = Mathf.MoveTowards(_shown, _visible ? 1f : 0f, dt / (_visible ? ShowSeconds : HideSeconds));
        _pageFade = Mathf.MoveTowards(_pageFade, 1f, dt / PageSeconds);
        if (!_visible && _shown <= 0f)
        {
            if (_canvasOn)
            {
                _canvasOn = false;
                _canvas.SetActive(false);
            }
            return;
        }
        float alpha = Silent ? 0f : Plugin.HudOpacity.Value * _fade * Ease(_shown) * Mathf.Lerp(PageDip, 1f, _pageFade);
        if (alpha != _alpha)
        {
            _alpha = alpha;
            _group.alpha = alpha;
        }
    }

    private static float Ease(float t) => t * t * (3f - 2f * t);

    // A cluster's 4 tiles, from the 4 slots starting at offset: cluster 0 is the wheel shown alone
    // (or the first of two), 1 the second wheel. weapons has the slots' weapons again by their type
    // (null where a slot has a card, or nothing); costs a card's cost, or -1 where there is none to
    // show. Gold marks what Rose holds, a card and a weapon; blue (active) a card that stays out
    // and a weapon switch that waits.
    internal void Refresh(int cluster, ItemData[] items, WeaponItemData[] weapons, int[] costs, int offset, float mana,
        ItemData goldCard, ItemData goldWeapon, ItemData activeCard, ItemData activeWeapon, bool held)
    {
        for (int i = 0; i < 4; i++)
        {
            var slot = _slots[cluster * 4 + i];
            var card = items[offset + i];
            var weaponItem = weapons[offset + i];
            bool weapon = weaponItem is not null;
            // A picture lost with the graphics device (a resolution change) is made again.
            bool pictureLost = slot.PictureTexture is not null && (slot.PictureTexture == null || !slot.PictureTexture.IsCreated());
            if ((!Cards.Same(card, slot.Card) && !(card == null && slot.Card == null)) || pictureLost)
            {
                slot.Card = card;
                slot.State = -1;
                var picture = weapon && card != null && slot.Diamond != null ? Art.Picture(weaponItem) : null;
                var icon = card == null || picture != null ? null : IconFor(card);
                slot.Icon.sprite = icon;
                slot.PictureTexture = picture;
                if (slot.Picture != null)
                    slot.Picture.gameObject.SetActive(picture != null);
                if (picture != null)
                    FitPicture(slot, picture);
                else if (slot.Diamond != null && icon != null)
                    FitIcon(slot, icon, weapon);
                else if (slot.Backdrop != null)
                    slot.Backdrop.gameObject.SetActive(false);   // nothing of a weapon that was here stays behind
                slot.Icon.enabled = icon != null;
                // The native empty slot is just the dark diamond, as in the game's menus.
                slot.Name.text = card == null ? slot.Diamond != null ? "" : "-"
                    : icon == null && picture == null ? Cards.DisplayName(card) : "";
            }

            int cost = costs[offset + i];
            bool hasCost = cost >= 0;
            bool affordable = card != null && (!hasCost || cost <= mana);
            bool isGold = Cards.Same(card, weapon ? goldWeapon : goldCard);
            bool isActive = Cards.Same(card, weapon ? activeWeapon : activeCard);
            bool showCost = held && hasCost && card != null;
            int state = (affordable ? 1 : 0) | (isGold ? 2 : 0) | (showCost ? 4 : 0) | (isActive ? 8 : 0);
            if (state == slot.State && !showCost)
                continue;

            if (state != slot.State)
            {
                slot.State = state;
                slot.Icon.color = affordable ? Color.white : GrayedIcon;
                slot.Name.color = affordable ? Color.white : GrayedIcon;
                Paint(slot, card != null && !affordable, isGold && !isActive, isActive);
                slot.Cost.gameObject.SetActive(showCost);
            }
            if (showCost)
            {
                string costText = cost.ToString();
                if (slot.Cost.text != costText)
                    slot.Cost.text = costText;
                slot.Cost.color = affordable ? Color.white : new Color(1f, 0.45f, 0.45f);
            }
        }
    }

    // Loaded through the game's own loader into its "Always" context, which keeps it for the
    // whole session.
    private Sprite IconFor(ItemData card)
    {
        string id = card.itemID ?? card.name;
        if (_icons.TryGetValue(id, out var cached) && cached != null)
            return cached;
        if (_iconFailed.Contains(id))
            return null;

        foreach (var (what, reference) in new (string, AssetReferenceT<Sprite>)[]
                 { ("atlased", card.itemDisplayIconAtlased), ("plain", card.itemDisplayIconRef) })
        {
            try
            {
                if (reference == null || !reference.RuntimeKeyIsValid())
                    continue;
                var sprite = GameResources.LoadAssetByRef<Sprite>(ResourceContext.Always, reference);
                if (sprite != null)
                {
                    _icons[id] = sprite;
                    Plugin.Logger.LogInfo($"[hud] icon for {id}: {sprite.name} ({what})");
                    return sprite;
                }
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning($"[hud] loading the {what} icon of {id} failed: {e.Message}");
            }
        }

        _iconFailed.Add(id);
        Plugin.Logger.LogWarning($"[hud] no icon for {id}, showing its name");
        return null;
    }

    // Blue wins over gold, as before: a card on loan that is also the equipped one.
    private static void Paint(Slot slot, bool dim, bool gold, bool active)
    {
        if (slot.Diamond == null)
        {
            var frame = active ? ActiveColor : gold ? GoldColor : FrameColor;
            foreach (var bar in slot.Frame)
                bar.color = frame;
            return;
        }

        slot.Diamond.sprite = gold && Art.GoldFrame != null ? Art.GoldFrame : Art.Frame;
        var material = gold && Art.Gold != null ? Art.Gold : Art.Iron;
        if (material != null)
            slot.Diamond.material = material;
        // Tinting stands in for a missing rim, or for gold art that wasn't found at all.
        var color = dim ? DimFrame : Color.white;
        if (active && slot.Rim == null)
            color = ActiveColor;
        else if (gold && slot.Spikes == null && Art.GoldFrame == null && Art.Gold == null)
            color = GoldColor;
        slot.Diamond.color = color;
        slot.Rim?.gameObject.SetActive(active);
        slot.Spikes?.gameObject.SetActive(gold);
        slot.Cost.rectTransform.anchoredPosition = new Vector2(0f, gold && slot.Spikes != null ? Tip - SpikeDrop : Tip);
    }

    // A weapon's full illustration: upright, as in the Armoury, its sides faded into a blur of its
    // own colours that fills the rest of the diamond. Its top and bottom reach past the diamond's
    // tips, so the diamond has no empty corner and shows no square edge.
    private static void FitPicture(Slot slot, RenderTexture picture)
    {
        float mask = Tile * Mathf.Sqrt(2f) * 0.8f;
        var size = new Vector2(mask * PictureWidth, mask * PictureWidth * picture.height / picture.width);
        slot.Picture.texture = picture;
        slot.Picture.rectTransform.sizeDelta = size;
        slot.IconEdge.rectTransform.sizeDelta = size;
        slot.IconEdge.softness = new Vector2Int(PictureEdge, 0);
        var backdrop = Art.Backdrop(picture);
        slot.Backdrop.texture = backdrop;
        slot.Backdrop.gameObject.SetActive(backdrop != null);
    }

    // Spell art is drawn to fill a diamond, so it goes in larger than the mask, as the menus do.
    // A weapon without an illustration shows its Armoury icon, a full square made for the grid:
    // upright at 0.8x the mask, which trims only the square's corners, over a blur of its own
    // colours, with the square's edge faded into it. Without the blur it shrinks to 0.58x, where
    // nothing of the drawing is cut.
    private static void FitIcon(Slot slot, Sprite icon, bool weapon)
    {
        float mask = Tile * Mathf.Sqrt(2f) * 0.8f;
        var backdrop = weapon ? Art.Backdrop(icon) : null;
        bool blur = backdrop != null;
        float side = !weapon ? mask * 1.25f : blur ? mask * 0.8f : mask * 0.58f;
        slot.Icon.rectTransform.sizeDelta = new Vector2(side, side);
        slot.IconEdge.rectTransform.sizeDelta = new Vector2(side, side);
        int edge = blur ? SoftEdge : 0;
        slot.IconEdge.softness = new Vector2Int(edge, edge);
        slot.Backdrop.texture = backdrop;
        slot.Backdrop.gameObject.SetActive(blur);
    }

    private Slot NewSlot(int index, RectTransform parent, Vector2 center, TMP_FontAsset font)
    {
        var root = Ui.NewRect("Slot" + (index + 1), parent, center, new Vector2(Tile, Tile));
        var slot = new Slot { Root = root.gameObject };

        if (Art.Native)
            slot.Icon = NewNativeFrame(slot, root);
        else
        {
            NewTileFrame(slot, root);
            slot.Icon = Ui.NewImage("Icon", root, Vector2.zero, new Vector2(Tile * 0.7f, Tile * 0.7f), Color.white);
        }
        slot.Icon.preserveAspect = true;
        slot.Icon.enabled = false;

        slot.Name = Ui.NewText("Name", root, Vector2.zero, new Vector2(Tile * 0.7f, Tile * 0.7f), font, 15f, Color.white);
        slot.Name.enableWordWrapping = true;

        slot.Letter = Ui.NewText("Letter", root, new Vector2(0f, -Tip), new Vector2(90f, 30f), font, 24f, LetterColors[index]);
        slot.Letter.text = Wheel.SlotLabels[index];
        slot.Letter.fontStyle = FontStyles.Bold;
        slot.Cost = Ui.NewText("Cost", root, new Vector2(0f, Tip), new Vector2(60f, 26f), font, 20f, Color.white);
        slot.Cost.gameObject.SetActive(false);
        return slot;
    }

    // The relic slot's layout: an upright diamond as wide as the turned tile, the icon inside a
    // diamond mask at 80% of it (FitIcon sizes it, and the weapon backdrop). Returns the icon.
    private static Image NewNativeFrame(Slot slot, RectTransform root)
    {
        float size = Tile * Mathf.Sqrt(2f);   // tip to tip
        slot.Diamond = Ui.NewImage("Frame", root, Vector2.zero, new Vector2(size, size), Color.white);
        slot.Diamond.sprite = Art.Frame;
        if (Art.Iron != null)
            slot.Diamond.material = Art.Iron;

        var mask = Ui.NewImage("IconMask", root, Vector2.zero, new Vector2(size * 0.8f, size * 0.8f), MaskColor);
        mask.sprite = Art.Frame;
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        slot.Backdrop = Ui.NewRect("Backdrop", mask.transform, Vector2.zero, new Vector2(size * 0.8f, size * 0.8f))
            .gameObject.AddComponent<RawImage>();
        slot.Backdrop.color = BackdropColor;
        slot.Backdrop.raycastTarget = false;
        slot.Backdrop.gameObject.SetActive(false);
        slot.IconEdge = Ui.NewRect("IconEdge", mask.transform, Vector2.zero, new Vector2(size, size))
            .gameObject.AddComponent<RectMask2D>();
        var icon = Ui.NewImage("Icon", slot.IconEdge.transform, Vector2.zero, new Vector2(size, size), Color.white);
        slot.Picture = Ui.NewRect("Picture", slot.IconEdge.transform, Vector2.zero, new Vector2(size, size))
            .gameObject.AddComponent<RawImage>();
        slot.Picture.raycastTarget = false;
        slot.Picture.gameObject.SetActive(false);

        if (Art.Rim != null)
        {
            // The white brush square turned 45 degrees: a hand-painted rim just outside the frame.
            slot.Rim = Ui.NewImage("Rim", root, Vector2.zero, new Vector2(size * 0.78f, size * 0.78f), RimColor);
            slot.Rim.sprite = Art.Rim;
            slot.Rim.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            slot.Rim.gameObject.SetActive(false);
        }
        if (Art.Spikes != null)
        {
            slot.Spikes = Ui.NewImage("Equipped", root, Vector2.zero, new Vector2(size * 1.12f, size * 1.12f), Color.white);
            slot.Spikes.sprite = Art.Spikes;
            slot.Spikes.gameObject.SetActive(false);
        }
        return icon;
    }

    private static void NewTileFrame(Slot slot, RectTransform root)
    {
        // The frame is 4 bars outside the tile, never under it: with HudOpacity below 1 a frame
        // under the see-through tile shows through (badly with HDR mods like RenoDX). The top
        // and bottom bars also cover the corners.
        var diamond = Ui.NewRect("Diamond", root, Vector2.zero, new Vector2(Tile, Tile));
        diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Ui.NewImage("Tile", diamond, Vector2.zero, new Vector2(Tile, Tile), TileColor);
        float edge = (Tile + Border) / 2f;
        slot.Frame = new[]
        {
            Ui.NewImage("FrameTop", diamond, new Vector2(0f, edge), new Vector2(Tile + 2f * Border, Border), FrameColor),
            Ui.NewImage("FrameBottom", diamond, new Vector2(0f, -edge), new Vector2(Tile + 2f * Border, Border), FrameColor),
            Ui.NewImage("FrameLeft", diamond, new Vector2(-edge, 0f), new Vector2(Border, Tile), FrameColor),
            Ui.NewImage("FrameRight", diamond, new Vector2(edge, 0f), new Vector2(Border, Tile), FrameColor),
        };
    }
}
