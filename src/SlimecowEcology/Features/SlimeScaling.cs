using System.Collections.Generic;
using SlimecowCore;
using SlimecowCore.Settings;
using UnityEngine;

namespace SlimecowEcology.Features
{
    // [CHANGED] Global size scaling for slimes, largos and plorts, plus Rigidbody mass.
    // [SOURCE] Prefab approach as in the ResizeableSlimes mod (LookupDirector.GetPrefab + stored original scale);
    //          type sets from the game's Identifiable class (SLIME_CLASS / LARGO_CLASS / PLORT_CLASS / TARR_CLASS).
    // [PERFORMANCE] One pass over ~100 prefabs on Enable/Disable. Zero per-spawn and per-frame cost: every
    //               instance (new spawns, save loads, largo formation) inherits the prefab's scale and mass.

    /// <summary>
    /// Scales slime, largo and plort prefabs by the config values. Tarr and Gordos are never touched.
    /// Disable restores the original prefab values. Actors already in the world keep their current size.
    /// </summary>
    internal sealed class SlimeScaling : FeatureBase
    {
        public override string Name => "SlimeScaling";
        public override bool ConfigEnabled => ModSettings.ScalingEnabled.Value;

        // [CHANGED] Settings whose change re-applies the scaling live (prefabs only; existing actors come later).
        private static Setting[] ScaleSettings => new Setting[]
        {
            ModSettings.SlimeScale, ModSettings.LargoScale, ModSettings.PlortScale,
            ModSettings.PlortMatchesSlimeScale, ModSettings.MassExponent
        };

        private struct Original
        {
            public GameObject Prefab;
            public Vector3 Scale;
            public Rigidbody Body; // null if the prefab has none
            public float Mass;
        }

        private readonly Dictionary<Identifiable.Id, Original> _originals = new Dictionary<Identifiable.Id, Original>();

        protected override void OnEnable()
        {
            var lookup = GameContext.Instance != null ? GameContext.Instance.LookupDirector : null;
            if (lookup == null) throw new System.InvalidOperationException("LookupDirector not available yet.");

            Apply(lookup);
            foreach (var s in ScaleSettings) s.AnyChanged += Reapply; // [CHANGED] live changes
        }

        // Scales from the stored originals, so applying repeatedly never compounds.
        private void Apply(LookupDirector lookup)
        {
            float slime = ModSettings.SlimeScale.Value; // ranges are enforced by the settings themselves
            float largo = ModSettings.LargoScale.Value;
            float plort = ModSettings.PlortMatchesSlimeScale.Value ? slime : ModSettings.PlortScale.Value;

            int count = ScaleSet(lookup, Identifiable.SLIME_CLASS, slime)
                      + ScaleSet(lookup, Identifiable.LARGO_CLASS, largo)
                      + ScaleSet(lookup, Identifiable.PLORT_CLASS, plort);

            Log.Info($"Scaled {count} prefabs (slime {slime}, largo {largo}, plort {plort}, mass exp {ModSettings.MassExponent.Value}).");
        }

        private void Reapply()
        {
            var lookup = GameContext.Instance != null ? GameContext.Instance.LookupDirector : null;
            if (lookup != null) Apply(lookup);
        }

        protected override void OnDisable()
        {
            foreach (var s in ScaleSettings) s.AnyChanged -= Reapply; // matching unregister

            foreach (var o in _originals.Values)
            {
                if (o.Prefab == null) continue; // guard: prefab destroyed
                o.Prefab.transform.localScale = o.Scale;
                if (o.Body != null) o.Body.mass = o.Mass;
            }
            Log.Info($"Restored {_originals.Count} prefabs.");
        }

        /// <summary>Scales every prefab in <paramref name="ids"/> except Tarr and Gordos. Returns how many were scaled.</summary>
        private int ScaleSet(LookupDirector lookup, HashSet<Identifiable.Id> ids, float scale)
        {
            int count = 0;
            float massFactor = Mathf.Pow(scale, ModSettings.MassExponent.Value);
            foreach (var id in ids)
            {
                if (Identifiable.IsTarr(id) || Identifiable.IsGordo(id)) continue;

                var original = GetOriginal(lookup, id);
                if (original.Prefab == null) continue;

                original.Prefab.transform.localScale = original.Scale * scale;
                if (original.Body != null) original.Body.mass = original.Mass * massFactor;
                count++;
            }
            return count;
        }

        /// <summary>Returns the stored original values for a prefab, capturing them on first use. Prefab is null if none exists.</summary>
        private Original GetOriginal(LookupDirector lookup, Identifiable.Id id)
        {
            if (_originals.TryGetValue(id, out var cached)) return cached;

            var prefab = lookup.GetPrefab(id);
            if (prefab == null)
            {
                Log.Debug($"No prefab for {id}, skipped.");
                return default;
            }

            var body = prefab.GetComponent<Rigidbody>();
            var original = new Original
            {
                Prefab = prefab,
                Scale = prefab.transform.localScale,
                Body = body,
                Mass = body != null ? body.mass : 0f
            };
            _originals[id] = original;
            return original;
        }
    }
}
