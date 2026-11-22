# Phase 5 one-PC manual playtest

Use the normal Windows build, not a Probe build. Double-click `C:\Projects\CatFishSlap\Playtest-CatFishSlap.bat`. If the build is missing, open `C:\Projects\CatFishSlap\Game` in Unity 6000.3.23f1 and choose **CatFishSlap > Playtest > Build Playable Windows Game**, then run the batch file again. The launcher opens two independent game windows and saves separate logs under `C:\Projects\CatFishSlap\Logs\Playtests`. On a narrow display, use Windows Snap (Win+Left / Win+Right) or Alt+Tab. Click a window to focus it before clicking its control. The normal game uses real rules and UDP port 7777.

## Startup and connection

- [ ] Two visible, windowed CatFishSlap menus open without startup errors or black screens.
- [ ] Both show the game title, Server IP field (default `127.0.0.1`), Host Game, Join Game, and Exit Game.
- [ ] Click **Host Game** in the left window. It shows Player 1, Host, and waits for another player without showing zero HP.
- [ ] Click **Join Game** in the right window. Both show `Connected Players: 2/2` and correct Player 1/Player 2 identities.
- [ ] Switch focus several times. Both windows continue updating; neither disconnects.

## RPS and Fish

- [ ] Each player sees three readable, clickable RPS cards with symbol, material, and modifier. Only that player's private hand appears.
- [ ] Click one Host card. Its selection locks and the Client's card remains hidden. A second click does not submit another selection.
- [ ] Click one Client card. Both windows show the same public cards, winner or tie, and available modifier.
- [ ] Click Continue in one window only; the result waits. Click Continue in the other.
- [ ] The RPS winner can choose **Boost** or **Debuff**; the other player cannot. Debuff is disabled when the opponent has zero accumulated weight.
- [ ] After the choice, each player sees only their own Fish collection and last draw. Both show the same public HP, exact weights, and progress to 15kg. The opponent's Fish identities stay hidden.
- [ ] If Pufferfish appears, use its on-screen recipient buttons and verify its HP/weight event. Note other special Fish effects if drawn; they are probabilistic in the normal build.

## Slap, victory, and repeat

- [ ] Continue RPS and Fish turns until a player reaches 15kg and a Slap starts.
- [ ] The attacker and defender labels are correct. In each window choose Left or Right in each of three rows and check the pattern preview.
- [ ] Click Lock Pattern in each window. Locked choices stay locked. The host-controlled timer continues when either window loses focus; timeout can fill an unfinished pattern.
- [ ] Both windows reveal three HIT/BLOCKED outcomes in order, damage, and remaining HP. Click Continue in both windows to resume when appropriate.
- [ ] When both players reach at least 15kg in the same Fish resolution, note which player attacks first. The higher weight has priority; at equal weight, the RPS winner has priority, then Player 1 on an exact RPS tie.
- [ ] Match all three defense directions to block the first Slap, then click Continue in both windows. If the defender still has at least 15kg, their Slap should start immediately, with no RPS card selection or Fish draw between Slaps. The first attacker's weight should be 0kg and the second attacker's weight preserved until their Slap finishes.
- [ ] If the first Slap reduces its defender to 0 HP, the round result should appear instead of a second Slap.
- [ ] Play until one player reaches 0 HP. The round winner and updated score appear in both windows. Continue to the next round.
- [ ] Complete a best-of-3 match. Both windows show the winner and final score; Host starts New Match and both reset for a fresh round 1.
- [ ] Disconnect a Client and rejoin; check fresh session state. Disconnect Host; both return to menu and Client sees a shutdown message.
- [ ] Click Exit Game in both windows. Neither process remains running.

## Troubleshooting

- **Port in use / Host fails:** close old CatFishSlap windows; only one Host can bind UDP 7777. Reopen both windows.
- **Client cannot connect:** leave the IP as `127.0.0.1` on this PC; Host first, then Join. Avoid connecting to a Probe build or an older regular build.
- **Black or blank window:** wait for Unity startup, then resize or move the window; update the graphics driver if it persists. Check the per-instance log for exceptions.
- **Buttons do not respond:** click the target window once to focus it, then click the button. Check that no Slap result overlay is awaiting Continue.
- **Layout too small:** maximize one window and use Alt+Tab, or use a larger display; the launcher arranges side-by-side only when each window can be at least 760px wide.
- **Firewall prompt:** localhost can be tested after declining the prompt. For two-PC LAN testing, review the Windows firewall request and permit only the network scope you intend; public-network access is not needed for a private LAN.
- **PowerShell blocked:** run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\launch-local-playtest.ps1` in the project root. The batch file already uses this per-process policy.

## Future two-PC check

On another Windows PC on the same LAN, run the *same* normal build and enter the Host PC's IPv4 address in Server IP. Permit inbound UDP 7777 on the Host's private-network firewall. Recheck connection, gameplay, and disconnects. Same-PC localhost and same-PC LAN-IP tests do **not** establish two-PC connectivity; that remains untested here.
