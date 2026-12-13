# AI: the headless agent and its harness

Status note for the `feat/agent-harness` branch. This covers the research behind the game AI, what is built, what the numbers say, and what is next.

## What is built

The harness lives in `Hollowfall.Core.Agents` (no engine dependency) and runs from the CLI.

| Piece | File | What it does |
|---|---|---|
| Policy | `AgentPolicy.cs` | Utility scores for hold (parry), retreat, descend, chase, seek and explore. The highest score wins. Fire needs a clear line (`RayCast`). |
| Path following | `PathFollower.cs` | A* over voxel cells (`Navigation.FindPath`), repathed every 30 ticks or when the goal moves. Falls back to a straight walk when no path exists. |
| Watchdog | `AgentRunner.cs` (`StuckWatch`) | Frees an agent that stops getting closer to its goal for 60 ticks, so it explores for 90 ticks instead of pressing into a wall. |
| Runner | `AgentRunner.cs` | Plays the first floor through `PlayerBody.Step` and `ReplayRecorder.Capture`, so every tick is quantised before the sim sees it. |
| Invariants | `AgentInvariants.cs` | Each step: finite positions, no fall out of the dungeon, health in range. A break ends the run as `Failed`. |
| Records | `SoakReport.cs` | One compact JSON line per run and a summary. A failed run's frames are saved as a share string. |
| CLI | `src/Hollowfall.Cli/Soak.cs` | `--soak <runs> [--seed-prefix <text>] [--out <dir>] [--ticks <n>]` |

The soak writes `runs.jsonl`, `summary.json` and `failures/<seed>.share`. The output folder `soak-out/` is git-ignored.

```
dotnet run --project src/Hollowfall.Cli -- --soak 200 --seed-prefix nightly --out soak-out
```

### Determinism and reproduction

Every run depends only on its seed, its tick cap and the rules. Nothing reads `System.Random` or the clock. The explore headings come from `SeedHash` keyed by the seed and the beat. Two properties are tested:

- The same seed plays the same run: outcome, ticks, kills, rooms, final hash and every frame match.
- A recorded run replays to its live state. `ReplayRunner.Play` on the saved frames gives the same `FinalHash`.

So a failure reproduces from its seed alone, and its share string replays up to the step it failed on.

### Known limits

- Only the first floor is played. A replay has to start at the run's own start, and descending to later floors is not recorded yet.
- The agent is given the floor's monster rooms (the spawn list), which is map knowledge a player gets by looking around. It does not explore the map to find them.
- The run starts at the same point the game does (`DungeonSite.ArrivalFeet`), which is shared with the Godot shell.

## Research behind the choices

Sources I am confident of. Each is marked as used or not yet used.

- **Utility AI (used).** Dave Mark, *Behavioral Mathematics for Game AI* (2009). Options are scored from the situation and the best one wins. The current scores are fixed linear values, not response curves.
- **A\* (used).** Hart, Nilsson and Raphael, 1968. Used by `Navigation.FindPath` over voxel cells.
- **Steering (partly used).** Craig Reynolds, "Steering Behaviors For Autonomous Characters", GDC 1999. Retreat and the explore walk are direct steering. Chase and seek use A* paths instead. Arrival, avoidance and flocking are not used.
- **Behaviour trees (not used).** Damian Isla, "Handling Complexity in the Halo 2 AI", GDC 2005. A candidate for a richer enemy tree once enemies have multi-step routines.
- **GOAP (not used).** Jeff Orkin, "Three States and a Plan: The A.I. of F.E.A.R.", GDC 2006. A candidate for faction behaviour: agents plan a sequence of actions toward a goal.
- **Director pacing (not used).** Michael Booth, "The AI Systems of Left 4 Dead", AIIDE 2009. A director that changes encounter pressure from the players' state. This is the likely model for pacing the dungeon's events.
- **Dynamic difficulty (not used).** Robin Hunicke, "The Case for Dynamic Difficulty Adjustment in Games", ACE 2005. The soak's balance numbers would be the input to any tuning.
- **Flow fields (not used).** Elijah Emerson, "Crowd Pathfinding and Steering Using Flow Field Tiles", *Game AI Pro 3* (2017). A candidate for crowds: one field per goal instead of one search per agent.
- **Wave Function Collapse (not used).** Maxim Gumin, WFC (2016). A candidate for room layouts. Dungeon generation must stay a pure function of the seed, so any WFC would need a fixed seed per cell.
- **Influence maps, ecosystems and faction simulation (not used).** Planned for the world expansion. No source is cited yet.

## Measured baseline

A 20-seed soak (`--seed-prefix doc`, 180 s of game time per run):

| Outcome | Runs |
|---|---|
| Cleared | 0 |
| Died | 0 |
| Timed out | 20 |
| Failed | 0 |

Mean kills 0.45, mean rooms visited 1.55. No run failed an invariant or threw.

The policy does not clear a floor yet. The blocker is the descent: the agent has to reach the next floor's entrance, and the path search does not always find a route to it. Until that works, the replay-verification path for a cleared floor is only covered by the live-to-replay test, not by a real clear.

## What is next

1. **Descent.** Find out why the route to the next floor's entrance fails, and fix the policy or the path search. This unlocks a cleared run for the replay tests.
2. **Balance telemetry.** Add per-floor kills, damage taken and time to the summary, and a fixed-seed baseline that CI can compare against.
3. **World expansion (not started).** Biomes, factions and ecologies that interact, and events that emerge from systems. This needs the relationship system in `docs/relations.md` to be extended rather than replaced. Any change to `CombatSim` behaviour needs a `SimVersion` bump.
4. **Smoke test.** `./run-smoke-test.sh` has not run. The Godot editor cannot write to `~/Library/Application Support/Godot` from the sandbox, and it needs the user's approval to run outside it.
