# Spec: Slap move triplet

Status: implemented 2026-12-06 (rules, bot, status view, Slap UI). Needs a balance pass.

## Rule
Each Slap has three steps. At each step both players secretly pick a move, locked together as before (same lock, timer, reveal one step at a time).

| Attacker move | Stopped by (Blocked) | Beats (Hit, 1 damage) | Otherwise (Glance, 0 damage) |
|---|---|---|---|
| Whack | Guard | Dodge | Counter |
| Sweep | Dodge | Counter | Guard |
| Poke | Counter | Guard | Dodge |

Moves are stored as ints 0 to 2 in the existing `SlapResult` fields (Attack0..2, Defense0..2). `HitMask` marks Hit steps only; Glance is derived with `SlapRound.Outcome`.

## Acceptance criteria
1. `SlapRound.Valid` accepts only three ints in 0..2; anything else is rejected on the server.
2. `SlapRound.Outcome` matches the table for all nine pairs (EditMode test).
3. Every attack is blocked by exactly one defense and hit by exactly one.
4. Damage is 1 per Hit step; Glance deals `SlapRound.GlanceDamage` (0).
5. A timeout picks three random moves in 0..2; the bot picks three random moves in 0..2.
6. The attacker's buttons read WHACK / SWEEP / POKE and the defender's GUARD / DODGE / COUNTER; the reveal shows HIT, BLOCKED or GLANCE per step.
7. No move is visible to the rival before both have locked (unchanged: server-only until resolve).
8. Existing 0/1 test patterns still submit and resolve.

## Open balance questions
- Random play now hits 1/3 of steps (was 1/2); expected damage per Slap falls from 1.5 to 1.0. Raise `GlanceDamage`, damage per hit, or HP pressure if matches feel slow. Check with the bot simulation.
- Counter has no bonus yet (no reflect). Add one only if Counter feels dead.
- Poke has a generic thrust pose; Whack and Sweep reuse the left and right swings.
