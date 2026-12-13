# Art style: low poly

Everything in Hollowfall that is not a voxel is a **low-poly model**: flat-shaded, chunky, readable at a distance. Each model's shapes are authored in Sculta as a script in `tools/models/*.sculta`; `tools/models/build-meshes.sh` exports them to committed OBJ files in `src/Hollowfall.Core/Models/Meshes`, which Core embeds. `src/Hollowfall.Core/Models` reads those meshes and builds each model's rig (named parts with pivots, parents and anchors), and `game/scripts/ModelFactory.cs` turns the result into Godot meshes. Core is the only place that builds geometry, and the committed GLBs are generated from it.

## Rules

- **Flat shading only.** Every face of a model has one normal and one colour; no smoothing, no textures on models (blocks do wear textures, see below).
- **Sculta authoring.** Each Sculta object is one palette colour on one rig part, named `part__palette` (for example `head__eye_amber`); a glow colour sends its geometry to the glow buffer. Scripts use the game's axes (y up, feet on y = 0, facing -Z) and write every offset in model coordinates. Join solids with `| add(...)`, and keep `revolve` at `segs=6` or more, since Sculta clamps lower values. Shared pieces are not repeated across objects: a face that two objects both contain makes the mesh open, and the tests reject that.
- **Triangle budgets** (tested): Warden 520, Wulver 450, Husk and Spitter 460, the cat 420, the fire pit 320, any other model 260, the whole catalogue under 7000 (it is 6152 now).
- **One shared palette** (`Palette`, in `Hollowfall.Core.Models`). Enemies are told apart by silhouette and hue: rust Husk, violet Spitter, steel and crimson Warden, grey Cù-sìth with red eyes.
- **Glow is for meaning.** Eyes, cores, gems and flames are in the glow buffer, drawn unlit. While an enemy winds up an attack its glow flashes bright yellow, the cue to parry.
- **Hit boxes match the art.** An enemy's model is as tall and wide as its `EnemySpec`, and a head shot lands on the head.

## Rigging

A model is a set of named parts, each with a pivot at its joint. Geometry is positioned relative to the pivot, so rotating a part swings it about its joint.

| Model | Parts | Parent links |
| --- | --- | --- |
| Husk, Warden | `torso`, `head`, `arm_l`, `arm_r`, `leg_l`, `leg_r` | head and arms hang from the torso; legs from the model |
| Spitter | `body`, `mouth`, `tent_0` to `tent_3` | none |
| Cù-sìth | `body`, `head`, `tail`, `leg_fl`, `leg_fr`, `leg_bl`, `leg_br` | head and tail from the body; legs from the body |
| Villager | `torso`, `head`, `arm_l`, `arm_r`, `leg_l`, `leg_r` | head and arms from the torso; legs from the model; a glowing lantern on `arm_r` |
| Pedlar | `torso`, `head`, `arm_l`, `arm_r`, `leg_l`, `leg_r`, `staff` | head and arms from the torso; legs from the model; a glowing lantern on `arm_r`; `staff` pivots at the left hand |
| Revolver | `body`, `cylinder`, `hammer`, `gem` | none |
| Shotgun | `body`, `gem` | none |
| Spike trap | `plate`, `spikes` | none |
| Torch | `bracket`, `flame` | none |
| Key, enemy orb | `key`, `orb` | none |
| Chest | `base`, `lid` (hinged at the back edge) | none |
| Wulver | `rock`, `fish`, `body`, `head`, `arm_l`, `arm_r`, `branch` | head and arms hang from `body`; `branch` (the yew, pivoting at the hand) from `arm_r` |
| Fire pit | `stones`, `logs`, `embers`, `flame`, `tongue_a`, `tongue_b` | none; the flame and tongues are all emissive gems that scale and sway apart from each other |
| Cat | `hearth`, `body`, `head`, `eyes`, `ear_l`, `ear_r`, `tail_1`, `tail_2`, `leg_fl`, `leg_fr`, `leg_bl`, `leg_br` | head, legs and `tail_1` hang from `body`; ears and `eyes` from `head`; `tail_2` from `tail_1`; `hearth` (stone seat and rug) stays still |

Arms and legs have their pivot at the top and hang below it; feet touch y=0 at rest. A child follows its parent, so a leaning torso carries the head and arms. Poses are procedural (`EnemyView`): they move parts from the rest position the model defines, so there are no animation files and nothing to fall out of date. `ModelRigTests` checks the rules above, and the smoke test poses every enemy in the engine and checks the joints move and children follow.

## Environment textures

Blocks wear 16 by 16 pixel tiles drawn by `BlockTextures` (no image files), packed into one atlas (`docs/texture-atlas.png` is an enlarged preview; regenerate it with `dotnet run --project tools/Hollowfall.AssetGen`).

- **Patterns, not colours.** A tile is light and shade around 0.85 white. The block's palette colour and ambient occlusion tint it, so grass can change colour by biome without new art, and `Gain` brings the average back to the palette colour.
- **Chunky and low contrast.** Two scales of noise, a few specks and one clear idea per surface (mortar, strata, bark furrows, pebbles). They are meant to sit with the flat-shaded models.
- **Seamless.** Natural tiles use noise that wraps, so neighbours join; a test compares the step across the tile edge with the steps inside it.
- **Variation.** The mesher flips tiles by block position so repeats are harder to spot, and half-pixel insets stop filtering from reading a neighbouring tile.
- **Readability.** The dungeon's brick, flagstone, pillar, steps, gate and door are tested to look different from one another. A secret door shares the wall's tile exactly, so only a shot or a parry finds it.
- **Cutouts.** Only grass blades and flowers have see-through pixels, and they use an alpha-tested material.

To add a surface: add a `Tile`, paint it in `Paint`, map blocks to it in `TileFor`, give the block a palette colour, and the tests cover the rest.

## Water

Water uses the water tile of the shared atlas, but not the shared material. Scrolling a tile's UVs would drag its neighbours (snow, gravel) across the surface, so `EffectsWater` is a code-built spatial shader: it turns the mesh's atlas coordinates back into a pixel position inside the tile, drifts it and ripples it by whole pixels (so the motion stays chunky), wraps it with `fract` over the tile, and only then reads the atlas, with the nearest filter. The tile and its half-pixel inset come from `BlockTextures` as uniforms, so redrawing the tile needs no shader change. Alpha and roughness match the old material.

## Effects

- **Shards, not blood.** A killed enemy bursts into 6 to 22 chunky prisms in its own palette (`Gibs.Palette`: rust and bone for the Husk, violet for the Spitter, steel and crimson for the Warden, pale steel and red for the Cù-sìth). They tumble, bounce on the floor and walls, lie for a couple of seconds and shrink away. Hits throw bright flecks from the impact point: orange for a body hit, gold for a head shot, hot white for the killing blow.
- **Pooled.** `ShardField` is a fixed array (192 gibs, 96 sparks) that recycles its oldest slot, and `EffectsView` draws it as two MultiMeshes, so a fight allocates nothing per frame. What flies, and where, is decided in Core from a seed and is unit tested.
- **Dust motes.** `EffectsDust` is a small CPU particle box (70 tiny warm specks) that follows the viewer while the motes stay put in the world. Underground only. It should be noticed only when missing.
- **Footsteps.** `Footsteps` maps the block underfoot to one of nine synthesised sounds (stone, brick, dirt, grass, sand, gravel, snow, wood, splash) and `Stride` times them by distance walked, with a heavier landing sound and a little pitch and volume variation from a hash, never a random generator.
### Depth themes and decals

Deeper dungeon floors look different, chosen by height alone (`DungeonThemes.ForY`; floors sit `DungeonSite.FloorSpacing` blocks apart from `FirstFloorY`), so the mesher needs no site and terrain is never themed.

| Floor | Theme | Look |
| --- | --- | --- |
| 0 | Plain | Grey brick with the odd crack, cobwebs in the corner under the ceiling, a few bones. Cold, dim fog. |
| 1 | Mossy | Green-tinted brick with moss patches, hanging vines near the ceiling, pools on the flagstones. Green fog. |
| 2+ | Ashen | Warm, darker brick with soot scorch marks, glowing ember cracks and coals. Dull ember fog. |

- `TileSelector.Pick` chooses the tile for a block face from its position and neighbours with a hash, so the same place always gets the same picture. Decals are sparse (about 9 to 40 percent of wall faces, 6 to 20 percent of floor tops depending on the theme) so rooms look lived in rather than noisy.
- Cobwebs only appear on the wall layer just under the ceiling; floor decals only on the tops of flagstones.
- Palette tints (`BlockPalette.Color(block, face, theme)`) darken and shift the dungeon blocks per theme; the tiles carry the detail.
- A secret door is picked as if it were the wall block in the same place, so it matches its wall tile and tint in every theme (a test checks this).
- Surface variants need no new blocks: stone touching grass, leaves, logs or water is sometimes mossy, the sides of deep snow are packed, and dirt open to the air is sometimes dry and cracked.
- New tiles are added only at the end of `Tile`, so existing tiles keep their places on the atlas; it is 8 tiles wide and its height stays a power of two.

## Sky and fog

`SkyBuilder` paints the sky with a sky shader held as a code string: gradient, sun disc and glow (at the angle of the directional light), and two drifting cloud layers. The fog and ambient light ease toward the atmosphere of the current floor (`DungeonThemes.ForAtmosphere`), and back to the open-air values on the surface. Fog does not tint the sky itself (`FogSkyAffect` is 0); the shader paints its own horizon haze.

## Props

Chests stand where loot spawns, keys turn in the air, spike traps fill trap rooms, and wall torches (`PropPlacer`, a pure function of the seed) light every room. Only the six torches nearest the player cast light. Lore notes are low-poly scrolls (`ModelCatalog.Scroll`, about a hundred triangles) lying against room walls; an unread one has a glowing amber seal (in the glow buffer) that darkens once the note is read.

Opening a chest releases a **loot pickup** that floats out of the lid, turns and shrinks away. Each kind has its own silhouette and glow so it reads before you read the banner: a red **vial** (health), a teal **drop** (cleanse), a four-pointed amber **star** (style), a red-orange **fang** (Bloodlust) and a violet **shield disc** (Open guard); a spare key is the key model. They are single-part models of at most 120 triangles (tested), well inside the 260 budget.

### Fire pits and the cat

A **fire pit** is a ring of five rough stones, three crossed logs, a bed of ash and a flame of emissive gems (a tall ember gem, an amber heart and a pale core, with two smaller tongues): the flame, embers and glow are in the glow buffer and unlit, as flames are. `PropsView` flickers them (the flame scales and sways; the tongues move out of step) and gives the nearest pits a real, warmer and wider light from the same pool of six that the wall torches use, so only the nearest few cast light. A soft crackle loop fades in with the distance to the nearest pit. A pit is decoration: no flame harms anyone.

The **cat** is a Russian Blue: a short, dense, silvery blue-grey coat with a lighter back for a faint sheen, vivid green eyes in the glow buffer (their own part, so a slow blink can shut them), a slender body, a wedge-shaped head with wide-set ears and a small smile, long fine legs and a long tapering tail in two segments. He rests on a `hearth`: a low stone seat and a dark cloth rug with a red hem, beside a pit, never in it. The model is built as a loaf lying down; `CatView` poses it from state with no animation files: asleep (curled, head low and to the side, ears back, eyes shut, slow breathing), and awake (tipped up on his haunches, head following the player, ears up, tail swaying, eyes open, a slow blink now and then and whenever you look at him).

## Checking the art

```bash
HOLLOWFALL_SHOWCASE=enemies godot --path game res://scenes/Showcase.tscn
```

Pages: `enemies`, `poses`, `weapons`, `props`, `cat` (a fire pit with the cat awake beside it), `catsleep`, `effects`. The effects page shows the lake beside snow and gravel, three enemies being hit and burst on a loop, and dust; `HOLLOWFALL_SHOT=water` looks closely at the water's edge, and a walker crossing every surface prints the footstep sound it chose. Record frames with the movie writer, e.g. `godot --path game res://scenes/Showcase.tscn --write-movie out/f.png --fixed-fps 30 --quit-after 150`.
