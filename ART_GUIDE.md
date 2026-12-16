# Art guide: hex tiles

## Model size
- 1 Blender unit = 1 metre.
- Hexagon: **2 m from point to point**, 1.73 m from flat side to flat side.
- The two points face along Blender's **Y axis** (Unity's Z axis).
- Ground is one hex column. The game stretches it down to the world floor, so keep the
  sides plain (detail on the sides would be stretched). `mediumhex` is used for land and river
  beds, a flattened `smallhex` for the water surface.
- Apply all transforms before exporting (Ctrl+A), export as FBX.
- Share materials between models where you can. Every extra material costs performance.

## Camera
Orthographic, 30 degrees down, rotated 45 degrees (Project Zomboid style).
You never see the underside, and tiles can be turned in steps of 60 degrees.

## Putting a model in the game
**Replace a placeholder:** open a prefab in `Assets/_Project/Prefabs/Tiles`. The hex model sits
under `Body` (this part is stretched); the top of the ground is y = 0. Put props such as trees
directly under the root, not under `Body`, so they are not stretched.

Re-exporting `mediumhex` or `smallhex` over the old file updates the game by itself
(if its height changes, update `Body Height` on the prefab's `HexColumn`).

**Add a variation:** duplicate a tile prefab, change its props, and add it to the `Variants`
list of a tile type in `Assets/_Project/Data`. One variant is picked per hex.
Listing a prefab twice makes it twice as likely.

**Bushes and dead plants:** replace the placeholder in `Tile_Grass_Bush`, `Tile_Forest_Bush`
and `Tile_Dirt_DeadPlant`. Keep your model at the same name (`Bush` or `DeadPlant`), directly
under the root, and keep it within about 0.8 m of the tile's centre.

Then open `Assets/_Project/Scenes/HexTestField` and press Play.

## For the developer
- Tiles are reused. A script on a tile must reset its state in `OnEnable`.
- Tiles outside the view are deactivated, so nothing on them runs or remembers time passing.
- If something taller than about 3 m pops in at the bottom of the screen, raise
  `Load Margin` on the `World` object.
