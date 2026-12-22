# Steps to the goal

## What the player gets

Nothing visible yet. The game learns how far each cell of the lane is from the goal, counted in steps along the lane. Later, towers that aim at the enemy closest to the goal will use this number.

## Rules

- `Lane.StepsToGoal(cell)` gives the number of steps an enemy on that lane cell still has to walk to reach the goal.
- The goal is 0 steps away.
- Every cell before it adds one step: the cell just before the goal is 1, the one before that is 2, and so on back to the spawn.
- The spawn is therefore (number of lane cells − 1) steps away. On the shortest possible lane (two cells) the spawn is 1.
- Steps are counted along the lane, not in a straight line. A cell that touches the goal sideways, where the lane bends back on itself, still counts every step of the way round. Example: on a U-shaped lane of 6 cells, the spawn sits next to the goal but is 5 steps away.
- Corners count as ordinary cells: turning costs no extra step.
- A cell that is not on the lane has no distance. Asking for one is refused with an `ArgumentException`, also for a cell right next to the lane or just past the goal.
- On the main level the spawn (3,2) is 33 steps from the goal (2,10); the corner (9,5) is 24 and the last corner (5,10) is 3.
- The rule is in Core (`Core/Runtime/Lane.cs`). Nothing in the scene, the views or `GameState` changes.

## Out of scope

- Anything on screen: no numbers on tiles, no colours, no debug overlay.
- Towers, targeting and enemies: this only gives them the number they will need.
- Distances for cells off the lane (for example how far a tower spot is from the goal), and straight-line or world-space distances.
- Positions between two cells: an enemy halfway between cells is the next feature's business.
- New `GameState` keys.

## Done when

- All tests in `Core/Tests/LaneDistanceTests.cs` pass, in `dotnet test` and in Unity's Edit mode.
- All earlier tests still pass (`Core/Tests/LaneTests.cs`, `Assets/Game/Tests/EditMode/MainLevelSceneTests.cs`, `Assets/Game/Tests/PlayMode/MainLevelPlayTests.cs`), and the Console shows no errors.

## Only the owner can judge

Nothing.

## Open questions

- **What should happen when a tower asks about a cell that is not on the lane?** The draft refuses it with an error, because only enemies on the lane need a distance and asking about another cell would be a mistake in the calling code. The alternative is to answer "no distance" (for example −1) and let the caller check. The tests lock in the error, so please confirm.
