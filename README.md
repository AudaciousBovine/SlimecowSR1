# Slimecow

Slime Rancher 1 mod suite for SRML. Three independent mods; shared code in `src/Shared/` is compiled into each (no shared DLL).

| Mod | Features |
|---|---|
| SlimecowQoL | UI scaling, extra vac slots, VacBack remake |
| SlimecowSurvival | Vac energy, stamina, crouch + stealth, night Tarr |
| SlimecowEcology | Global slime / largo / plort scaling |

## Setup
1. Install Slime Rancher + SRML.
2. Copy `Directory.Build.user.props.example` to `Directory.Build.user.props` and set `GamePath`.
3. `dotnet build Slimecow.slnx`. Each DLL is copied to `<Game>/SRML/Mods/`.
   - Build without deploying: `dotnet build -p:ModsPath=none`

AI working notes: `src/.aidevs/` (CLAUDE.md, STATUS.md, status/).

Targets .NET Framework 4.7.2 (same as SRML). Assembly-CSharp is publicized at build time by `BepInEx.AssemblyPublicizer.MSBuild`. No game DLLs are committed.

## Adding a feature
Create a class in `src/<Mod>/Features/` deriving from `FeatureBase`:

```csharp
internal sealed class SlimeScaling : FeatureBase
{
    public override string Name => "SlimeScaling";
    public override bool ConfigEnabled => Config.slimeScalingEnabled;

    [HarmonyPatch(typeof(SomeClass), "SomeMethod")]
    private static class Patch { static void Postfix() { } }
}
```

`FeatureRegistry` finds it automatically. Nested `[HarmonyPatch]` classes are applied on `Enable()` under the feature's own Harmony id (`slimecow.<mod>.<feature>`) and removed on `Disable()`. Override `AppliesLive => false` if it can't toggle at runtime.

See [docs/plan.md](docs/plan.md) for the roadmap.
