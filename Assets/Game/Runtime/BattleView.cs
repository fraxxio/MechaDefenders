using System.Collections.Generic;
using RoboDefenders.Core;
using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Shows the enemies of the running level and lets game time pass for them. Holds a Core
    /// <see cref="RoboDefenders.Core.Battle"/> on the level's lane; the rules are there.
    /// Enter (counted by <see cref="GameInput"/>) starts the battle's waves. Specs: Specs/enemy-walk.md, Specs/waves.md.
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

        private readonly Battle battle = new Battle(Level.Main.Lane, new BattleSettings());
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

        // Specs/tower.md. Stubs: not built yet. Each tower is shown as an object named TowerName + " x,y" at the
        // scene's root, on its cell, with a child named TurretName that turns to its target; each shot as an
        // object named ShotName.

        /// <summary>The start of the name of every object that shows a tower: "Tower 4,4".</summary>
        public const string TowerName = "Tower";

        /// <summary>The name of the part of a tower that turns to its target; its forward (+Z) points at it.</summary>
        public const string TurretName = "Turret";

        /// <summary>The name of every object that shows a shot.</summary>
        public const string ShotName = "Shot";

        /// <summary>How many towers stand.</summary>
        public int Towers => 0;

        /// <summary>How many placements were refused since the level started.</summary>
        public int TowersRefused => 0;

        /// <summary>Why the last placement was refused; null before the first refusal.</summary>
        public TowerPlacement? LastRefusal => null;

        /// <summary>How many enemies towers have destroyed since the level started.</summary>
        public int EnemiesDestroyed => 0;

        /// <summary>How many shots all towers together have fired since the level started.</summary>
        public int Shots => 0;

        /// <summary>Asks the battle to put a tower on this cell, and shows it if it stands. Returns what the battle did.</summary>
        public TowerPlacement PlaceTower(Cell cell) => throw new System.NotImplementedException("Specs/tower.md");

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
