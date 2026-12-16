# Hex world test field

- [x] Hex maths, seeded noise, chunk visibility (EditMode tests)
- [x] Streamer: only chunks near the camera are active, tiles pooled
- [x] Isometric camera, test player, stats label
- [x] Placeholder tiles and `Assets/_Project/Scenes/HexTestField.unity`
- [x] ART_GUIDE.md

## Review
- EditMode 13/13, PlayMode 1/1 (walks 1.7 km; inactive tiles stay off).
- Not yet checked: keyboard/scroll input by hand, frame rate in the Profiler, a player build.

## Terrain, swimming, climbing
- [x] Mountains, lakes, rivers, beaches, snow (`HexTerrain`, settings on HexWorldConfig)
- [x] Wading, swimming, climbing (Space), falling
- Review: EditMode 16/16, PlayMode 1/1, checked in screenshots and a top-down map.
- Open: feel of the controls (not tried by hand), player hidden behind tall terrain, frame rate, build.
