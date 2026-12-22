# Distance between cells

## What the player gets

Nothing to see yet. The game learns to count how many steps apart two cells of the grid are, moving only left, right, up or down. Towers will use this count later to tell what is in their range.

## Rules

- `Cell.DistanceTo(Cell other)` gives the number of steps from one cell to another, as a whole number.
- One step moves one cell left, right, up or down. Diagonal steps are not allowed, so a cell touching another only at a corner is 2 steps away.
- The count is the number of columns crossed plus the number of rows crossed. From 1,2 to 4,6 is 3 + 4 = 7 steps.
- A cell is 0 steps from itself.
- The distance is the same in both directions: from A to B equals from B to A.
- Nothing on the grid changes the count: not the lane, not towers, not the player, not the edge of the level. Two cells at the ends of a winding lane can be few steps apart even though the lane between them is long.
- Any two cells can be measured, also cells outside the level and cells with negative coordinates.
- Measuring changes neither cell and never fails.
- Limit: coordinates far beyond any level (distances above about 2 billion) are not supported.

## Out of scope

- Anything visible: no range ring, highlight or number on screen.
- Towers, and what is in range of a tower. They come in a later feature.
- The length of a path around obstacles, such as along the lane.
- Straight-line ("as the crow flies") or diagonal-step distance.
- Any change to the level, the lane, the scene or the game state keys.

## Done when

- The tests in `Core/Tests/CellDistanceTests.cs` pass.
- All earlier tests still pass: `Core/Tests/LaneTests.cs`, `Assets/Game/Tests/EditMode/MainLevelSceneTests.cs` and `Assets/Game/Tests/PlayMode/MainLevelPlayTests.cs`.
- The Unity Console shows no errors.

## Only the owner can judge

Nothing.

## Open questions

None.
