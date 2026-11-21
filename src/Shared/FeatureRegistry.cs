using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Slimecow.Shared
{
    // [CHANGED] Feature discovery and config sync (scaffold).
    // [SOURCE] General plugin-registry practice: reflection discovery of interface implementations.
    // [PERFORMANCE] Reflection and LINQ run once at PreLoad; Refresh is a plain loop, called only on config change.

    /// <summary>Discovers IFeature types in the mod's assembly and syncs them with config.</summary>
    internal sealed class FeatureRegistry
    {
        private readonly List<IFeature> _features = new List<IFeature>();
        public IReadOnlyList<IFeature> Features => _features;

        public FeatureRegistry(string harmonyIdPrefix)
        {
            var types = typeof(FeatureRegistry).Assembly.GetTypes()
                .Where(t => typeof(IFeature).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface
                            && t.GetConstructor(Type.EmptyTypes) != null);
            foreach (var t in types)
            {
                var f = (IFeature)Activator.CreateInstance(t);
                f.Init(harmonyIdPrefix);
                _features.Add(f);
                Log.Debug($"Feature found: {f.Name} (config enabled: {f.ConfigEnabled})"); // [CHANGED] discovery trace
            }
            Log.Info($"Discovered {_features.Count} feature(s).");
        }

        /// <summary>Runs the PreLoad stage of every feature implementing <see cref="IPreLoadFeature"/>. Call from PreLoad.</summary>
        public void PreLoadAll()
        {
            // [CHANGED] Registration stage; runs regardless of config so keybinds etc. always exist.
            foreach (var f in _features)
                if (f is IPreLoadFeature p) Run(f, p.PreLoad, "preloaded");
        }

        /// <summary>Initial apply. Call once at startup.</summary>
        public void ApplyAll()
        {
            foreach (var f in _features)
                if (f.ConfigEnabled) Run(f, f.Enable, "enabled");
        }

        /// <summary>Re-sync after a config change. Features that can't toggle live are skipped.</summary>
        public void Refresh()
        {
            foreach (var f in _features)
            {
                if (f.ConfigEnabled == f.IsEnabled) continue;
                if (!f.AppliesLive) { Log.Warn($"{f.Name}: change applies on reload."); continue; }
                if (f.ConfigEnabled) Run(f, f.Enable, "enabled");
                else Run(f, f.Disable, "disabled");
            }
        }

        private static void Run(IFeature f, Action action, string verb)
        {
            try { action(); Log.Info($"{f.Name}: {verb}."); }
            catch (Exception e) { Log.Error($"{f.Name}: not {verb}: {e}"); }
        }
    }
}
