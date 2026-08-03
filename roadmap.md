# Simple Tower Defense Roadmap

## Phase 1 -- Project Setup

-   Create folders: Scripts, Prefabs, Materials, UI, ScriptableObjects.
-   Configure Layers: Ground, Track, Obstacle, Turret, Enemy,
    Projectile, UI.
-   Configure Tags: Enemy, Tower, Spawn, Goal.

## Phase 2 -- Core Scene

-   GameManager
-   MainTower
-   SpawnPoint
-   GoalPoint
-   EnemySpawner
-   TowerPlacementManager
-   InputManager

## Phase 3 -- Tower Placement

-   Drag tower from UI.
-   Spawn ghost preview.
-   Raycast to Ground.
-   Validate placement (not Track/Obstacle/Tower).
-   Green/Red preview.
-   Cancel zone while dragging.
-   Release to place or cancel.

## Phase 4 -- Enemy System

-   Enemy prefab.
-   EnemyHealth.
-   EnemyMovement using waypoints.
-   EnemySpawner spawns on interval.
-   Goal despawns enemy and damages MainTower.

## Phase 5 -- Turret System

-   TowerData ScriptableObject.
-   TurretTargeting.
-   TurretShooting.
-   FirePoint.

## Phase 6 -- Projectile System

-   Projectile moves.
-   Detect collision.
-   Damage enemy.
-   Destroy projectile.

## Phase 7 -- Health & Game State

-   MainTower HP.
-   Game Over when HP reaches zero.
-   Health UI.

## Development Order

1.  Input raycast.
2.  Drag & preview.
3.  Placement validation.
4.  Cancel zone.
5.  Place tower.
6.  Spawn enemies.
7.  Enemy movement.
8.  Goal damage.
9.  Enemy health.
10. Turret targeting.
11. Projectile shooting.
12. Polish.

## Scene Hierarchy

``` text
Game
├── GameManager
├── InputManager
├── TowerPlacementManager
├── EnemySpawner
├── Environment
├── SpawnPoint
├── GoalPoint
├── MainTower
├── Turrets
├── Enemies
├── UI
└── Main Camera
```
