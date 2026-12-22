using System.Collections.Generic;
using RoboDefenders.Core;
using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Shows the enemies and towers of the running level and lets game time pass for them. Holds a Core
    /// <see cref="RoboDefenders.Core.Battle"/> made from the level; the rules are there.
    /// Enter (counted by <see cref="GameInput"/>) or the Start button starts the battle's waves; Play again brings
    /// back a fresh level. Specs: Specs/enemy-walk.md, Specs/waves.md, Specs/tower.md, Specs/money.md, Specs/hud.md.
    /// </summary>
    public sealed class BattleView : MonoBehaviour
    {
        /// <summary>The name of every object that shows an enemy.</summary>
        public const string EnemyName = "Enemy";

        /// <summary>The model of an enemy: the Kenney UFO, Assets/Prefabs/enemy-ufo-a.prefab.</summary>
        [SerializeField] private GameObject enemyModel;
        /// <summary>How wide the UFO is drawn, in cells.</summary>
        [SerializeField, Range(0.3f, 1f)] private float enemyWidth = 0.6f;
        /// <summary>How far the bottom of the UFO floats above the ground tiles.</summary>
        [SerializeField, Range(0f, 1f)] private float hoverHeight = 0.2f;

        /// <summary>The tower's body: the Kenney tower-round-bottom-a model.</summary>
        [SerializeField] private GameObject towerModel;
        /// <summary>The part on top that turns to the target: the Kenney weapon-turret model.</summary>
        [SerializeField] private GameObject turretModel;
        /// <summary>How wide the tower's body is drawn, in cells; the turret keeps its size in the kit relative to it.</summary>
        [SerializeField, Range(0.3f, 1f)] private float towerWidth = 0.7f;
        /// <summary>Degrees the turret model is turned so that its barrel points along the Turret's forward (+Z).</summary>
        [SerializeField] private float turretModelYaw;
        /// <summary>How fast a turret turns to its target, in degrees per second of game time.</summary>
        [SerializeField, Range(90f, 3600f)] private float turretTurnSpeed = 900f;
        /// <summary>How long a shot shows, in seconds of game time.</summary>
        [SerializeField, Range(0.02f, 0.4f)] private float shotDuration = 0.12f;
        [SerializeField] private Color shotColor = new Color(1f, 0.9f, 0.3f, 1f);
        [SerializeField, Range(0.01f, 0.2f)] private float shotWidth = 0.06f;

        private Battle made;

        /// <summary>
        /// The battle, made on first use from Level.Main, with the character's numbers from the PlayerView's
        /// MoveSettings asset (Specs/move.md), or Core's defaults if the scene has none.
        /// </summary>
        private Battle battle
        {
            get
            {
                if (made != null) return made;
                var playerView = FindAnyObjectByType<PlayerView>(FindObjectsInactive.Include);
                var moves = playerView != null && playerView.Settings != null ? playerView.Settings.ToPlayerSettings() : new PlayerSettings();
                made = Battle.ForLevel(Level.Main, new BattleSettings(), moves);
                return made;
            }
        }

        /// <summary>The character of this battle. Spec: Specs/move.md.</summary>
        public Player Player => battle.Player;
        private readonly List<TowerView> towerViews = new List<TowerView>();
        private readonly List<Shot> shots = new List<Shot>();
        private Material shotMaterial;
        private readonly Dictionary<Enemy, Transform> shown = new Dictionary<Enemy, Transform>();
        private readonly List<Enemy> gone = new List<Enemy>();
        private readonly HashSet<Enemy> onLane = new HashSet<Enemy>();
        private GameInput input;
        /// <summary>How many Enter presses this view has passed on to the battle.</summary>
        private int startsSeen;

        /// <summary>The goal's health.</summary>
        public int GoalHealth => battle.GoalHealth;

        /// <summary>How many enemies are on the lane now.</summary>
        public int EnemiesOnLane => battle.Enemies.Count;

        /// <summary>How many enemies have reached the goal since the level started.</summary>
        public int EnemiesArrived => battle.EnemiesArrived;

        /// <summary>How far, in cells along its path, the enemy nearest the goal has walked. 0 with no enemy on the lane.</summary>
        public float LeadWalked
        {
            get
            {
                var lead = 0f;
                foreach (var e in battle.Enemies) lead = Mathf.Max(lead, e.Walked);
                return lead;
            }
        }

        // Specs/waves.md.

        /// <summary>Waiting for Enter, running, won or lost.</summary>
        public BattlePhase Phase => battle.Phase;

        /// <summary>The number of the wave that started last, from 1; 0 before Enter.</summary>
        public int Wave => battle.Wave;

        /// <summary>How many waves the level has.</summary>
        public int WaveCount => battle.WaveCount;

        // Specs/tower.md. Each tower is shown as an object named TowerName + " x,y" at the scene's root, on its cell,
        // with a child named TurretName that turns to its target; each shot as an object named ShotName.

        /// <summary>The start of the name of every object that shows a tower: "Tower 4,4".</summary>
        public const string TowerName = "Tower";

        /// <summary>The name of the part of a tower that turns to its target; its forward (+Z) points at it.</summary>
        public const string TurretName = "Turret";

        /// <summary>The name of every object that shows a shot.</summary>
        public const string ShotName = "Shot";

        /// <summary>How many towers stand.</summary>
        public int Towers => battle.Towers.Count;

        /// <summary>How many placements were refused since the level started.</summary>
        public int TowersRefused => battle.TowersRefused;

        /// <summary>Why the last placement was refused; null before the first refusal.</summary>
        public TowerPlacement? LastRefusal { get; private set; }

        /// <summary>How many enemies towers have destroyed since the level started.</summary>
        public int EnemiesDestroyed => battle.EnemiesDestroyed;

        /// <summary>How many shots all towers together have fired since the level started.</summary>
        public int Shots
        {
            get
            {
                var shots = 0;
                foreach (var tower in battle.Towers) shots += tower.Shots;
                return shots;
            }
        }

        /// <summary>The money the player has now. Spec: Specs/money.md.</summary>
        public int Money => battle.Money;

        /// <summary>What one tower costs in this level. Spec: Specs/money.md.</summary>
        public int TowerCost => battle.TowerCost;

        /// <summary>Asks the battle to put a tower on this cell, and shows it if it stands. Returns what the battle did.</summary>
        public TowerPlacement PlaceTower(Cell cell) => ShowPlacement(battle.PlaceTower(cell));

        /// <summary>
        /// Asks the battle to build a tower in front of the character, and shows it if it stands. Returns what the
        /// battle did. Spec: Specs/build-tower.md.
        /// </summary>
        public TowerPlacement BuildTower() => ShowPlacement(battle.BuildTower());

        /// <summary>Shows the tower the battle just placed, or keeps why it refused.</summary>
        private TowerPlacement ShowPlacement(TowerPlacement result)
        {
            if (result != TowerPlacement.Placed)
            {
                LastRefusal = result;
                return result;
            }
            var tower = battle.Towers[battle.Towers.Count - 1];
            towerViews.Add(CreateTower(tower));
            return result;
        }

        // Specs/hud.md.

        /// <summary>How many times Play again has brought back a fresh level since the level was loaded.</summary>
        public int Restarts { get; private set; }

        /// <summary>The battle the HUD reads its words from. Only for showing: change it through this view.</summary>
        public Battle Battle => battle;

        /// <summary>
        /// The Start button: asks the battle to start its waves, as Enter does. Does nothing once they have started
        /// or the battle is over.
        /// </summary>
        public void StartWaves()
        {
            if (battle.StartWaves()) Show();
        }

        /// <summary>
        /// The Play again button: once the battle is won or lost, brings back a fresh level (Battle.Restart) and shows
        /// it: no enemies, towers or shots shown, the character on its start cell, waiting for Start. Does nothing
        /// before the battle is over.
        /// </summary>
        public void PlayAgain()
        {
            if (!battle.Restart()) return;
            Restarts++;
            LastRefusal = null;
            foreach (var view in towerViews)
            {
                view.Root.gameObject.SetActive(false);
                Destroy(view.Root.gameObject);
            }
            towerViews.Clear();
            foreach (var shot in shots)
            {
                shot.View.gameObject.SetActive(false);
                Destroy(shot.View.gameObject);
            }
            shots.Clear();
            // The battle has no enemies now, so this removes every UFO shown.
            Show();
        }

        /// <summary>Sends one enemy from the spawn. Once the battle is won or lost it sends and shows nothing.</summary>
        public void SendEnemy()
        {
            if (battle.SendEnemy() == null) return;
            Show();
        }

        private void Start()
        {
            input = FindAnyObjectByType<GameInput>();
            if (input == null) Debug.LogError("BattleView found no GameInput, so Enter can't start the waves.", this);
            else startsSeen = input.StartPresses;
        }

        private void Update()
        {
            // Each Enter press asks once; the battle ignores it once started or over.
            if (input != null)
            {
                while (startsSeen < input.StartPresses)
                {
                    startsSeen++;
                    battle.StartWaves();
                }
            }
            battle.Advance(Time.deltaTime);
            Show();
            ShowTowers(Time.deltaTime);
        }

        private void OnDestroy()
        {
            if (shotMaterial != null) Destroy(shotMaterial);
        }

        /// <summary>Turns each turret towards its tower's target, shows a shot for each tower that fired, and ends shots that have shown long enough.</summary>
        private void ShowTowers(float seconds)
        {
            for (var i = shots.Count - 1; i >= 0; i--)
            {
                shots[i].Left -= seconds;
                if (shots[i].Left > 0f) continue;
                shots[i].View.gameObject.SetActive(false);
                Destroy(shots[i].View.gameObject);
                shots.RemoveAt(i);
            }
            foreach (var view in towerViews)
            {
                var target = view.Tower.Target;
                if (target != null)
                {
                    var to = EnemyCentre(target) - view.Turret.position;
                    to.y = 0f;
                    if (to.sqrMagnitude > 1e-6f)
                        view.Turret.rotation = Quaternion.RotateTowards(view.Turret.rotation, Quaternion.LookRotation(to, Vector3.up), turretTurnSpeed * seconds);
                }
                if (view.Tower.Shots == view.ShotsShown) continue;
                view.ShotsShown = view.Tower.Shots;
                if (view.Tower.LastHit != null) shots.Add(new Shot { View = CreateShot(view, view.Tower.LastHit), Left = shotDuration });
            }
        }

        /// <summary>Where the middle of an enemy's UFO is drawn.</summary>
        private Vector3 EnemyCentre(Enemy enemy) => new Vector3(enemy.X, LevelView.GroundHeight + hoverHeight + 0.1f, enemy.Y);

        /// <summary>An object named <see cref="ShotName"/> at the scene's root: a bright streak from the turret to the enemy hit.</summary>
        private Transform CreateShot(TowerView from, Enemy hit)
        {
            var shot = new GameObject(ShotName);
            var line = shot.AddComponent<LineRenderer>();
            if (shotMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader != null) shotMaterial = new Material(shader);
            }
            line.sharedMaterial = shotMaterial;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.SetPosition(0, from.Muzzle.position);
            line.SetPosition(1, EnemyCentre(hit));
            line.startWidth = shotWidth;
            line.endWidth = shotWidth * 0.5f;
            line.startColor = shotColor;
            line.endColor = Color.white;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return shot.transform;
        }

        /// <summary>
        /// An object named "<see cref="TowerName"/> x,y" at the scene's root, its pivot on the cell's centre on the
        /// ground. Below it the body, scaled to <see cref="towerWidth"/> and standing on the ground tile, and on top
        /// a <see cref="TurretName"/> pivot that turns about the vertical axis, holding the turret model.
        /// </summary>
        private TowerView CreateTower(Tower tower)
        {
            var root = new GameObject($"{TowerName} {tower.Cell}").transform;
            root.SetPositionAndRotation(LevelView.ToWorld(tower.Cell), Quaternion.identity);
            var scale = 1f;
            var top = LevelView.GroundHeight;
            if (towerModel == null) Debug.LogError("BattleView has no tower model; set it to the Kenney tower-round-bottom-a model.", this);
            else
            {
                var body = Instantiate(towerModel, root, false).transform;
                body.name = "Body";
                body.localPosition = Vector3.zero;
                body.localRotation = Quaternion.identity;
                if (Measure(body, out var bounds))
                {
                    var across = Mathf.Max(bounds.size.x, bounds.size.z);
                    if (across > 0f) scale = towerWidth / across;
                    body.localScale *= scale;
                    body.localPosition = new Vector3(-bounds.center.x * scale, LevelView.GroundHeight - bounds.min.y * scale, -bounds.center.z * scale);
                    top = LevelView.GroundHeight + bounds.size.y * scale;
                }
            }
            var turret = new GameObject(TurretName).transform;
            turret.SetParent(root, false);
            turret.localPosition = new Vector3(0f, top, 0f);
            turret.localRotation = Quaternion.identity;
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(turret, false);
            if (turretModel == null) Debug.LogError("BattleView has no turret model; set it to the Kenney weapon-turret model.", this);
            else
            {
                var model = Instantiate(turretModel, turret, false).transform;
                model.localPosition = Vector3.zero;
                model.localRotation = Quaternion.Euler(0f, turretModelYaw, 0f);
                model.localScale *= scale;
                if (Measure(model, out var bounds))
                    muzzle.localPosition = new Vector3(0f, bounds.center.y + bounds.extents.y * 0.4f, Mathf.Max(bounds.extents.x, bounds.extents.z));
            }
            return new TowerView { Tower = tower, Root = root, Turret = turret, Muzzle = muzzle };
        }

        /// <summary>The world bounds of everything drawn below this object; false if nothing is.</summary>
        private static bool Measure(Transform model, out Bounds bounds)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            bounds = default;
            if (renderers.Length == 0) return false;
            bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            // Relative to the object's own position, so the caller can centre it.
            bounds.center -= model.position;
            return true;
        }

        private sealed class TowerView
        {
            public Tower Tower;
            public Transform Root;
            public Transform Turret;
            /// <summary>Where shots start: the end of the barrel, turning with the turret.</summary>
            public Transform Muzzle;
            public int ShotsShown;
        }

        private sealed class Shot
        {
            public Transform View;
            public float Left;
        }

        /// <summary>
        /// Makes the shown enemies match the battle's: a new one for each enemy that came (by hand or in a wave),
        /// none for those that left the lane, each placed where its enemy is.
        /// </summary>
        private void Show()
        {
            onLane.Clear();
            foreach (var enemy in battle.Enemies) onLane.Add(enemy);
            gone.Clear();
            foreach (var pair in shown)
                if (!onLane.Contains(pair.Key)) gone.Add(pair.Key);
            foreach (var enemy in gone)
            {
                var view = shown[enemy];
                shown.Remove(enemy);
                view.gameObject.SetActive(false);
                Destroy(view.gameObject);
            }
            foreach (var enemy in battle.Enemies)
            {
                if (!shown.TryGetValue(enemy, out var view))
                {
                    view = CreateEnemy();
                    shown.Add(enemy, view);
                }
                Place(enemy, view);
            }
        }

        private static void Place(Enemy enemy, Transform view)
        {
            view.SetPositionAndRotation(new Vector3(enemy.X, 0f, enemy.Y), Quaternion.Euler(0f, enemy.Heading, 0f));
        }

        /// <summary>
        /// An object named <see cref="EnemyName"/> at the scene's root, whose pivot is the enemy's position on
        /// the ground. The model below it is scaled to <see cref="enemyWidth"/> and centred over the pivot,
        /// its bottom <see cref="hoverHeight"/> above the ground tiles.
        /// </summary>
        private Transform CreateEnemy()
        {
            var root = new GameObject(EnemyName).transform;
            if (enemyModel == null)
            {
                Debug.LogError("BattleView has no enemy model; set it to Assets/Prefabs/enemy-ufo-a.prefab.", this);
                return root;
            }
            var model = Instantiate(enemyModel, root, false).transform;
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return root;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            var across = Mathf.Max(bounds.size.x, bounds.size.z);
            if (across > 0f)
            {
                var scale = enemyWidth / across;
                model.localScale *= scale;
                bounds = new Bounds(bounds.center * scale, bounds.size * scale);
            }
            model.localPosition = new Vector3(-bounds.center.x, LevelView.GroundHeight + hoverHeight - bounds.min.y, -bounds.center.z);
            return root;
        }
    }
}
