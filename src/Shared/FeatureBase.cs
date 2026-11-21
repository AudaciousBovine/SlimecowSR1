using System.Reflection;
using HarmonyLib;

namespace Slimecow.Shared
{
    // [CHANGED] Base class for all features (scaffold).
    // [SOURCE] Harmony 2 API: CreateClassProcessor per nested class, because 2.2.1 has no PatchCategory (2.3+).
    // [PERFORMANCE] Reflection over nested types only on Enable, which is rare. Nothing per frame.

    /// <summary>
    /// Base feature with its own Harmony instance. Put [HarmonyPatch] classes as nested
    /// types inside the feature: Enable patches only those, Disable unpatches only this id.
    /// </summary>
    internal abstract class FeatureBase : IFeature
    {
        public abstract string Name { get; }
        public abstract bool ConfigEnabled { get; }
        public virtual bool AppliesLive => true;
        public bool IsEnabled { get; private set; }

        protected Harmony Harmony { get; private set; }

        public void Init(string harmonyIdPrefix)
        {
            Harmony = new Harmony($"{harmonyIdPrefix}.{Name.ToLowerInvariant()}");
        }

        public void Enable()
        {
            if (IsEnabled) return;
            foreach (var t in GetType().GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
                if (t.IsDefined(typeof(HarmonyPatch), false))
                    Harmony.CreateClassProcessor(t).Patch();
            OnEnable();
            IsEnabled = true;
        }

        public void Disable()
        {
            if (!IsEnabled) return;
            OnDisable();
            Harmony.UnpatchAll(Harmony.Id);
            IsEnabled = false;
        }

        protected virtual void OnEnable() { }
        protected virtual void OnDisable() { }
    }
}
