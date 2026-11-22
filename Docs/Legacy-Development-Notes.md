# CatFishSlap: multiplayer prototype

## Phase 5.1: consecutive Slap resolution

After both players acknowledge a non-knockout Slap result, the host checks the preserved Fish totals before starting another RPS turn. If the defender is still at or above 15kg, that player attacks immediately in a second Slap. Only the completed attacker's Fish and Whale progress reset. A knockout instead ends the round; RPS resumes only when no eligible Slap remains. When both first cross 15kg in one Fish resolution, the existing priority is higher total weight, then the RPS winner on equal totals, then Player 1 on an exact-tie RPS result. This priority does not grant Player 1 unconditional precedence.

The Phase 5 normal build and one-PC launcher below remain the playable entry point. The deterministic independent-process runner in `Tools/phase4-multiplayer-test.ps1` now checks both attacker orders, synchronized consecutive Slaps without an intervening RPS turn, knockout precedence, and fresh-round event clearing. The original reported delay was reproduced against the old executable before the controller fix. The previous Phase 4 description below is historical except where clarified here.

## Phase 5: playable one-PC Windows build

The current graphical game starts in `Assets/Scenes/Phase5Multiplayer.unity`. Build it from Unity 6000.3.23f1 with **CatFishSlap > Phase 5 > Build Playable Windows Game**; the normal, windowed executable is `Builds/Phase5/CatFishSlap.exe` (keep its adjacent `_Data` directory and DLLs). The Phase 5 scene is first in Build Settings. The older Phase 1-4 scenes and test runners remain available. No test-only multiplayer hooks are enabled in this regular build.

For one-PC play, double-click `Playtest-CatFishSlap.bat` in the project root. It runs `Tools/launch-local-playtest.ps1`, opens two separate normal Windows players, arranges them side-by-side when the screen allows, and writes individual logs under `Builds/Phase5/PlaytestLogs/`. With a missing or stale build, close Unity and run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\launch-local-playtest.ps1 -Build`. The launcher prints process IDs and log paths. Close both using **Exit Game** or their window X. If your screen is too narrow for side-by-side windows, use Windows Snap or Alt+Tab. Both players continue receiving network updates while unfocused.

In the left window click **Host Game**. In the right window keep Server IP at `127.0.0.1` and click **Join Game**. Both should show 2/2 connected players. Each player clicks one of their three private RPS cards; after both lock, inspect the shared result and click Continue in each window. The winner chooses Boost (their next Fish) or Debuff (opponent's next Fish, if the opponent has weight). Both then receive private Fish draws; public HP and exact weight totals update. Repeat until 15kg starts a Slap. Each player selects Left/Right on all three rows and locks the pattern; the host resolves HIT/BLOCKED outcomes, damage, and HP. Continue through rounds until a player wins two; use **New Match** from the Host to replay. **Return to Menu**, **Disconnect**, and **Exit Game** provide clean navigation. Full checkbox instructions and troubleshooting are in `Docs/Phase5-Manual-Playtest.md`.

The local launcher does not change Fish odds, damage, authority, or network rules. The PlayMode suite covers scene setup and selected UI transitions; independent-process Probe regressions cover full gameplay but use synthetic UI events. A same-PC LAN-IP test checks address binding only. Actual two-PC LAN/firewall behavior is not verified; on a future second PC, run the same build and Join using the Host's IPv4 address with UDP 7777 allowed on its private-network firewall.

## Phase 4: full digital match

Open `Assets/Scenes/Phase4Multiplayer.unity` for the Phase 4 gameplay scene; the current regular build starts in the Phase 5 scene above. Phase 1–3 scenes remain separate regression targets; their sections below describe their historical phase boundaries, not the Phase 4 scene. Two players connect by direct IP, select private RPS cards, resolve a modifier and Fish draw, and repeat until a player reaches 15kg. That player becomes the Slap attacker. Both players privately choose a three-direction Left/Right pattern and lock it. Matching directions block; mismatches hit the defender for 1 HP each. The host computes all three outcomes once, applies damage once, and reveals the three outcomes sequentially. The attacker alone loses their collected Fish and Whale progress bonus after the reveal; the defender retains theirs if the round continues. Both players press Continue; another eligible player attacks next, otherwise RPS resumes.

Pattern decisions use host-controlled 10-second timers. An Ink Squid penalty refreshes to a non-stacking 3 seconds on the affected player's next Slap, reducing that player's decision window to 7 seconds; the status is consumed when that Slap begins. Missing patterns are generated by the host at expiry. The timeout policy and Ink target/expiration policy are prototype decisions. The UI countdown is informational; it cannot determine the outcome. Locked patterns are server-only until both are locked, then the resolved patterns and hit mask become public. Requests with invalid directions, a stale Slap ID, a duplicate lock, the wrong phase, or a disconnected sender are rejected by the host.

Players start each round at 3 HP, configurable in `Assets/Phase3/FishDeckConfig.asset`; HP is clamped to 0. Slap damage or Pufferfish can cause a round loss. The surviving player earns exactly one point. Both players acknowledge Round Complete to begin a fresh round: HP, Fish collections/weight, RPS hands, pending choices, Ink, and Slap state reset, while connections, identity, and round scores persist. The first player to 2 round wins wins the best-of-3 match. Only the host can start a New Match from Match Complete; either player can Return to Menu. Disconnect terminates the active match and clears its public/private state; a replacement client starts a fresh match rather than inheriting hidden cards. Fish draws already queued for a turn are not resolved after a Pufferfish knockout.

The host is authoritative for RPS/Fish/Slap transitions, timers, pattern validation, damage, HP, scores, and reset. Fish collections and RPS hands stay owner-targeted. A Slap comparison always evaluates all three locked positions, including positions after HP first reaches zero; HP never goes negative. The public result appears only after both patterns lock, while the UI reveals outcome lines one at a time. The Phase 3 simultaneous-threshold tie-break remains: larger total, then RPS winner, then Player 1. Fish rarity, Whale balance, and this tie-break remain provisional.

Create the scene, if absent, through **CatFishSlap > Phase 4 > Create Full Match Scene** or `-executeMethod CatFishSlap.Phase4.Editor.Phase4SceneBuilder.CreateScene`. Build the regular Windows player through **CatFishSlap > Phase 4 > Build Windows Player** or `-executeMethod CatFishSlap.Phase4.Editor.Phase4Build.BuildWindowsPlayer`; output is `Builds/Phase4/CatFishSlap.exe`. Build the test player with `-executeMethod CatFishSlap.Phase4.Editor.Phase4Build.BuildTestPlayer`, then run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\phase4-multiplayer-test.ps1` from the project root. The runner launches two independent Windows Unity processes over localhost and records PASS/FAIL, snapshots, and logs under `Builds/Phase4Probe/Runs/`. It exercises an entire match, invalid/private pattern handling, blocked/hit damage, Ink, attacker-only reset, Pufferfish defeat, timeout, disconnect, and rematch. `-JoinAddress <host IPv4>` is a same-PC LAN binding check, not a two-PC test. The probe and Fish forcing commands exist only under `CFS_MULTIPLAYER_TEST`; regular builds omit them. Run EditMode/PlayMode tests with Unity Test Runner or Unity batch mode using `-runTests -testPlatform EditMode|PlayMode -testResults <path>` (do not add `-quit` to test runs).

Manual verification still needed: open two visible builds at 1280x720 or larger, physically click Host/Join, all three RPS cards, modifier buttons, three Slap direction rows, Lock, Continue, New Match, and Return to Menu; inspect text wrapping, overlay visibility, role labels, timer, sequential result lines, and score/HP after a round. On two separate PCs on the same LAN, host on one, join using its IPv4 on the other, verify the same states and disconnect behavior, and account for firewall permission. Headless synthetic pointer tests do not prove rendered appearance, physical mouse behavior, or cross-PC firewall traversal. Direct-IP hosting has no encryption, relay, NAT traversal, account identity, or host migration; do not expose it publicly.

**Phase 4 verification (2026-10-14):** `phase4-editmode.xml` records 78/78 EditMode tests passed. `phase4-playmode.xml` records 0 authored PlayMode tests discovered. The independent-process Phase 4 runner passed 26/26 on localhost (`Builds/Phase4Probe/Runs/20261014-113754/report.json`) and 26/26 on this PC's Wi-Fi IPv4 (`Builds/Phase4Probe/Runs/20261014-114828/report.json`). Current-source regressions passed Phase 3 25/25 (`Builds/Phase3Probe/Runs/20261014-114152/report.json`), Phase 2 30/30 (`Builds/Phase2Probe/Runs/20261014-114324/report.json`), and Phase 1 11/11 (`Builds/Phase1Probe/Runs/20261014-114441/report.json`). `phase4-regular-build.log` records a successful production build; its `CatFishSlap.Phase2.dll` contains no probe/force-completion identifiers. A short headless production startup produced no exceptions in `phase4-regular-runtime.log`. The full-match end-to-end check passed, but rendered UI, physical mouse interaction, and two-PC LAN remain unverified, so overall Phase 4 verification is **PARTIAL**.

## Phase 3: multiplayer Fish progression

`Assets/Scenes/Phase3Multiplayer.unity` extends the existing host-authoritative RPS controller. The Phase 1 and Phase 2 scenes remain separate regression targets. Two players select RPS cards, see the result, and both press Continue. The winner then chooses **Boost** for their own next Fish or **Debuff** for the opponent's next Fish; an exact tie skips the choice. The host draws one Fish for each player, applies the chosen modifier to that Fish instance, resolves effects in host-then-client draw order, updates public totals, and either starts another RPS turn or stops in SlapPending. Fish identities and collections are sent only to their owners through targeted Netcode RPCs. Opponents receive weight, HP, Fish count, Ink status, and required public events, not the private collection. The RPS hand remains owner-targeted as in Phase 2.

**Confirmed rules:** Gold/Iron/Copper give 1/2/3kg respectively. Boost increases the winner's current drawn Fish; Debuff decreases the opponent's current drawn Fish and is unavailable while the opponent has 0kg accumulated. Individual and total Fish weights cannot be negative. A player who activates a Slap resets only their own accumulated Fish; the defender keeps theirs. The threshold is 15kg. Slap attacks, defense, and HP-based victory are not implemented here.

**Fish definitions:** Tilapia 3kg, Mackerel 4kg, Tuna 5kg, and Squid 6kg have no effect. Pufferfish 4kg is assigned to the drawer's chosen recipient, who gains its weight and loses 1 HP (minimum 0). Golden Tilapia 5kg heals 1 HP up to the configurable maximum of 3, or adds a provisional 2kg to its own effective weight at full HP. Ink Squid 6kg applies a public, configurable 3-second penalty to the opponent's next applicable Slap pattern decision; Phase 4 must use a nonnegative timer. Whale uses the temporary 0kg base-weight rule below. Wild Snake is 0kg and is publicly revealed; the opponent randomly steals one previously collected Fish from its drawer. If none exists, no theft occurs. Stolen Fish retain their effective weight and never replay one-time effects. Previously collected zero-weight Wild Snakes are eligible for later random theft.

**Temporary draw configuration:** `Assets/Phase3/FishDeckConfig.asset` contains editable non-depleting draw weights, not approved rarity percentages: Tilapia/Mackerel/Tuna/Squid **12 each**, Pufferfish/Golden Tilapia/Ink Squid **3 each**, Whale/Wild Snake **1 each** (total 59). Sampling normalizes these weights directly, uses one host-owned RNG, and has no anti-streak adjustment. The test build accepts `-cfs-fish-seed` and test-only forced draws. The regular build contains neither test control. The host never chooses draws based on who is winning.

**Accepted prototype and temporary effects:** Golden Tilapia's full-HP +2kg is stored on that Fish instance. Ink refreshes one non-stacking penalty; its precise applicable Slap target and consumption/expiration are Phase 4 decisions. Whale's temporary base is **0kg**, rather than combining a 15kg card with doubling. Its RPS modifier is applied to that drawn instance first, then its effect doubles the recipient's current total up to 15kg. The one-time extra progress is stored separately from card weights, survives a later Fish theft, and is cleared only when that player completes their own Slap. Wild Snake remains zero-weight even under Boost or Debuff; the modifier is consumed but has no weight effect. Pufferfish transfers the modified instance before its recipient's HP loss. Both Fish are resolved before threshold detection. If both cross 15kg in one turn, the larger total qualifies; equal totals favor the RPS winner, then Player 1. If HP reaches 0, HealthPending pauses gameplay and takes precedence over SlapPending while retaining the threshold candidate. These are explicit prototype tie-break/edge rules, not final balance decisions.

**Phase 4 boundary:** SlapPending blocks ordinary card actions. Only the development test build exposes a host-only simulated Slap completion, which resets the qualifying attacker's collection and Whale progress bonus, leaves the defender unchanged, and resumes RPS. Phase 4 must implement the real Slap pattern/timer, decide how and when Ink is consumed, resolve pending HP-zero and simultaneous-threshold cases, and call the equivalent completion operation. No actual Slap, defense, match victory, accounts, or cosmetics exist in Phase 3.

Run the playable scene from **CatFishSlap > Phase 3 > Create Fish Scene** if regeneration is needed (an existing scene is left untouched). Build from **CatFishSlap > Phase 3 > Build Windows Player**; the regular executable is `Builds/Phase3/CatFishSlap.exe`. For automated testing, run Unity EditMode tests, build **CatFishSlap > Phase 3 > Build Multiplayer Test Player**, then from the project root run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\phase3-multiplayer-test.ps1`. Reports, host/client/third logs, process IDs, and per-player snapshots are under `Builds/Phase3Probe/Runs/`. `-JoinAddress <host IPv4>` exercises this PC's LAN binding but is not a two-PC test. The probe dispatches synthetic pointer events; physical mouse interaction and visible rendering still require a manual smoke test. Keep the Phase 1 and Phase 2 test runners for regression checks. Unity's PlayMode runner currently discovers no authored tests.

The Phase 3 stabilization run passed **57/57 EditMode tests** (8 Phase 1, 17 Phase 2, 32 Phase 3), **25/25 live localhost checks**, **25/25 live same-PC LAN-IP checks**, **30/30 rebuilt Phase 2 checks**, and **11/11 Phase 1 checks**. Evidence is in `phase3-editmode.xml`, `Builds/Phase3Probe/Runs/`, `Builds/Phase2Probe/Runs/`, and `Builds/Phase1Probe/Runs/`. The PlayMode runner discovered zero tests. Visible rendering, physical mouse behavior, firewall traversal, and a genuine two-PC LAN session remain **NOT TESTED**.

At 1280x720 or larger, open two regular player windows, Host Game in one, and Join Game with `localhost` or the host's LAN IPv4 address in the other. Check that the left RPS and right Fish panels are readable and do not overlap; click through a result, both Continue buttons, a winner's Boost/Debuff decision, the private Fish lists, HP/weight progress, and a Pufferfish recipient choice. Test a second machine separately for firewall and real LAN behavior. Direct-IP Transport is not an encrypted, authenticated Internet service.

## Phase 2: multiplayer RPS cards

`Assets/Scenes/Phase2Multiplayer.unity` is the playable RPS prototype. It keeps the Phase 1 host/join, two-player limit, identity, count, and disconnect flow. The separate `Phase1Multiplayer.unity` scene and its test runner remain available for regression checks. In the Phase 2 scene, each player sees a private three-card hand, selects one card, waits for both selections to lock, sees the public result, and presses **Continue**. The host advances only after both players continue.

Each card has a unique ID, Rock/Paper/Scissors symbol, and Copper/Iron/Gold material. Starting hands contain exactly one of each symbol; each material is drawn independently with equal odds. Symbol comparison takes priority over material: Rock beats Scissors, Paper beats Rock, and Scissors beats Paper. Matching symbols compare Gold > Iron > Copper. A winner's available modifier is Gold ±1kg, Iron ±2kg, or Copper ±3kg. The result records that magnitude for future Fish integration; Phase 2 does not apply it to fish or cumulative weight.

The host alone holds both full hands, validates card ID and RPS turn ID, rejects duplicate/stale/foreign selections, resolves the battle, and draws replacements. Each client receives only its own hand via a targeted Netcode RPC. Played cards and results become public only after both players lock. Every used card is consumed and replaced, keeping each hand at three. Replacement draws are independent and uniform across the nine symbol/material combinations; duplicates are allowed. Card IDs do not repeat during a player session.

**Provisional rules:** An exact symbol-and-material tie has no winner or modifier; both cards are consumed and replaced, then both players may continue to another RPS turn. The virtual draw pool never depletes and has no reshuffle. These rules are isolated in `RpsRules` and the turn controller for later review.

Open the Phase 2 scene and press Play, then Host Game in one instance and Join Game from another using `localhost` or the host's LAN IPv4 address. The three card buttons show material, symbol, and modifier. Status and result labels show the active phase and resolved public information. The Phase 2 scene is first in Build Settings; the Phase 1 scene remains available separately.

Run the Phase 2 unit and Phase 1 regression tests from Unity Test Runner in **EditMode**, or batch mode with `-runTests -testPlatform EditMode -testResults phase2-stabilization-editmode.xml` (do not combine `-runTests` with `-quit`). Build a test-only Windows player through **CatFishSlap > Phase 2 > Build Multiplayer Test Player**, or `-executeMethod CatFishSlap.Phase2.Editor.Phase2Build.BuildTestPlayer`. From the project root, run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\phase2-multiplayer-test.ps1`. It drives independent Unity players through localhost and writes `report.json`, snapshots, and logs under `Builds/Phase2Probe/Runs/`. The probe dispatches synthetic UI pointer-click events; it does not move a physical mouse. To check the host's LAN binding on one PC, rerun with `-JoinAddress <host IPv4>`. This is not a two-PC LAN test. The optional `-GraphicalCapture` switch saves diagnostic PNGs, but hidden-window captures were black on this machine and do not verify rendering. The `CFS_MULTIPLAYER_TEST` probe is excluded from the regular build. Build the regular player through **CatFishSlap > Phase 2 > Build Windows Player**, or `-executeMethod CatFishSlap.Phase2.Editor.Phase2Build.BuildWindowsPlayer`; output is `Builds/Phase2/CatFishSlap.exe`.

The unused legacy `CardData` authoring type now labels its middle tier Iron at the same serialized value as Silver, allows fish weights through 15kg, and its Copper Rock asset records a 3kg modifier. The active RPS system has no dependency on `CardData`; `RpsRules` remains the source for live card comparison and modifier calculation. Phase 2 does not implement Fish cards, buff/debuff application, 15kg progression, Slap rounds, HP, or match victory.

### Manual Phase 2 UI check

1. Open `Assets/Scenes/Phase2Multiplayer.unity` in Unity 6000.3.23f1 and press Play, or launch `Builds/Phase2/CatFishSlap.exe`. At a 1280x720 or larger window, inspect the title, IP field, Host Game and Join Game buttons, and text spacing. Physically click Host Game.
2. Launch a second copy of the same build, enter `localhost`, and physically click Join Game. Both windows should show two connected players, identity, RPS turn 1, and three readable material/symbol/weight buttons. Each window should show only its own hand (the combinations may match by chance), and neither should show the Phase 1 counter button.
3. Click one card in the host window. Its cards should disable, the host should show a waiting message, and the client's selected card should not be revealed. Click a card in the client window. Both should show the same played cards, winner or tie, and modifier; card buttons should be disabled while Continue is available.
4. Click Continue in only one window and verify both remain on the result. Click Continue in the other window and verify the next turn has three cards each. Disconnect and reconnect the client, then verify a fresh turn 1 hand and menu/session transitions. Inspect for clipped or overlapping text throughout.

### Manual two-PC Phase 2 LAN check

1. Put the same Windows build on two computers on the same LAN. Allow the build and inbound UDP 7777 through the host PC's private-network firewall; check that both machines can reach each other.
2. On PC 1, run the build and click Host Game. Use `ipconfig` on PC 1 to find its LAN IPv4 address. On PC 2, enter that address (not `localhost`) and click Join Game.
3. Verify both player counts, private hands, locked-selection privacy, identical public results, replacement cards, another turn after both Continue clicks, and disconnect/reconnect behavior. Record each player's log if any step fails.

The stabilization run passed **25/25 EditMode tests**, **30/30 live checks over localhost**, **30/30 live checks using this PC's own LAN IPv4 address**, and **11/11 rebuilt Phase 1 regressions**. Unity's PlayMode runner discovered **0 authored tests**; the independent player-process checks cover live networking and synthetic UI events instead. Physical mouse clicks, rendered appearance, firewall traversal, and two separate PCs remain **NOT TESTED** here. Hidden-window diagnostic screenshots were black and were not counted as visual evidence. The exact-tie policy and unlimited nine-combination draw pool remain provisional for balancing.

## Phase 1: multiplayer foundation

CatFishSlap is a planned 1v1 competitive card game. This phase only supplies a local-IP networking test: a host, one client, visible connection state, a synchronized player count, and a host-controlled counter. It does not implement cards, fish, weight, slap rounds, health, or matchmaking.

## Project and requirements

- Unity Editor: **6000.3.23f1**, as recorded in `ProjectSettings/ProjectVersion.txt`.
- Existing UI and input packages: `com.unity.ugui` and `com.unity.inputsystem`.
- Phase 1 packages: `com.unity.netcode.gameobjects` **2.13.3** and `com.unity.transport` **2.7.4**, installed through Unity Package Manager and recorded in `Packages/manifest.json`.
- The network uses Unity Transport over UDP **7777**. The host listens on all local IPv4 interfaces. `localhost` maps to `127.0.0.1` for same-PC testing. 

Unity's [6000.3 Netcode package listing](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-preview/com-unity-netcode-gameobjects) and [6000.3 Transport listing](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-safe/com-unity-transport) describe the package versions available for this Editor line. The installer requests package IDs so Package Manager chooses and records the actual compatible versions in `Packages/manifest.json` and `Packages/packages-lock.json`.

## Project structure

- `Assets/Scenes/MainGame.unity`: existing game scene, left unchanged.
- `Assets/Scenes/SampleScene.unity`: existing template scene, left unchanged.
- `Assets/Phase1/Runtime`: connection admission policy, network state, session controller, and UI view.
- `Assets/Phase1/Editor`: command that creates `Assets/Scenes/Phase1Multiplayer.unity` and places it first in Build Settings. The scene has been generated in this checkout.
- `Assets/Phase1/Tests/Editor`: EditMode tests for the admission and IPv4 policies.
- `Assets/Editor/ProjectBootstrap`: Package Manager installer that works before Netcode is installed.

The Phase 1 runtime and scene-builder assemblies activate only after Netcode and Transport are installed. This keeps the existing project importable before those packages arrive.

## Exact Unity Editor setup

1. In Unity Hub, choose **Add project from disk** and select the `CatFishSlap-Core` directory containing `Assets`, `Packages`, and `ProjectSettings`.
2. Open it with Unity **6000.3.23f1** and check the Console for errors. This checkout has already opened successfully in batch mode.
3. Confirm `com.unity.netcode.gameobjects` and `com.unity.transport` appear under **Window > Package Management > Package Manager > In Project**. If restoring an older checkout without them, select **CatFishSlap > Phase 1 > Install Networking Packages** and wait for compilation.
4. Open `Assets/Scenes/Phase1Multiplayer.unity`. If restoring an older checkout without this scene, select **CatFishSlap > Phase 1 > Create Networking Scene** once. The command refuses to overwrite an existing Phase 1 scene.
5. Confirm the scene contains `NetworkManager` with `NetworkManager` and `UnityTransport`, `SessionState` with `NetworkObject` and `Phase1SessionState`, one `Canvas`, one `EventSystem`, and `SessionController`.
6. Open **File > Build Profiles**. `Phase2Multiplayer` is now scene 0; the Phase 1 test build command selects `Phase1Multiplayer` explicitly.
7. Open **Window > General > Test Runner**, select **EditMode**, and run `Phase1ConnectionPolicyTests`.

If the new scene command is missing after package installation, check the Console for compilation errors and verify both package IDs in `Packages/manifest.json`. If Unity reports that an assembly definition cannot resolve Netcode, finish the package import and reopen the project.

## Run on one PC

1. Open `Assets/Scenes/Phase1Multiplayer.unity` and press **Play** in the Editor.
2. Select **Host Game**. The host should show **Player 1**, **Host**, and **Connected Players: 1/2**.
3. In **File > Build Profiles**, build a Windows standalone player with `Phase1Multiplayer` as scene 0. Launch that build as the second process.
4. Leave the address as `localhost` in the build and select **Join Game**. Both processes should show **Connected Players: 2/2**.
5. Select **Increase Counter** in the host. Each press should add one on both screens; the client has no counter button.
6. Launch a third build and try **Join Game**. It should display **Session is full (2/2)**.
7. Disconnect the client. The host should return to **1/2**. Disconnect the host; clients should return to the menu with a disconnection message. Host again and confirm the counter starts at 0.

## Run on two PCs on the same LAN

1. Build and run the same version of the Phase 1 scene on both computers.
2. On the host PC, allow the built game through the firewall for private networks and allow inbound UDP **7777**. Select **Host Game**.
3. Find the host PC's local IPv4 address using `ipconfig` (for example, `192.168.1.20`).
4. On the client PC, enter that IPv4 address and select **Join Game**. `localhost` only works when both processes run on one PC.
5. Verify the player count and counter in both windows, then disconnect each side in turn.

## Connection problems

- **Could not start host**: another process may already be using UDP 7777. Close the old host before starting a new one.
- **Timed out**: verify the host is running, the IPv4 address is correct, both PCs share a reachable LAN, and the firewall permits UDP 7777.
- **Session is full**: disconnect the current client before another joins. This phase supports exactly one host and one client.
- **Version or scene mismatch**: rebuild both players from the same project revision and keep `Phase1Multiplayer` as scene 0.
- **Input does not respond**: check that the scene has exactly one EventSystem with `InputSystemUIInputModule` and that Unity's Input System package is present.

## Automated localhost multiplayer test

The test-only player is built through **CatFishSlap > Phase 1 > Build Multiplayer Test Player**, or by running Unity in batch mode with `-executeMethod CatFishSlap.Phase1.Editor.Phase1IntegrationBuild.BuildPlayer`. The build lives at `Builds/Phase1Probe/CatFishSlapProbe.exe` and enables `CFS_MULTIPLAYER_TEST` only for that build; the regular player excludes the probe code.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\phase1-multiplayer-test.ps1` from the project root. The script starts three independent Windows players on localhost, invokes the scene's button handlers, and saves a `report.json` plus one Unity log per process under `Builds/Phase1Probe/Runs/`. It checks hosting, joining, both player-count labels, synchronized counter changes, client authority, full-session rejection, both disconnect directions, reconnection, and counter reset.

The latest run passed all 11 checks. The probe also ran successfully twice before button-handler coverage was added. The standard Windows player rebuilt successfully afterward, and its runtime assembly contains no probe marker. These tests use headless players, so physical pointer input, rendered appearance, and a two-PC LAN connection remain untested.

## Known limits and next phase

Unity imported the project, compiled the Phase 1 assemblies, generated the scene, passed all 8 EditMode tests, built a Windows standalone player at `Builds/Phase1/CatFishSlap.exe`, and passed the automated three-process localhost test above. The steps under "Run on one PC" and "Run on two PCs" remain useful for a visual and LAN smoke test. Direct IP has no account identity, encryption, Relay, Lobby, NAT traversal, or host migration. Do not expose this prototype as a public Internet service.

The legacy `CardData` authoring labels and Copper Rock sample asset have been aligned with Iron, 15kg, and Copper's 3kg modifier without changing serialized enum values. Phase 3 should decide whether those older ScriptableObject assets will be integrated with the live RPS and Fish systems; they are not used by Phase 2 gameplay.
