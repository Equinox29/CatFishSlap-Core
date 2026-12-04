# Task B (Codex): paw illustrations for the new RPS hand cards

Project: `C:\Projects\CatFishSlap\Game`. Claude is the lead and reviews your output. Follows Task A (`Docs/Reference/Redesign-v1/sprites/README.md`). The new empty card face is `sprites/rps_card_face.png` (navy art well, brass rim). We now need the artwork that sits inside its well, so the hand cards can be built from the new face plus live text.

## Hard rules
- Write ONLY inside `Docs/Reference/Redesign-v1/sprites/paws/`. Do not touch `Assets/`, scenes, C#, `.meta`, `Packages/`, `ProjectSettings/`. Never read `Library/`, `Logs/`, `Builds/`, `TestResults/`.
- Use your image generation tool. If you have none, stop and say so; no code-drawn substitutes.
- Report only what you actually generated and checked.

## Style
Same as `match-rps.png` hand cards and Task A: matte hand-painted gouache, one medium dark outline, top-right light, soft bottom-left shadow, cream/ivory paw fur with a pink pad, cute readable shapes, NO text, NO baked card frame, NO background disc. Rock, paper and scissors must be unmistakable at 80 px tall.

## Make (transparent PNG, 512x512, subject centred with ~10% margin; use a flat #FF00FF chroma-key background and convert to real alpha; verify corner alpha 0)
1. `paw_rock.png`: a clenched cat paw/fist raised from the bottom, toes curled, pink pad hint.
2. `paw_paper.png`: an open spread paw, toes splayed, big pink pad facing the viewer.
3. `paw_scissors.png`: a paw with two toes raised in a V (scissors) and the rest curled.
4. `paw_halo.png`: a neutral light-cream soft round glow/disc (about 480 px wide, feathered edge, mid alpha) that Unity will tint per material (Iron, Copper, Gold). No outline, no texture noise.

Keep all three paws the same size, line weight and viewpoint (front view, arm coming up from the bottom edge, cut off cleanly by the bottom canvas edge or with a short sleeve-less forearm fading to the edge).

Write `paws/README.md`: prompts used, sizes, alpha check results, anything that failed.
