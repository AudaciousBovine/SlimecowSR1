using System;
using System.Collections.Generic;
using UnityEngine;

namespace Slimecow.Core.Foundation
{
    // [CHANGED] 2026-12-03: new (Mistress: sound effects; vanilla first). Finds the game's sound cues (SECTR_AudioCue
    // assets): the shared UI ones from GameContext.UITemplates (click, error, purchase, gadget …), any other loaded one by
    // name. Nothing is kept here: Audio/SoundEffectLibrary keeps what it uses.
    // [CHANGED] 2026-12-03 (sound effects step 2): also the game's clips by name (Mistress picks clips, not cues) and its
    // volume buses (moved from MainSettings, now shared with the sound library).
    // [SOURCE] UITemplates decompile (its SECTR_AudioCue fields; UIAudioSource.PlayClick plays clickCue);
    //          VanillaSprites.ByNames (one scan for many names).
    // [PERFORMANCE] TemplateCues: eleven field reads. ByNames / AllLoaded: one Resources.FindObjectsOfTypeAll scan per
    //               call (a few hundred cues); call once and keep the result, never per frame.

    /// <summary>Lookups for the game's sound cues.</summary>
    internal static class VanillaSounds
    {
        /// <summary>The game's music bus name (OptionsDirector.SetDefaultVolumes).</summary>
        public const string MusicBus = "Music";
        /// <summary>The game's sound effects bus name.</summary>
        public const string SfxBus = "SFX";

        /// <summary>The game's master volume bus. Null before the audio system exists.</summary>
        public static SECTR_AudioBus MasterBus() => SECTR_AudioSystem.System != null ? SECTR_AudioSystem.System.MasterBus : null;

        /// <summary>
        /// The master bus's child called <paramref name="name"/> (<see cref="MusicBus"/>, <see cref="SfxBus"/>). Null
        /// (logged) when it isn't there; null without a log before the audio system exists.
        /// </summary>
        // [PERFORMANCE] A walk over the master bus's few children; callers keep the result.
        public static SECTR_AudioBus Bus(string name)
        {
            var master = MasterBus();
            if (master == null) return null;
            foreach (var bus in master.Children)
                if (bus != null && bus.name == name) return bus;
            Main.Log.Warn($"VanillaSounds: audio bus '{name}' not found.");
            return null;
        }

        /// <summary>
        /// Looks up every key of <paramref name="wanted"/> (an audio clip's name, as in the sound export) in one scan of
        /// the loaded clips and sets its value to the clip (null when not loaded). Keys are matched exactly.
        /// </summary>
        // [PERFORMANCE] One Resources.FindObjectsOfTypeAll<AudioClip> scan per call; call once, keep the clips.
        public static void ClipsByNames(Dictionary<string, AudioClip> wanted)
        {
            if (wanted == null || wanted.Count == 0) return;
            foreach (var clip in Resources.FindObjectsOfTypeAll<AudioClip>())
                if (clip != null && wanted.TryGetValue(clip.name, out var have) && have == null) wanted[clip.name] = clip;
        }

        /// <summary>The game's shared UI templates (holds the UI cues). Null before GameContext exists.</summary>
        public static UITemplates Templates() => SRSingleton<GameContext>.Instance?.UITemplates;

        /// <summary>
        /// Fills <paramref name="into"/> with UITemplates' cues by field name (clickCue, errorCue, …); empty ones and a
        /// missing UITemplates are left out. Never throws.
        /// </summary>
        public static void TemplateCues(Dictionary<string, SECTR_AudioCue> into)
        {
            var t = Templates();
            if (t == null) return;
            Add(into, nameof(t.clickCue), t.clickCue);
            Add(into, nameof(t.errorCue), t.errorCue);
            Add(into, nameof(t.purchaseCue), t.purchaseCue);
            Add(into, nameof(t.purchaseExpansionCue), t.purchaseExpansionCue);
            Add(into, nameof(t.purchasePlotCue), t.purchasePlotCue);
            Add(into, nameof(t.purchaseUpgradeCue), t.purchaseUpgradeCue);
            Add(into, nameof(t.purchasePersonalUpgradeCue), t.purchasePersonalUpgradeCue);
            Add(into, nameof(t.purchaseBlueprintCue), t.purchaseBlueprintCue);
            Add(into, nameof(t.fabricateGadgetCue), t.fabricateGadgetCue);
            Add(into, nameof(t.placeGadgetCue), t.placeGadgetCue);
            Add(into, nameof(t.removeGadgetCue), t.removeGadgetCue);
        }

        /// <summary>Every sound cue the game has loaded right now (main menu: fewer than in game). Never null.</summary>
        public static SECTR_AudioCue[] AllLoaded() => Resources.FindObjectsOfTypeAll<SECTR_AudioCue>();

        /// <summary>
        /// Looks up every key of <paramref name="wanted"/> (a cue's asset name) in one scan and sets its value to the cue
        /// (null when not loaded). Keys are matched exactly.
        /// </summary>
        public static void ByNames(Dictionary<string, SECTR_AudioCue> wanted)
        {
            if (wanted == null || wanted.Count == 0) return;
            foreach (var cue in AllLoaded())
                if (cue != null && wanted.TryGetValue(cue.name, out var have) && have == null) wanted[cue.name] = cue;
        }

        private static void Add(Dictionary<string, SECTR_AudioCue> into, string field, SECTR_AudioCue cue)
        {
            if (cue != null) into[field] = cue;
        }
    }
}
