using System;
using System.Collections.Generic;
using UnityEngine;
using Slimecow.Core.Foundation;
using Slimecow.Core.SettingsData;

namespace Slimecow.Core.Audio
{
    // [CHANGED] 2026-12-03: new (Mistress: UI sound effects, vanilla clips for now). Every Slimecow sound effect by name:
    // a collection of the game's clips (Mistress's picks, by clip name as in Export Game Sounds) played at random, at its
    // own volume (tweakable per sound), through our own "Interface" bus: a child of the bus the game's UI click plays on
    // (its "UI" bus; the SFX bus if that's missing), so the game's own volumes and pause behaviour still apply, and the
    // Interface Volume setting on top.
    // Each sound becomes one cue of our own, built on first play: a copy of the game's UI Click cue (its 2D UI playback
    // settings), with the sound's clips, Random playback and our bus. The game's cues and clips are never changed.
    // Missing clips are logged once and the sound plays with the rest; a sound with no loaded clip stays silent for the
    // session; before the game's audio exists a play is silent (logged once) and tried again next time.
    // [SOURCE] SECTR_AudioCue / SECTR_AudioBus decompile (AudioClips + ClipData(clip), PlaybackModes.Random, Bus, Parent,
    //          UserVolume); SECTR_AudioSystem.Play; UISpriteLibrary (named entries, built on first use).
    // [PERFORMANCE] On the first play: one clip scan for every sound's clips (VanillaSounds.ClipsByNames), a few cue copies.
    //               Then each play is a dictionary lookup and SECTR's Play. Nothing per frame.

    /// <summary>The sound effect library. Play with <see cref="Play"/>; use the name constants, never raw strings.</summary>
    public static class SoundEffectLibrary
    {
        // ---- Sounds (Mistress's picks, 2026-12-03) -------------------------------------------------------------------
        /// <summary>A bubble button is hovered.</summary>
        public const string BubbleHover = "Bubble Hover";
        /// <summary>A bubble button is pressed (replaces the game's click on its buttons).</summary>
        public const string BubblePress = "Bubble Press";
        /// <summary>A menu window closes.</summary>
        public const string WindowClose = "Window Close";
        /// <summary>A delete / reset hold button finishes.</summary>
        public const string DeleteFinish = "Delete Finish";
        /// <summary>The game's Slime Rancher logo on the title is clicked.</summary>
        public const string TitleLogoClick = "Title Logo Click";
        /// <summary>The Slimecow signature on the title is clicked.</summary>
        public const string TitleSlimecowClick = "Title Slimecow Click";
        /// <summary>The Reslimed header on the title is clicked.</summary>
        public const string TitleReslimedClick = "Title Reslimed Click";
        /// <summary>[CHANGED] 2026-12-03: any other button is clicked (mouse or its key). Quiet when a window just closed.</summary>
        public const string ButtonClick = "Button Click";
        /// <summary>[CHANGED] 2026-12-03: a hold button is being held (started on the hold, stopped on release / finish).</summary>
        public const string HoldCharge = "Hold Charge";

        private readonly struct Entry
        {
            public readonly string[] Clips;
            /// <summary>0–1, Mistress tweaks these to balance the sounds.</summary>
            public readonly float Volume;
            /// <summary>[CHANGED] 2026-12-03: true = each play takes the next clip in order (for trying them out); else random.</summary>
            public readonly bool InOrder;

            public Entry(float volume, params string[] clips) : this(volume, false, clips) { }
            public Entry(float volume, bool inOrder, params string[] clips) { Volume = volume; InOrder = inOrder; Clips = clips; }
        }

        // Volumes start at 1 (full); turned down per sound once heard together (Mistress, 2026-12-03: hover 35%).
        private static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>
        {
            [BubbleHover] = new Entry(0.35f, "resource_spawn_B01", "resource_spawn_C01", "resource_spawn_G01", "resource_spawn_H01"),
            // [CHANGED] 2026-12-03 (Mistress): Bubble Hover's clips and level, its own entry so the two tune apart.
            [ButtonClick] = new Entry(0.35f, "resource_spawn_B01", "resource_spawn_C01", "resource_spawn_G01", "resource_spawn_H01"),
            // [TEMPORARY] in order, one per hold, while Mistress picks one (then: her pick, or random).
            // [CHANGED] 2026-12-03 (Mistress): glint blast and incinerate dropped.
            [HoldCharge] = new Entry(1f, true, "firestorm_launch_10", "firestorm_launch_01", "slime_fire_aura_03"),
            [BubblePress] = new Entry(1f, "ranch_upgrade_button_press_01a", "ranch_upgrade_button_press_01b",
                                      "ranch_upgrade_button_press_01c"),
            [WindowClose] = new Entry(1f, "slime_bounce_01", "slime_bounce_02", "slime_bounce_03", "slime_bounce_04"),
            [DeleteFinish] = new Entry(1f, "Explode_01", "Explode_02"),
            [TitleLogoClick] = new Entry(1f, "vo_slime_refreshed_01", "vo_slime_refreshed_02", "vo_slime_refreshed_03",
                                         "vo_slime_refreshed_04", "vo_slime_refreshed_05", "vo_slime_refreshed_06",
                                         "vo_slime_refreshed_07", "vo_slime_refreshed_08", "vo_slime_refreshed_09"),
            [TitleSlimecowClick] = new Entry(1f, "vo_slime_splat_01", "vo_slime_splat_02"),
            [TitleReslimedClick] = new Entry(1f, "vo_slime_awe_01", "vo_slime_fun_01", "vo_slime_fun_02", "vo_slime_jump_01"),
        };

        // ---- Setting --------------------------------------------------------------------------------------------------
        private const string AudioSection = "Audio";
        private const string MainAudioCategory = "Audio", MainVolumeSection = "Volume"; // Main Settings → Audio → Volume

        /// <summary>[CHANGED] 2026-12-03 (Mistress): the volume of Slimecow's menu sounds, on top of Master and Effects.</summary>
        internal static readonly IntSetting InterfaceVolume = CoreSettings.Group.Int("interfaceVolume", 100, 0, 100,
            "Interface", "The volume of Slimecow's menu sounds (buttons, windows), on top of the game's own volumes.", CoreSettings.GeneralTab)
            .InSection(AudioSection)
            .ShowIn(SettingsRegistry.MainTab, MainAudioCategory, MainVolumeSection); // also beside the game's volumes

        /// <summary>Declares the setting (Main.PreLoad, before the Core group loads) and follows it.</summary>
        internal static void DeclareSettings()
        {
            InterfaceVolume.Changed += ApplyVolume; // whole session, like the setting
        }

        // ---- Playing --------------------------------------------------------------------------------------------------
        private const string BusName = "Slimecow Interface";
        private static readonly Dictionary<string, SECTR_AudioCue> Cues = new Dictionary<string, SECTR_AudioCue>();
        private static readonly HashSet<string> Warned = new HashSet<string>();
        private static readonly HashSet<string> Silent = new HashSet<string>(); // sounds with no loaded clip
        private static SECTR_AudioBus _bus;
        private static bool _clipsScanned;
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

        /// <summary>
        /// Plays the sound <paramref name="name"/> (one of its clips at random), 2D. Silent (logged once) for an unknown
        /// name or before the game's audio exists. Never throws.
        /// </summary>
        public static void Play(string name) => Start(name, out _);

        /// <summary>
        /// [CHANGED] 2026-12-03 (the hold sound): like <see cref="Play"/>, and hands back the playing sound for
        /// <see cref="Stop"/>. Returns false (nothing to stop) when it didn't play.
        /// </summary>
        public static bool Start(string name, out SECTR_AudioCueInstance playing)
        {
            playing = default;
            // [CHANGED] 2026-12-03 (Mistress: no click over the close): a button that closes its window (Back, Esc, Cancel)
            // clicks in the same frame as the close sound. Whichever comes first, only the close is heard: a click after it
            // stays quiet, a click before it is stopped.
            int frame = Time.frameCount;
            if (name == ButtonClick && _closeFrame == frame) return false;
            try
            {
                var cue = CueFor(name);
                if (cue == null) return false;
                playing = SECTR_AudioSystem.Play(cue, Vector3.zero, false);
                if (name == ButtonClick) { _click = playing; _clickFrame = frame; }
                else if (name == WindowClose)
                {
                    _closeFrame = frame;
                    if (_clickFrame == frame) { _clickFrame = -1; Stop(_click); }
                }
                return true;
            }
            catch (Exception e) { WarnOnce(name, $"SoundEffectLibrary: '{name}' couldn't play: {e.Message}"); return false; }
        }

        /// <summary>[CHANGED] 2026-12-03: stops a sound from <see cref="Start"/> at once. Never throws.</summary>
        public static void Stop(SECTR_AudioCueInstance playing)
        {
            try { if (playing.Active) playing.Stop(true); }
            catch (Exception e) { WarnOnce("stop", "SoundEffectLibrary: a sound couldn't be stopped: " + e.Message); }
        }

        private static int _closeFrame = -1, _clickFrame = -1;
        private static SECTR_AudioCueInstance _click; // the last click, for the close rule

        private static SECTR_AudioCue CueFor(string name)
        {
            if (Cues.TryGetValue(name, out var cue) && cue != null) return cue;
            if (Silent.Contains(name)) return null;
            if (!Entries.TryGetValue(name, out var entry)) { WarnOnce(name, $"SoundEffectLibrary: no sound called '{name}'."); return null; }
            var template = VanillaSounds.Templates()?.clickCue;
            var bus = template != null ? Bus(template) : null;
            if (template == null || bus == null) { WarnOnce(name, "SoundEffectLibrary: the game's audio isn't ready yet."); return null; }

            ScanClips();
            cue = UnityEngine.Object.Instantiate(template);
            cue.name = "Slimecow " + name;
            cue.hideFlags = HideFlags.DontUnloadUnusedAsset; // ours for the session; survives scene unloads
            cue.AudioClips = new List<SECTR_AudioCue.ClipData>();
            foreach (var clipName in entry.Clips)
            {
                if (Clips.TryGetValue(clipName, out var clip) && clip != null) cue.AudioClips.Add(new SECTR_AudioCue.ClipData(clip));
                else WarnOnce(name + "/" + clipName, $"SoundEffectLibrary: clip '{clipName}' ({name}) isn't loaded.");
            }
            if (cue.AudioClips.Count == 0)
            {
                UnityEngine.Object.Destroy(cue);
                Silent.Add(name); // none of its clips is loaded: stays silent this session (no scan per play)
                return null;
            }
            // Mistress: pure random; Loop = the next clip each play (SECTR's own order)
            cue.PlaybackMode = entry.InOrder ? SECTR_AudioCue.PlaybackModes.Loop : SECTR_AudioCue.PlaybackModes.Random;
            cue.HDR = false;                                         // plain volume, not loudness
            cue.Volume = new Vector2(entry.Volume, entry.Volume);
            cue.Bus = bus;
            Cues[name] = cue;
            return cue;
        }

        // One scan for every sound's clips (Mistress picks clips, which sit in different game cues).
        private static void ScanClips()
        {
            if (_clipsScanned) return;
            _clipsScanned = true;
            Clips.Clear();
            foreach (var entry in Entries.Values)
                foreach (var clip in entry.Clips) Clips[clip] = null;
            VanillaSounds.ClipsByNames(Clips);
        }

        // Our bus under the game's UI click's bus (else SFX), made once.
        private static SECTR_AudioBus Bus(SECTR_AudioCue template)
        {
            if (_bus != null) return _bus;
            var parent = template.Bus != null ? template.Bus : VanillaSounds.Bus(VanillaSounds.SfxBus);
            if (parent == null) return null;
            _bus = ScriptableObject.CreateInstance<SECTR_AudioBus>();
            _bus.name = BusName;
            _bus.hideFlags = HideFlags.DontUnloadUnusedAsset;
            _bus.Parent = parent;
            if (Main.Log.DebugEnabled) Main.Log.Debug($"SoundEffectLibrary: '{BusName}' bus under '{parent.name}'.");
            ApplyVolume(InterfaceVolume.Value);
            return _bus;
        }

        private static void ApplyVolume(int percent)
        {
            if (_bus != null) _bus.UserVolume = Mathf.Clamp01(percent / 100f);
        }

        private static void WarnOnce(string key, string message)
        {
            if (Warned.Add(key)) Main.Log.Warn(message);
        }
    }
}
