# Pyrereach — free demo (88 pixel-art tiles and pieces, side-scroller underworld)

A free sample of Pyrereach: the basalt-crust ground with its terrain brush, the whole animated lava piece and the lava fall, the sky and far-peaks parallax layers, and pieces from every category: platforms, bridges, stairs and stepping stones, fortress gate and forge props, bones and a rune stone, plants, pickups, a charred tree, a rock spire and a forge landmark, with 16 animations (lava, lava fall, a brazier, a torch, a chest opening, and the motion of the demo plants and pickups). The full pack has 757 tiles and pieces (five ground materials with brush and block tiles, three back walls, all 16 landmarks, 4 to 85 pieces in every category), 117 animations plus the animated lava, and three parallax layers.

## Sizes

**Every cell is 32×32 pixels.** Every tile and piece is a whole number of cells; the `64px` and `96px` folders are exact 2× and 3× copies. `sheets/`: one sheet per piece size, slice at the size in its name, 0 margin, 0 spacing. `atlas.json` lists every asset's `x, y, w, h` (32-px sheets). Pieces stand on the bottom of their box: put that edge on the ground line.

| folder | files | sizes (32-px version) |
|---|---|---|
| `ground/basalt/` | 16 | 32×32 (16) |
| `ground/lava/` | 27 | 32×32 (27) |
| `props/landmarks/` | 1 | 64×96 (1) |
| `props/pickups/` | 8 | 32×32 (8) |
| `props/plants/` | 8 | 32×32 (8) |
| `props/platforms/` | 8 | 32×32 (7) · 64×64 (1) |
| `props/platforms-large/` | 2 | 64×64 (2) |
| `props/props-bones-shore-shrine/` | 7 | 32×32 (7) |
| `props/props-gate-forge/` | 7 | 32×32 (7) |
| `props/spires-large/` | 1 | 64×96 (1) |
| `props/trees-large/` | 1 | 96×96 (1) |
| `props/trees-small/` | 2 | 64×64 (2) |

## The ground, lava, parallax and animations

`ground/basalt/` files are named `NN_CODE`: CODE is the terrain at the top-left, top-right, bottom-left and bottom-right corners (`a` air, `b` basalt crust; `aaaa` is empty on purpose). Paint with the terrain brush: Godot `godot/infernal-depths.tres` terrain set 0, Tiled `tiled/ground.tsx` Wang set "Ground". Tested in Godot 4.4 and Tiled 1.11. In Godot set Default Texture Filter to **Nearest**.

`ground/lava/` is one seamless piece 9 cells wide: lay `surface-top` and `surface-low` once, repeat `body` downwards, repeat the 9 cells sideways; its 8-frame animation is in `animations/<size>/lava/`. The lava fall (`animations/<size>/lavafall/`, 2×2 cells) stacks down a cliff face; start it just under the cliff's top edge. `parallax/<size>/` holds `sky.png` (a still backdrop, it does not repeat) and `far.png` (seamless sideways). `animations/<size>/<name>/` holds the frames, and `<name>-strip.png` the same frames side by side.

## Licence

Free to use in your own games and apps, free or commercial. Don't resell or share the assets themselves, and don't use them to train AI. Full terms in `LICENSE.txt`.

## Made with AI assistance

The art was generated with the help of AI tools. Every asset was hand-picked and prepared for this pack.
