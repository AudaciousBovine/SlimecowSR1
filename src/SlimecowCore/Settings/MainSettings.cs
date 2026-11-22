using System;
using UnityEngine;
using Level = SRQualitySettings.Level;

namespace SlimecowCore.Settings
{
    // [CHANGED] The game's own options as Slimecow settings: the "Main Settings" main tab (General, Video, Audio).
    // Each is bound to the game system vanilla's Options window uses, with vanilla's translated label and default.
    // Subtab order = declaration order (Mistress: General first). Interface / camera options live in
    // GameplaySettings, controls in ControlSettings.
    // [SOURCE] OptionsUI decompile (which system each control drives), defaults from OptionsDirector.ResetProfile /
    //          SetDefaultVolumes and SRQualitySettings (Level.DEFAULT row); label keys from the UI dump.
    // [PERFORMANCE] Values are read when the settings window opens and after a game setting changes; each read is a
    //          field / property access (the audio buses are looked up once and cached).

    /// <summary>The game's options (General, Video, Audio), bound to the game.</summary>
    internal static class MainSettings
    {
        internal const string Id = CoreSettings.MainTab;
        private const string TabName = "Main Settings"; // [CHANGED] (Mistress)
        private const string General = "General";
        private const string Video = "Video";
        private const string Audio = "Audio";
        private const string Quality = "Quality";
        private const string Display = "Display";
        private const string Volume = "Volume";
        private const string MusicBus = "Music", SfxBus = "SFX"; // OptionsDirector.SetDefaultVolumes bus names

        static MainSettings() { } // see CLAUDE.md lessons (field initialisers use Main.Log)

        internal static readonly SettingsGroup Group = CoreSettings.ForGame(Id, TabName, Main.Log);

        private static OptionsDirector Options => SRSingleton<GameContext>.Instance.OptionsDirector;

        // ---- General ----------------------------------------------------------------------------------------------

        // [CHANGED] Opens the game's own Options window (Mistress), e.g. for anything not mirrored here yet.
        internal static readonly ActionSetting VanillaOptions = Group.Action("vanillaOptions",
            UI.SettingsWindow.OpenVanillaOptions, "Vanilla Options window",
            "Opens the game's original Options window. Settings comes back when you close it.", General);

        // [CHANGED] Main menu buttons moved here (Mistress); labels are the game's own.
        internal static readonly ActionSetting ManageDlc = Group.Action("manageDlc",
            UI.SettingsWindow.OpenManageDlc, "Manage DLC", null, General).WithLabelKey("b.dlc");

        internal static readonly ActionSetting About = Group.Action("about",
            UI.SettingsWindow.OpenAbout, "About", null, General).WithLabelKey("b.about");

        internal static readonly EnumSetting<MessageDirector.Lang> Language = Group.Enum("language", MessageDirector.Lang.EN, "Language", null, General)
            .WithOptionKeys("l.lang_").WithLabelKey("l.language")
            .Bind(CurrentLanguage, v => SRSingleton<GameContext>.Instance.MessageDirector.SetCulture(v));

        // [CHANGED] Own shorter label (Mistress), so not the game's translation.
        internal static readonly BoolSetting BufferForGif = Group.Bool("bufferForGif", true, "Buffer Video",
                "Keeps the last few seconds of gameplay in memory for the game's GIF capture. Off saves memory.", General)
            .Bind(() => Options.bufferForGif, v => Options.bufferForGif = v);

        // ---- Video ------------------------------------------------------------------------------------------------
        // [CHANGED] Display section first (Mistress). Resolution / Fullscreen are pending until Apply (DisplayResolution).

        internal static readonly StringSetting Resolution = Group.String("resolution", "", "Resolution",
                "Applies when you press Apply.", Video)
            .WithLabelKey("l.resolution").InSection(Display);

        internal static readonly BoolSetting Fullscreen = Group.Bool("fullscreen", true, "Fullscreen",
                "Applies when you press Apply.", Video)
            .WithLabelKey("l.fullscreen").InSection(Display);

        internal static readonly ActionSetting ApplyDisplay = Group.Action("applyDisplay", DisplayResolution.Apply, "Apply",
                "Switches to the chosen resolution and fullscreen setting, then asks whether to keep it.", Video)
            .WithLabelKey("b.apply").InSection(Display);

        internal static readonly BoolSetting Vsync = Group.Bool("vsync", true, "Enable VSync", null, Video)
            .WithLabelKey("l.enable_vsync").InSection(Display)
            .Bind(() => Options.enableVsync, v => Options.SetVsync(v));

        // Quality defaults: the Level.DEFAULT row of SRQualitySettings.

        internal static readonly EnumSetting<Level> OverallQuality = Group.Enum("quality", Level.DEFAULT, "Master Graphics Quality", null, Video)
            .WithOptionKeys("l.quality_").WithLabelKey("l.quality").InSection(Quality)
            .Bind(() => SRQualitySettings.CurrentLevel, v => SRQualitySettings.CurrentLevel = v);

        internal static readonly EnumSetting<SRQualitySettings.LightingLevel> Lighting = Group.Enum("lighting", SRQualitySettings.LightingLevel.HIGH, "Lighting", null, Video)
            .WithOptionKeys("l.lighting_").WithLabelKey("l.lighting").InSection(Quality)
            .Bind(() => SRQualitySettings.Lighting, v => SRQualitySettings.Lighting = v);

        internal static readonly EnumSetting<SRQualitySettings.ShadowsLevel> Shadows = Group.Enum("shadows", SRQualitySettings.ShadowsLevel.MEDIUM, "Shadows", null, Video)
            .WithOptionKeys("l.shadows_").WithLabelKey("l.shadows").InSection(Quality)
            .Bind(() => SRQualitySettings.Shadows, v => SRQualitySettings.Shadows = v);

        internal static readonly EnumSetting<SRQualitySettings.TextureLevel> Textures = Group.Enum("textures", SRQualitySettings.TextureLevel.MEDIUM, "Textures", null, Video)
            .WithOptionKeys("l.textures_").WithLabelKey("l.textures").InSection(Quality)
            .Bind(() => SRQualitySettings.Textures, v => SRQualitySettings.Textures = v);

        internal static readonly EnumSetting<SRQualitySettings.ParticlesLevel> Particles = Group.Enum("particles", SRQualitySettings.ParticlesLevel.MEDIUM, "Particles", null, Video)
            .WithOptionKeys("l.particles_").WithLabelKey("l.particles").InSection(Quality)
            .Bind(() => SRQualitySettings.Particles, v => SRQualitySettings.Particles = v);

        internal static readonly EnumSetting<SRQualitySettings.ModelDetailLevel> ModelDetail = Group.Enum("modelDetail", SRQualitySettings.ModelDetailLevel.MEDIUM, "Model Quality", null, Video)
            .WithOptionKeys("l.model_detail_").WithLabelKey("l.model_detail").InSection(Quality)
            .Bind(() => SRQualitySettings.ModelDetail, v => SRQualitySettings.ModelDetail = v);

        internal static readonly EnumSetting<SRQualitySettings.WaterDetailLevel> WaterDetail = Group.Enum("waterDetail", SRQualitySettings.WaterDetailLevel.MEDIUM, "Shader Quality", null, Video)
            .WithOptionKeys("l.water_detail_").WithLabelKey("l.water_detail").InSection(Quality)
            .Bind(() => SRQualitySettings.WaterDetail, v => SRQualitySettings.WaterDetail = v);

        internal static readonly EnumSetting<SRQualitySettings.AntialiasingMode> Antialiasing = Group.Enum("antialiasing", SRQualitySettings.AntialiasingMode.NONE, "Antialiasing", null, Video)
            .WithOptionKeys("l.antialiasing_").WithLabelKey("l.antialiasing").InSection(Quality)
            .Bind(() => SRQualitySettings.Antialiasing, v => SRQualitySettings.Antialiasing = v);

        internal static readonly BoolSetting AmbientOcclusion = Group.Bool("ambientOcclusion", false, "Ambient Occlusion", null, Video)
            .WithLabelKey("l.ambient_occlusion").InSection(Quality)
            .Bind(() => SRQualitySettings.AmbientOcclusion, v => SRQualitySettings.AmbientOcclusion = v);

        internal static readonly BoolSetting Bloom = Group.Bool("bloom", true, "Bloom", null, Video)
            .WithLabelKey("l.bloom").InSection(Quality)
            .Bind(() => SRQualitySettings.Bloom, v => SRQualitySettings.Bloom = v);

        // ---- Audio (0–100 %, the game stores 0–1) ----------------------------------------------------------------

        internal static readonly IntSetting MasterVolume = Group.Int("masterVolume", 80, 0, 100, "Master", null, Audio)
            .WithLabelKey("l.master").InSection(Volume)
            .Bind(() => ToPercent(MasterBusOrNull()), v => SetVolume(MasterBusOrNull(), v));

        internal static readonly IntSetting MusicVolume = Group.Int("musicVolume", 50, 0, 100, "Music", null, Audio)
            .WithLabelKey("l.music").InSection(Volume)
            .Bind(() => ToPercent(ChildBus(MusicBus)), v => SetVolume(ChildBus(MusicBus), v));

        internal static readonly IntSetting SfxVolume = Group.Int("sfxVolume", 90, 0, 100, "Effects", null, Audio)
            .WithLabelKey("l.sfx").InSection(Volume)
            .Bind(() => ToPercent(ChildBus(SfxBus)), v => SetVolume(ChildBus(SfxBus), v));

        /// <summary>Forces the static fields to initialise (Core PreLoad), so the group exists before the UI opens.</summary>
        internal static void Init() => Main.Log.Debug($"Main settings: {Group.All.Count} options.");

        /// <summary>Before the settings window shows them: the current values.</summary>
        internal static void PrepareForWindow()
        {
            Group.PullFromGame(false);
            DisplayResolution.Refresh(); // [CHANGED]
        }

        // ---- Helpers ----------------------------------------------------------------------------------------------

        // Same match vanilla uses: the enum name equals the culture's two-letter language code.
        private static MessageDirector.Lang CurrentLanguage()
        {
            string code = SRSingleton<GameContext>.Instance.MessageDirector.GetCulture().TwoLetterISOLanguageName;
            foreach (MessageDirector.Lang lang in Enum.GetValues(typeof(MessageDirector.Lang)))
                if (lang.ToString().ToLowerInvariant() == code) return lang;
            return MessageDirector.Lang.EN;
        }

        private static SECTR_AudioBus _master, _music, _sfx;

        private static SECTR_AudioBus MasterBusOrNull()
        {
            if (_master == null && SECTR_AudioSystem.System != null) _master = SECTR_AudioSystem.System.MasterBus;
            return _master;
        }

        private static SECTR_AudioBus ChildBus(string name)
        {
            var cached = name == MusicBus ? _music : _sfx;
            if (cached != null) return cached;
            var master = MasterBusOrNull();
            if (master == null) return null;
            foreach (var bus in master.Children)
            {
                if (bus.name != name) continue;
                if (name == MusicBus) _music = bus; else _sfx = bus;
                return bus;
            }
            Main.Log.Warn($"Game settings: audio bus '{name}' not found.");
            return null;
        }

        private static int ToPercent(SECTR_AudioBus bus) =>
            bus != null ? Mathf.RoundToInt(bus.UserVolume * 100f) : throw new InvalidOperationException("audio not ready");

        private static void SetVolume(SECTR_AudioBus bus, int percent)
        {
            if (bus != null) bus.UserVolume = percent / 100f;
        }
    }
}
