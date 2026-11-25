using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace SlimecowCore
{
    // [CHANGED] Feature discovery and config sync, now public Core API. Scans the *module's* assembly (passed in),
    // not Core's own, and logs through the module's logger.
    // [SOURCE] General plugin-registry practice: reflection discovery of interface implementations.
    // [PERFORMANCE] Reflection and LINQ run once at PreLoad; Refresh is a plain loop, called only on config change.

    /// <summary>Discovers IFeature types in one module's assembly and syncs them with config.</summary>
    public sealed class FeatureRegistry
    {
        private readonly List<IFeature> _features = new List<IFeature>();
        private readonly ModLog _log;

        public IReadOnlyList<IFeature> Features => _features;

        /// <param name="harmonyIdPrefix">e.g. "slimecow.ecology".</param>
        /// <param name="assembly">The module's assembly to scan, usually <c>typeof(Main).Assembly</c>.</param>
        /// <param name="log">The module's logger, handed to every feature.</param>
        public FeatureRegistry(string harmonyIdPrefix, Assembly assembly, ModLog log)
        {
            _log = log;
            var types = assembly.GetTypes()
                .Where(t => typeof(IFeature).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface
                            && t.GetConstructor(Type.EmptyTypes) != null);
            foreach (var t in types)
            {
                var f = (IFeature)Activator.CreateInstance(t);
                f.Init(harmonyIdPrefix, log);
                _features.Add(f);
                _log.Debug($"Feature found: {f.Name} (config enabled: {f.ConfigEnabled})");
            }
            _log.Info($"Discovered {_features.Count} feature(s).");
        }

        /// <summary>Runs the PreLoad stage of every feature implementing <see cref="IPreLoadFeature"/>. Call from PreLoad.</summary>
        public void PreLoadAll()
        {
            foreach (var f in _features)
                if (f is IPreLoadFeature p) Run(f, p.PreLoad, "preloaded");
        }

        /// <summary>Initial apply. Call once from PostLoad.</summary>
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
                if (!f.AppliesLive) { _log.Warn($"{f.Name}: change applies on reload."); continue; }
                if (f.ConfigEnabled) Run(f, f.Enable, "enabled");
                else Run(f, f.Disable, "disabled");
            }
        }

        private void Run(IFeature f, Action action, string verb)
        {
            try { action(); _log.Info($"{f.Name}: {verb}."); }
            catch (Exception e) { _log.Error($"{f.Name}: not {verb}: {e}"); }
        }
    }
}
