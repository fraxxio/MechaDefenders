using System.Collections.Generic;
using RoboDefenders.Core;
using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>
    /// Shows the enemies of the running level and lets game time pass for them. Holds a Core
    /// <see cref="RoboDefenders.Core.Battle"/> on the level's lane; the rules are there.
    /// Spec: Specs/enemy-walk.md.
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

        // Specs/waves.md. Stubs: the builder makes them report the battle, and starts the waves on Enter.

        /// <summary>Waiting for Enter, running, won or lost.</summary>
        public BattlePhase Phase => BattlePhase.Waiting;

        /// <summary>The number of the wave that started last, from 1; 0 before Enter.</summary>
        public int Wave => 0;

        /// <summary>How many waves the level has.</summary>
        public int WaveCount => 0;

        /// <summary>Sends one enemy from the spawn.</summary>
        public void SendEnemy()
        {
            var enemy = battle.SendEnemy();
            var view = CreateEnemy();
            shown.Add(enemy, view);
            Place(enemy, view);
        }

        private void Update()
        {
            battle.Advance(Time.deltaTime);
            gone.Clear();
            foreach (var pair in shown)
            {
                if (pair.Key.ReachedGoal) gone.Add(pair.Key);
                else Place(pair.Key, pair.Value);
            }
            foreach (var enemy in gone)
            {
                var view = shown[enemy];
                shown.Remove(enemy);
                view.gameObject.SetActive(false);
                Destroy(view.gameObject);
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
