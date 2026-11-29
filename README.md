# Golem Forge

*Merge the runes. Wake the golems.*

An Android merge puzzle + auto-battler built in Unity 6. Runes drop onto your forge grid. Merge identical runes into stronger tiers, arrange them into shapes, then tap a shape to summon an elemental golem. Golems march up the lane and fight the waves coming out of the portal on their own.

## How it plays
- **Merge:** drag a rune onto an identical rune (same element, same tier) to make the next tier (up to tier 4). Drop on an empty cell to move, or on a different rune to swap.
- **Shapes:** runes of one element in a shape glow. Tap one to summon:
  | Shape | Golem |
  |---|---|
  | Line of 3 | Golem |
  | L (4) | Armored golem (takes 35% less damage) |
  | T (4) | Golem with a war aura (+25% damage to golems nearby) |
  | Square (4) | Giant golem |
  | Cross (5) | Elite golem with a special power |
- **Elements:** Stone (tank, taunts), Ember (splash damage), Frost (ranged, slows/freezes), Moss (heals; unlock it in the Forge Tree).
- **Combos:** Ember + Frost close together make **Steam** (enemies miss half their attacks). Stone next to Moss gets **Overgrowth** (regenerates).
- **Pressure:** runes drop on a timer that speeds up each wave. A full grid **overheats**: no summons for 5 s. Enemies reaching the gate break forge cores.
- **Enemies:** Swarmlings, Shieldbearers (shield blocks most single-target damage), Hexers (lock runes in cages), Brutes, and **the Slag King** on wave 10.
- **Runs:** 10 waves. After waves 3, 6 and 9 you pick 1 of 3 blessings.
- **Forge Tree:** shards earned every run buy permanent upgrades: Moss runes, tier-2 drop chance, extra cores, a bigger army, a 6×6 forge, a longer preview.

Everything is procedural (low-poly meshes, sounds), so the project has **no art or audio assets** apart from the app icon.

## Build the APK on GitHub (no Unity install needed)
1. Repository secrets (Settings → Secrets and variables → Actions):
   - `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`: your Unity Personal license and account
   - optional but recommended: `ANDROID_KEYSTORE_BASE64` and `ANDROID_KEYSTORE_PASS` (alias `golemforge`). Without them the APK is debug-signed, which means a later build won't install over it.
2. Push to `main`, or open **Actions → Build Android APK → Run workflow**.
3. Each build on `main` is published as a GitHub Release (`GolemForge.apk`) and `hub/feed.json` is updated, so the Games Hub picks it up.

## Open it in Unity
- Unity **6000.0.73f1** (Unity 6 LTS) or newer. Press **Play** in any scene: the game starts itself.
- **Golem Forge → Configure Project** creates the scene and applies the Android settings (portrait, IL2CPP, ARM64, icon).

## Project layout
```
Assets/GolemForge/Scripts/
  Game.cs      world, camera fit, run flow (waves, runes, blessings), touch input
  Game.UI.cs   every screen and the HUD (IMGUI)
  Forge.cs     rune grid: spawn, move/merge/swap, shape detection, curses, visuals
  Battle.cs    the lane: golems and enemies, targeting, combat, combos, boss
  Data.cs      shapes, tiers, golem/enemy stats, wave builder, blessings
  Core.cs      boot, elements, save data, Forge Tree upgrades
  Models.cs    low-poly models (runes, golems, enemies, scenery)
  MeshKit.cs   low-poly mesh builder
  Fx.cs        chips, projectiles, rings, floating text
  Sfx.cs       synthesised sound effects
Assets/GolemForge/Resources/LowPoly.shader   vertex-colour flat-shaded lit shader
Assets/GolemForge/Editor/GolemForgeBuild.cs  project setup + CI build entry point
tools/make_icon.py                           regenerates the app icon
```
