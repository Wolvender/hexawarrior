# Decisions

- 3D models with an orthographic 30/45 camera: Zomboid look, artist delivers models.
- Pointy-top hexes, radius 1 m, axial coordinates, 6x6 chunks.
- World is a pure function of seed and coordinate, so nothing needs saving until tiles can change.
- Heights are steps of 0.6 m (-4 to +24). Mountains are rare lone cones (one or two summits) in terraces that need climbing; hills are at most one step per hex and can be walked. No water under a mountain.
- Hidden player shows as a silhouette (HexaWarrior/SeeThrough). PC shadow distance raised to 120 for mountain shadows.
- One column per hex, stretched down to -3 m (HexColumn). Water is a bed column plus a flat surface.
- Movement reads hex heights directly (HexLocomotion); no physics or colliders.
- No floating origin; revisit only if players get tens of km from the start.

## Generation rules (tested in `GenerationRulesHoldNearAndFarFromTheStart`)

- A mountain only grows in forest, with forest all around it.
- Chain: mountain > forest > grass > dirt or beach > water. Forest only touches grass or mountain; only beach touches water.
- A mountain's whole foot is dry land.
- Outside mountains, neighbouring land hexes differ by one level at most.
- The world depends only on seed and hex, not on the order hexes are visited.

A new biome or feature must keep these, and add its own rule to the test.
