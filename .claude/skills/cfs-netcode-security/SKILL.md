---
name: cfs-netcode-security
description: Add or review CatFishSlap networking (Netcode for GameObjects RPCs, NetworkVariables, session/connection policy) for server authority, anti-cheat and hidden-information leaks. Use whenever a client-callable action, RPC or NetworkVariable is added or changed.
---

# CatFishSlap netcode and anti-cheat

Stack: Netcode for GameObjects 2.13.3, Unity Transport 2.7.4, host-authoritative, max 2 players (`ConnectionPolicy.MaxPlayers`), UDP 7777, connection approval in `SessionController.ApproveConnection`.

## Checklist for every client -> server RPC
Model on `MatchFlowController` (`SelectCardRpc` -> `TrySelectCard`):
1. `[Rpc(SendTo.Server)]` with `RpcParams` and read `rpcParams.Receive.SenderClientId`. Never accept a player id from the client.
2. Map the sender with `SenderPlayer()`; reject `0` (unknown) explicitly. Do not rely on a state value being non-zero (watch comparisons with `pondPicker`, `Winner`, `pendingPufferOwner`, which are 0 when idle).
3. Check the match is active and `PlayersAvailable()`.
4. Check the exact phase.
5. Check a stale-guard id (turn id, slap id or round) so replayed or late messages fail.
6. Validate every argument range/enum (`Enum` values, slot 0..7 and available mask, directions 0/1, card id exists in the sender's server-held hand).
7. Make it idempotent (second call does nothing or is rejected).
8. On failure call `Reject(sender, reason)`; never throw on bad client input.
9. Put logic in a `TryX(player, ...)` method so bots and tests share the exact path.

## Checklist for every server -> client RPC
- Default `InvokePermission` is `Everyone`, so a client could call it. Set `InvokePermission = RpcInvokePermission.Server` on server-to-client RPCs (`HandRpc`, `FishPrivateRpc`, `RejectionRpc`, `FishEventRpc` should have it; verify against NGO 2.13.3 behaviour).
- Targeted private data uses `RpcTarget.Single(clientId, RpcTargetUse.Temp)`; never broadcast hands, fish identities or Slap patterns.

## NetworkVariable rules
- `NetworkVariableWritePermission.Server` only.
- Read permission `Everyone` means everyone: put only public state there (`FishPublicState`, `MatchPublicState`). Private state stays in server memory and goes by targeted RPC.
- Slap patterns must not appear before both players lock.

## Things to test after changes
Wrong phase, stale ids, spoofed ids, invalid numbers, duplicate calls, third client, disconnect mid-phase, reconnect. Use `Tools\test-networking.ps1` and the game-tester skill (`cfs-game-tester`).

## Status of the MatchFlowController review items
- Done (not yet compiled or tested): `InvokePermission = RpcInvokePermission.Server` on `HandRpc`, `FishPrivateRpc`, `RejectionRpc`, `FishEventRpc`; `player` 1/2 guards in `TryPickFish` and `TryChooseBuff`; `pendingPufferOwner == 0` guard in `FishMatch.ChoosePufferRecipient`.
- Open: `Reject` has no rate limit (log and RPC spam from a hostile client).

Escalate to the lead rather than guessing if a change touches authentication, payments or data persistence.
