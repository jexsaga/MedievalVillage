
# Village Evolution
## Folder layout

| Folder | Contents |
|---|---|
| `Scenes/` | `Joshua_VillageEvolution.unity`, the standalone sandbox scene |
| `Scripts/` | Runtime scripts: evolution manager, genome, dragon and villager agents, free camera, post effect, bush sway, flicker |
| `Scripts/Editor/` | Builders and tools behind the `Joshua` menu |
| `Shaders/` | `JoshuaPostFX` (bloom, tone map, vignette), `JoshuaSunsetSky` (gradient sky) |
| `Materials/`, `Models/`, `Textures/` | Generated materials, procedural meshes, procedural terrain and particle textures |
| `Prefabs/` | `DragonNest`, `Joshua_Dragon`, `Joshua_Villager`, `Joshua_House`, `Joshua_IronMine`, `Joshua_FoodNode`, props, bushes |
| `Terrain/` | `VillageTerrainData.asset` and the 7 terrain layers (Meadow, Dirt, SandRock, Scorched, Basalt, Alpine, Fissure) |
| `Data/` | `evolution_metrics.csv` telemetry, CSV backups, `experiment_summary.md` |
| `Screenshots/` | `showcase_*.png` and `terrain_*.png` captures |

## Editor menu (`Joshua > ...`)

| Item | Effect |
|---|---|
| Build Dragon Nest | Regenerates the `DragonNest` prefab |
| Build Village Scene | Rebuilds `Scenes/Joshua_VillageEvolution.unity` (houses, mines, nest, dragon, camera, manager) |
| Build Final Terrain & Foliage | Rebuilds the terrain, painted layers, trees and bushes in the sandbox scene |
| Polish Environment Atmosphere | Lighting, sky, fog, props, post effect, nest fire and particles |
| Integrate Into Current Scene | Adds the nest, dragon and simulation to the currently open scene |
| Run Quick Ablation Study | Runs the ablation study, appends to `Data/evolution_metrics.csv`, writes `Data/experiment_summary.md` |

To rebuild the sandbox from scratch, run in this order: Build Village Scene, Build Final Terrain & Foliage, Polish Environment Atmosphere. The builders refuse to run during Play mode or if another scene has unsaved changes.

## Runtime controls (Play mode)

| Input | Action |
|---|---|
| Right mouse + drag | Look around |
| W A S D / arrows | Move; Shift is fast |
| Q / E | Down / up |
| Mouse wheel | Zoom |
| F | Follow the nearest dragon |
| T | Follow the top villager |
| H | Return to the home camera |
| 1 / 2 / 3 | Select a mesh deformer (when `JoshuaMeshDeformerInput` is in the scene) |
| Left mouse | Deform the mesh under the cursor (same condition) |

The on-screen HUD has the time scale slider, Reset Generation and a collapsible metrics graph. While Play runs in the Editor, each generation appends a row to `Data/evolution_metrics.csv`.

## Try it without touching SampleScene

1. Open `Assets/Joshua/Scenes/Joshua_VillageEvolution.unity` (double-click it).
2. Press Play. Do not save over `SampleScene`.
3. Optionally run a Joshua menu item; each one only writes inside `Assets/Joshua/`.

## Integrating into the team scene

1. Open the team scene and commit or back it up first.
2. Run `Joshua > Integrate Into Current Scene`.
3. Review the diff, then save the scene yourself. The tool only marks it dirty.

Or drag `Prefabs/DragonNest.prefab` and `Prefabs/Joshua_Dragon.prefab` into the scene by hand.


