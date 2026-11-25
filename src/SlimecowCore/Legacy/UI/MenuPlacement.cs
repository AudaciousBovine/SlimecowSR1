using System;
using System.Collections.Generic;
using SlimecowCore.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace SlimecowCore.UI
{
    // [CHANGED] Movable menu parts (Mistress): anchor (left / centre / right, along the bottom), scale and offset, as
    // settings. Used by the main menu's button column and the shared language selector; reusable for later HUD parts.
    // - Baseline: EdgeMargin from the side (left / right) and from the bottom; offsets move it from there (they also
    //   cover changing the margin). Centre, scale 1 and offsets 0 = the layout before these settings.
    // - Anchors are set to the chosen bottom point of the parent, so the part stays put when the resolution changes.
    //   Units are the canvas's reference pixels (1920×1080 for the menus), so a value looks the same at any size.
    // [SOURCE] Unity RectTransform anchoring / pivot (as the earlier LowerColumn / corner placement did).
    // [PERFORMANCE] One rect update per attach (menu load) or setting change. Nothing per frame.

    /// <summary>Horizontal anchor along the bottom of the screen.</summary>
    public enum HorizontalAnchor { Left, Center, Right }

    /// <summary>The four settings of one movable part: anchor, scale, offset X / Y.</summary>
    internal sealed class PlacementSettings
    {
        internal readonly EnumSetting<HorizontalAnchor> Anchor;
        internal readonly FloatSetting Scale;
        internal readonly FloatSetting OffsetX;
        internal readonly FloatSetting OffsetY;

        private const float MinScale = 0.5f, MaxScale = 2f, ScaleStep = 0.05f; // Mistress
        private const float MaxOffsetX = 960f, MaxOffsetY = 540f;              // half the reference screen

        /// <summary>
        /// Declares the settings in <paramref name="group"/> as keys <paramref name="keyPrefix"/> + "Anchor" / "Scale" /
        /// "OffsetX" / "OffsetY", under <paramref name="category"/> in a section named <paramref name="section"/>.
        /// </summary>
        internal PlacementSettings(SettingsGroup group, string keyPrefix, string section, string category, HorizontalAnchor defaultAnchor)
        {
            Anchor = group.Enum(keyPrefix + "Anchor", defaultAnchor, "Anchor",
                "Which side of the screen it sits on (along the bottom).", category).InSection(section);
            Scale = group.Float(keyPrefix + "Scale", 1f, MinScale, MaxScale, ScaleStep, "Scale",
                "Size multiplier.", category).InSection(section);
            OffsetX = group.Float(keyPrefix + "OffsetX", 0f, -MaxOffsetX, MaxOffsetX, 1f, "Offset X",
                "Pixels to the right (negative: left), at 1920×1080.", category).InSection(section);
            OffsetY = group.Float(keyPrefix + "OffsetY", 0f, -MaxOffsetY, MaxOffsetY, 1f, "Offset Y",
                "Pixels up (negative: down), at 1920×1080.", category).InSection(section);
        }

        /// <summary>Subscribes <paramref name="handler"/> to all four settings (session-long owners only).</summary>
        internal void OnAnyChanged(Action handler)
        {
            Anchor.AnyChanged += handler;
            Scale.AnyChanged += handler;
            OffsetX.AnyChanged += handler;
            OffsetY.AnyChanged += handler;
        }
    }

    /// <summary>
    /// Places one movable part per its <see cref="PlacementSettings"/>, now and whenever they change. Create one per
    /// part for the whole session; <see cref="Attach"/> it to each new instance of the part (e.g. per menu load).
    /// </summary>
    internal sealed class MenuPlacement
    {
        /// <summary>Distance from the side and the bottom before offsets (reference pixels).</summary>
        internal const float EdgeMargin = 40f;

        private readonly PlacementSettings _settings;
        private RectTransform _target;
        private float _bottomInset;
        private Vector3 _baseScale = Vector3.one;

        internal MenuPlacement(PlacementSettings settings)
        {
            _settings = settings;
            settings.OnAnyChanged(Apply); // whole session: no unregister
        }

        /// <summary>
        /// Takes over <paramref name="target"/> (its parent should be a full-screen canvas) and places it.
        /// <paramref name="bottomInset"/>: empty space at the target's bottom (local units) that should sit below the
        /// margin, so its visible content lines up (e.g. a layout's padding under the last button).
        /// </summary>
        internal void Attach(RectTransform target, float bottomInset = 0f)
        {
            _target = target;
            _bottomInset = bottomInset;
            _baseScale = target != null ? target.localScale : Vector3.one;
            Apply();
        }

        private void Apply()
        {
            if (_target == null) return; // not attached, or destroyed with its scene
            try
            {
                float x = AnchorX(_settings.Anchor.Value);
                float scale = _settings.Scale.Value;
                var size = _target.rect.size; // before re-anchoring (a stretched rect keeps its size)

                _target.anchorMin = _target.anchorMax = _target.pivot = new Vector2(x, 0f);
                _target.sizeDelta = size;
                _target.localScale = _baseScale * scale;
                float side = x == 0f ? EdgeMargin : x == 1f ? -EdgeMargin : 0f;
                _target.anchoredPosition = new Vector2(side + _settings.OffsetX.Value,
                    EdgeMargin - _bottomInset * scale + _settings.OffsetY.Value);
                // [CHANGED] Never off screen (Mistress: the menu could be lost), but its visible parts may touch the
                // edge (the panel's empty padding may go past it). Only the shown position is clamped; the stored
                // offsets stay as set.
                Kit.Kit.ClampInside(_target, VisibleParts(_target));
            }
            catch (Exception e) { Main.Log.Error($"MenuPlacement: placing '{_target.name}' failed: {e}"); }
        }

        private static readonly List<Graphic> Graphics = new List<Graphic>();      // reused
        private static readonly List<RectTransform> Visible = new List<RectTransform>(); // reused

        // Everything drawn inside the part (buttons, texts, icons), active and enabled only.
        private static List<RectTransform> VisibleParts(RectTransform target)
        {
            Visible.Clear();
            target.GetComponentsInChildren(false, Graphics);
            foreach (var g in Graphics)
                if (g.enabled && g.rectTransform != target) Visible.Add(g.rectTransform);
            Graphics.Clear();
            return Visible;
        }

        private static float AnchorX(HorizontalAnchor anchor)
        {
            switch (anchor)
            {
                case HorizontalAnchor.Left: return 0f;
                case HorizontalAnchor.Right: return 1f;
                default: return 0.5f;
            }
        }
    }
}
