---
name: cfs-animation-vfx
description: Create or tune CatFishSlap animation and visual effects (Fisher Cat cutout poses, card flight, pond fish shadows, slap strikes, shield shatter, pooled bursts and ripples, result screens). Use for "add an animation", "make hits feel better", juice, timing or performance of effects.
---

# CatFishSlap animation and VFX

## Current system
- **Cutout character animation:** `Assets/UI/Playtest/Runtime/FisherCatAnimator.cs`. UI-space rig of `RectTransform` pivots (`BodyMotion/Body`, `HeadPivot`, arm/leg/tail pivots, `WeaponGrip`, `ShieldGrip`). Poses: Idle, Attack, Block, Hit, Victory, Defeat, ResultVictory, ResultDefeat.
- **Cards:** `CardFlightView.cs`, `PhysicalDeckView.cs`, `FishCardView.cs`.
- **Pond:** `PondFishShadows.cs`; **bursts:** `PooledUiBurst.cs` (one reusable click-through 2D burst; water style option).
- **Particle textures:** Kenney CC0 pack under `Assets/Resources/VisualEffects/Kenney` (ripple, star, slash).
- **Slap presentation:** `SlapBattlePresentation.cs`.

## Hard rules
1. **Animation is cosmetic.** Outcome (hit/block, HP, winner) always comes from `MatchFlowController` state. Animation reads it; it never drives it. Do not gate game flow on an animation finishing. Server-side reveal timing is `slapRevealSeconds` and 0.85 s pond transitions; if an animation needs more time, change those timers deliberately and test.
2. **Trigger from already visible events** (a published phase change, serial, or reveal step) so both clients play the same thing without extra RPCs.
3. **Pool and reuse.** No per-frame allocations, no `Instantiate`/`Destroy` in hot paths; follow `PooledUiBurst`. Use `Time.unscaledTime` like the existing presentation code.
4. **Look at the hierarchy before editing.** The animator finds children by name (`"BodyMotion"`, `"HeadPivot"`...). Renaming a child silently breaks it; the animator logs `[CFS-CAT]` errors.
5. **Mirror and role aware.** The animator handles `mirror` and `attacker`; check both sides and both attacker/defender roles for any new pose.

## Animation principles to apply
- **Anticipation -> action -> follow-through** for attacks (wind-up pull-back, fast strike, slight overshoot, settle).
- **Squash/stretch and ease curves** over linear motion; avoid more than ~0.3 s for common actions so rounds do not feel slow.
- **Hit-stop and flash** (1 to 3 frames pause, `impactFlash`) sell impact; pair with an SFX cue (`cfs-audio-art-assets`).
- **Readable silhouette** and clear distinction between HIT (damage, crack/fragments) and BLOCKED (shield, shatter count).
- **Stagger the three Slap steps** so each pattern slot is individually readable.
- **Reduced motion:** keep key information (HIT/BLOCKED text, HP) visible without needing the animation.

## Workflow
1. State the moment (trigger state, duration, who sees it, what it communicates).
2. Add the pose or effect as a new case or pooled component; keep inspector/theme values rather than magic numbers.
3. Play in the 2-window playtest (`Playtest-CatFishSlap.bat`); check host and client, attacker and defender, and window focus loss.
4. Profile: no GC spikes during Slap reveal or pond refill.
5. Report what you saw and what you did not (e.g. "viewed in game; not frame-profiled").
