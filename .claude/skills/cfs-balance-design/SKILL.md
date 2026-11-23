---
name: cfs-balance-design
description: Game design and balance work for CatFishSlap: tune fish weights/draw odds, threshold, HP, Slap damage and timers, review fairness and pacing, propose new cards or mechanics, and validate with bot simulation. Use for "is this fair", "too long/short", "add a mechanic", or difficulty tuning.
---

# CatFishSlap balance and game design

## Core loop (for reference)
RPS with materials -> winner Boosts self or Debuffs opponent (Copper 3, Iron 2, Gold 1 kg) -> pond pick of hidden fish (8 slots, 12 s per pick) -> fish effects -> reach 15 kg threshold -> Slap (hidden 3-slot Left/Right patterns, 10 s, each mismatch deals damage) -> 0 HP wins the round -> best of three.

## Tunables and where they are
- Per-fish base kg, draw weight, effect: `FishDeckConfig` / `FishDeckConfig.asset`.
- Max HP (default 3), threshold (default 15 kg), Ink time penalty (default 3 s): `FishDeckConfig`.
- Slap damage per hit (`slapDamagePerHit`, default 1), decision seconds (`slapDecisionSeconds`, default 10), reveal time: serialized fields on `MatchFlowController`.
- Pond size and pick time: constants `PondCardCount`, `PondPickSeconds`.
- Draw odds: `FishMatch.Probability(type)`.

## Balance questions to ask
- **Tempo:** average turns to first threshold, average match length, snowballing (does the first Slap win the match?). Aim for matches that feel decided late.
- **Comeback:** can a player at 1 HP recover (Golden Glow, Pufferfish gambits, steals)?
- **Swing size:** is a single fish (Wild Snake steal, Tail Splash doubling) worth more than a full RPS win? Cap runaway effects.
- **Information:** the Slap is a 3-bit guessing game (each mismatch = a hit). Pure random play has a fixed expected damage; check bots and humans cannot trivially exploit defaults or patterns. Consider mixed-strategy depth, not just luck.
- **Fairness:** when both players qualify to Slap with equal weight and an RPS tie, Player 1 attacks first (a provisional fallback; the user's rationale is unknown). An exact RPS tie skips the modifier and alternates the pond's first pick by turn parity. Check neither gives the host a measurable edge.
- **Luck vs skill:** RPS card choice, pond choice, Boost/Debuff, and Slap reads are the skill lanes; keep at least two meaningful decisions per turn.

## Known open design questions (from the Codex briefing; do not change without the user's decision)
- Draw weights are provisional: 12 each for Tilapia/Mackerel/Tuna/Squid, 3 each for Pufferfish/Golden Tilapia/Ink Squid, 1 each for Whale/Wild Snake. Final rarity is undecided.
- The older digital spec (FC01) says an exact RPS tie replays RPS without Fish; the live code skips the modifier and still runs the pond. Whether the user approved the change is unknown.
- FC01 says Whale and Wild Snake are discarded after use and Whale ignores modifiers; live code keeps them in the collection (Whale takes the modifier, Wild Snake ignores it).
- FC01 specifies timeouts for RPS selection and Boost/Debuff; live code has timeouts only for pond picks and Slap. RPS, Boost/Debuff and Pufferfish choices can wait forever (AFK/surrender and deck recycling undecided).

## Method
1. Write the hypothesis and the metric (e.g. "player 1 win rate over 10,000 seeded matches stays within 48 to 52%").
2. Use the headless simulation (`Assets/Gameplay/MatchFlow/Runtime/MatchSimulation.cs`, editor entry `SimulationRunner.cs`, bots in `BotPolicy.cs`, doc `Docs/Phase6-Bots-And-Simulation.md`). Run with fixed seeds so results are repeatable. Change one variable at a time.
3. Report numbers with sample size, seeds and bot difficulties. Do not claim balance from a handful of manual games.
4. Prefer data changes in `FishDeckConfig` over code changes; keep new mechanics behind the pure-rules classes with EditMode tests (see `cfs-gameplay-dev`).
5. Anything that changes rules also needs UI text and tutorial/help updates (see `cfs-ui-ux`) and test updates (`cfs-game-tester`).

## Proposing a new mechanic
Give: player-facing description in one sentence, the decision it adds, how it can be countered, the worst-case snowball, which files change, hidden-info implications (netcode), art/audio needs, and how to simulate it. Present 2 to 3 variants with a recommendation. Get the user's design decision before implementing.
