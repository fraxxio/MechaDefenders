using System;
using System.Collections.Generic;

namespace RoboDefenders.Core
{
    /// <summary>
    /// The enemies on a lane, the health of its goal, the waves that bring enemies, and whether the battle is won
    /// or lost, and the player's money. Specs: Specs/enemy-walk.md, Specs/waves.md, Specs/tower.md, Specs/money.md,
    /// Specs/build-tower.md.
    /// </summary>
    public sealed class Battle
    {
        /// <summary>A timer this close to 0 has run out: it absorbs the rounding of adding up steps of time.</summary>
        private const double Moment = 1e-9;

        /// <summary>A cell outside every level: where a battle with no character would build.</summary>
        private static readonly Cell NoCell = new Cell(-1, -1);

        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly List<Tower> towers = new List<Tower>();
        private readonly int[] waveSizes;

        /// <summary>True from the start of a wave until all its enemies have come and the lane is empty.</summary>
        private bool inWave;
        /// <summary>How many enemies of the current wave have come.</summary>
        private int spawned;
        /// <summary>Seconds until the next enemy of the current wave comes.</summary>
        private double spawnLeft;
        /// <summary>Seconds of the break left, when not <see cref="inWave"/> and running.</summary>
        private double breakLeft;

        /// <summary>A battle on this lane with the default <see cref="BattleSettings"/>.</summary>
        public Battle(Lane lane) : this(lane, new BattleSettings())
        {
        }

        /// <summary>
        /// A battle on this lane with these numbers: full goal health, no enemies, waiting for
        /// <see cref="StartWaves"/>. It keeps the numbers it is made with.
        /// A null lane, settings or wave sizes throws <see cref="ArgumentNullException"/>; an enemy speed of 0 or
        /// less, a starting health below 1, a cost below 0, a starting money, tower cost or kill reward below 0, no waves, a wave of fewer than 1 enemy, a spawn interval
        /// of 0 or less, a break below 0, or a speed, interval or break that isn't finite throws
        /// <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public Battle(Lane lane, BattleSettings settings)
        {
            Lane = lane ?? throw new ArgumentNullException(nameof(lane));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (!(settings.EnemySpeed > 0f) || float.IsInfinity(settings.EnemySpeed))
                throw new ArgumentOutOfRangeException(nameof(settings), settings.EnemySpeed, "the enemy speed must be above 0");
            if (settings.StartingGoalHealth < 1)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.StartingGoalHealth, "the goal's starting health must be at least 1");
            if (settings.HealthCostPerEnemy < 0)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.HealthCostPerEnemy, "the health cost per enemy can't be below 0");
            if (settings.WaveSizes == null)
                throw new ArgumentNullException(nameof(settings), "the wave sizes are missing");
            if (settings.WaveSizes.Length == 0)
                throw new ArgumentOutOfRangeException(nameof(settings), 0, "a battle needs at least one wave");
            foreach (var size in settings.WaveSizes)
                if (size < 1) throw new ArgumentOutOfRangeException(nameof(settings), size, "a wave needs at least 1 enemy");
            if (!(settings.SpawnInterval > 0f) || float.IsInfinity(settings.SpawnInterval))
                throw new ArgumentOutOfRangeException(nameof(settings), settings.SpawnInterval, "the spawn interval must be above 0");
            if (!(settings.WaveBreak >= 0f) || float.IsInfinity(settings.WaveBreak))
                throw new ArgumentOutOfRangeException(nameof(settings), settings.WaveBreak, "the wave break can't be below 0");
            if (settings.TowerRange < 0)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.TowerRange, "the tower range can't be below 0");
            if (!(settings.TowerFireInterval > 0f) || float.IsInfinity(settings.TowerFireInterval))
                throw new ArgumentOutOfRangeException(nameof(settings), settings.TowerFireInterval, "the tower fire interval must be above 0");
            if (settings.TowerDamage < 1)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.TowerDamage, "a tower's damage must be at least 1");
            if (settings.EnemyHealth < 1)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.EnemyHealth, "an enemy's health must be at least 1");
            if (settings.StartingMoney < 0)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.StartingMoney, "the starting money can't be below 0");
            if (settings.TowerCost < 0)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.TowerCost, "a tower's cost can't be below 0");
            if (settings.KillReward < 0)
                throw new ArgumentOutOfRangeException(nameof(settings), settings.KillReward, "the kill reward can't be below 0");
            StartingMoney = settings.StartingMoney;
            TowerCost = settings.TowerCost;
            KillReward = settings.KillReward;
            Money = StartingMoney;
            TowerRange = settings.TowerRange;
            TowerFireInterval = settings.TowerFireInterval;
            TowerDamage = settings.TowerDamage;
            EnemyHealth = settings.EnemyHealth;
            // Copied, so changing the settings later changes only battles made later.
            EnemySpeed = settings.EnemySpeed;
            StartingGoalHealth = settings.StartingGoalHealth;
            HealthCostPerEnemy = settings.HealthCostPerEnemy;
            waveSizes = (int[])settings.WaveSizes.Clone();
            WaveSizes = Array.AsReadOnly(waveSizes);
            SpawnInterval = settings.SpawnInterval;
            WaveBreak = settings.WaveBreak;
            GoalHealth = StartingGoalHealth;
        }

        public Lane Lane { get; }

        /// <summary>The enemy speed this battle was made with, in cells per second.</summary>
        public float EnemySpeed { get; }

        /// <summary>The goal's health at the start of this battle.</summary>
        public int StartingGoalHealth { get; }

        /// <summary>How much health each enemy that reaches the goal costs in this battle.</summary>
        public int HealthCostPerEnemy { get; }

        /// <summary>The goal's health: starts at <see cref="StartingGoalHealth"/>, <see cref="HealthCostPerEnemy"/> less for each enemy that arrives, never below 0.</summary>
        public int GoalHealth { get; private set; }

        /// <summary>The enemies on the lane, in the order they came. An enemy that reaches the goal is no longer here.</summary>
        public IReadOnlyList<Enemy> Enemies => enemies;

        /// <summary>How many enemies have reached the goal.</summary>
        public int EnemiesArrived { get; private set; }

        /// <summary>How many enemies each wave of this battle has, in order: a copy of <see cref="BattleSettings.WaveSizes"/>.</summary>
        public IReadOnlyList<int> WaveSizes { get; }

        /// <summary>How many waves this battle has.</summary>
        public int WaveCount => waveSizes.Length;

        /// <summary>Seconds between two enemies of the same wave in this battle.</summary>
        public float SpawnInterval { get; }

        /// <summary>Seconds from the moment a wave is gone to the start of the next, in this battle.</summary>
        public float WaveBreak { get; }

        /// <summary>Waiting for the start, running, won or lost.</summary>
        public BattlePhase Phase { get; private set; } = BattlePhase.Waiting;

        /// <summary>The number of the wave that started last, from 1; 0 before the start. It stays during the break after it.</summary>
        public int Wave { get; private set; }

        private bool Over => Phase == BattlePhase.Won || Phase == BattlePhase.Lost;

        // Towers. Spec: Specs/tower.md.

        /// <summary>
        /// A battle on this level's lane, with these numbers, where towers can stand on the level's free cells.
        /// (A factory rather than a constructor, so that <c>new Battle(null, settings)</c> stays unambiguous.)
        /// Refuses what <see cref="Battle(Lane, BattleSettings)"/> refuses, and a null level with
        /// <see cref="ArgumentNullException"/>. Every constructor also refuses a tower range below 0, a fire
        /// interval of 0 or less or not finite, a damage below 1 or an enemy health below 1 with
        /// <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public static Battle ForLevel(Level level, BattleSettings settings) => ForLevel(level, settings, new PlayerSettings());

        // The character. Spec: Specs/move.md.

        /// <summary>
        /// A battle on this level, as <see cref="ForLevel(Level, BattleSettings)"/>, whose character moves with these
        /// numbers (a copy). Also refuses null player settings with <see cref="ArgumentNullException"/>, and a speed
        /// or turn speed of 0 or less, a speed-up or slow-down time below 0, any of them not finite, or a radius of 0
        /// or less or of 0.5 or more with <see cref="ArgumentOutOfRangeException"/>.
        /// </summary>
        public static Battle ForLevel(Level level, BattleSettings settings, PlayerSettings playerSettings)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            RoboDefenders.Core.Player.Check(playerSettings);
            var battle = new Battle(level.Lane, settings) { Level = level };
            battle.Player = new Player(battle, level, playerSettings);
            return battle;
        }

        /// <summary>
        /// The character, standing on <see cref="RoboDefenders.Core.Level.PlayerStart"/> when the battle is made;
        /// null for a battle made with a lane alone. Towers block it, and no tower can be placed on a cell its body
        /// covers (<see cref="TowerPlacement.OnPlayer"/>).
        /// </summary>
        public Player Player { get; private set; }

        /// <summary>The level this battle was made with; null for a battle made with a lane alone.</summary>
        public Level Level { get; private set; }

        /// <summary>How many steps a tower of this battle reaches.</summary>
        public int TowerRange { get; }

        /// <summary>Seconds between two shots of the same tower in this battle.</summary>
        public float TowerFireInterval { get; }

        /// <summary>How much health one shot takes in this battle.</summary>
        public int TowerDamage { get; }

        /// <summary>The health every enemy of this battle comes with.</summary>
        public int EnemyHealth { get; }

        /// <summary>The towers standing, in the order they were placed.</summary>
        public IReadOnlyList<Tower> Towers => towers;

        /// <summary>How many placements this battle has refused.</summary>
        public int TowersRefused { get; private set; }

        /// <summary>
        /// What <see cref="PlaceTower"/> would return for this cell now, without placing, spending or counting
        /// anything. Spec: Specs/build-tower.md.
        /// </summary>
        public TowerPlacement CanPlaceTower(Cell cell) => Placement(cell);

        /// <summary>
        /// Builds a tower on the character's <see cref="Player.BuildCell"/>, exactly as <see cref="PlaceTower"/> does
        /// there. With no character, refuses as <see cref="TowerPlacement.OutsideLevel"/>. Spec: Specs/build-tower.md.
        /// </summary>
        public TowerPlacement BuildTower() => PlaceTower(Player != null ? Player.BuildCell : NoCell);

        /// <summary>How many enemies towers have destroyed. A destroyed enemy is no longer in <see cref="Enemies"/>.</summary>
        public int EnemiesDestroyed { get; private set; }

        /// <summary>
        /// Puts a tower on this cell for <see cref="TowerCost"/> and returns <see cref="TowerPlacement.Placed"/>; or
        /// places nothing, spends nothing, counts the refusal in <see cref="TowersRefused"/> and returns why. The
        /// cell's reasons and <see cref="TowerPlacement.BattleOver"/> come before <see cref="TowerPlacement.NotEnoughMoney"/>. It starts nothing; a tower placed with
        /// an enemy in reach fires at the next <see cref="Advance"/> that lets time pass.
        /// </summary>
        public TowerPlacement PlaceTower(Cell cell)
        {
            var result = Placement(cell);
            if (result == TowerPlacement.Placed)
            {
                towers.Add(new Tower(this, cell));
                Money -= TowerCost;
            }
            else TowersRefused++;
            return result;
        }

        private TowerPlacement Placement(Cell cell)
        {
            if (Over) return TowerPlacement.BattleOver;
            if (Level == null || !Level.Contains(cell)) return TowerPlacement.OutsideLevel;
            if (Lane.Contains(cell)) return TowerPlacement.OnLane;
            foreach (var tower in towers)
                if (tower.Cell == cell) return TowerPlacement.OnTower;
            // So that a tower never traps the character. Spec: Specs/move.md.
            if (Player != null && Player.Covers(cell)) return TowerPlacement.OnPlayer;
            // Only a tower that would otherwise stand is refused for money.
            if (Money < TowerCost) return TowerPlacement.NotEnoughMoney;
            return TowerPlacement.Placed;
        }

        // Money. Spec: Specs/money.md.

        /// <summary>The money the player had at the start of this battle: a copy of <see cref="BattleSettings.StartingMoney"/>.</summary>
        public int StartingMoney { get; }

        /// <summary>What one tower costs in this battle: a copy of <see cref="BattleSettings.TowerCost"/>.</summary>
        public int TowerCost { get; }

        /// <summary>What each enemy destroyed by a tower earns in this battle: a copy of <see cref="BattleSettings.KillReward"/>.</summary>
        public int KillReward { get; }

        /// <summary>
        /// The money the player has now: <see cref="StartingMoney"/>, <see cref="TowerCost"/> less for each tower
        /// placed, <see cref="KillReward"/> more for each enemy a tower destroyed. Never below 0.
        /// </summary>
        public int Money { get; private set; }

        // Play again. Spec: Specs/hud.md.

        /// <summary>
        /// Once the battle is won or lost, makes it as it was when it was made, with the numbers it was made with:
        /// full goal health, the starting money, no towers and no enemies, every count at 0, wave 0, waiting for
        /// <see cref="StartWaves"/>, and the character standing still on the level's start cell, facing 0. Returns
        /// true. Before the battle is over it changes nothing and returns false.
        /// </summary>
        public bool Restart()
        {
            if (!Over) return false;
            enemies.Clear();
            towers.Clear();
            inWave = false;
            spawned = 0;
            spawnLeft = 0.0;
            breakLeft = 0.0;
            Phase = BattlePhase.Waiting;
            Wave = 0;
            GoalHealth = StartingGoalHealth;
            Money = StartingMoney;
            EnemiesArrived = 0;
            EnemiesDestroyed = 0;
            TowersRefused = 0;
            Player?.Reset();
            return true;
        }

        /// <summary>
        /// Starts the waves: the first wave starts at once, and its first enemy comes at once. True if it started them;
        /// false, changing nothing, once they have started or the battle is over.
        /// </summary>
        public bool StartWaves()
        {
            if (Phase != BattlePhase.Waiting) return false;
            Phase = BattlePhase.Running;
            StartWave(1);
            return true;
        }

        /// <summary>
        /// Puts one new enemy, walking at <see cref="EnemySpeed"/>, on the centre of the spawn and returns it. It has
        /// not walked yet. It starts no wave. Once the battle is won or lost it sends nothing and returns null.
        /// </summary>
        public Enemy SendEnemy()
        {
            if (Over) return null;
            var enemy = NewEnemy();
            enemies.Add(enemy);
            return enemy;
        }

        /// <summary>
        /// Lets this many seconds of game time pass: enemies walk, waves bring enemies, breaks run out. Each enemy
        /// that reaches the goal leaves <see cref="Enemies"/> and costs the goal <see cref="HealthCostPerEnemy"/>.
        /// The moment the battle is won or lost, everything stops, also if the step went further. Negative time
        /// throws <see cref="ArgumentOutOfRangeException"/> and changes nothing. With no time (0, as while the game is
        /// paused) nothing happens either: no tower fires, also one just placed.
        /// </summary>
        public void Advance(float seconds)
        {
            if (!(seconds >= 0f)) throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "time can't run backwards");
            if (seconds == 0f) return;
            // The step is cut at every moment something happens (an arrival, a new enemy, the end of a break), so
            // one big step ends where many small ones do.
            double left = seconds;
            while (!Over)
            {
                var step = Math.Min(left, UntilNextEvent());
                if (step < 0.0) step = 0.0;
                foreach (var enemy in enemies) enemy.Walk(step);
                foreach (var tower in towers) tower.Wait(step);
                if (inWave && spawned < waveSizes[Wave - 1]) spawnLeft -= step;
                else if (Phase == BattlePhase.Running && !inWave) breakLeft -= step;
                left -= step;
                Settle();
                if (left <= 0.0) break;
            }
        }

        /// <summary>Seconds until the next thing that changes the battle, other than walking on.</summary>
        private double UntilNextEvent()
        {
            var next = double.PositiveInfinity;
            foreach (var enemy in enemies)
            {
                next = Math.Min(next, enemy.SecondsToGoal);
                // Entering a cell can bring it in or out of a tower's reach.
                if (towers.Count > 0) next = Math.Min(next, enemy.SecondsToNextCell);
            }
            foreach (var tower in towers)
                if (tower.Reload > Moment) next = Math.Min(next, tower.Reload);
            if (inWave && spawned < waveSizes[Wave - 1]) next = Math.Min(next, spawnLeft);
            else if (Phase == BattlePhase.Running && !inWave) next = Math.Min(next, breakLeft);
            return next;
        }

        /// <summary>
        /// Handles everything that happens at the present moment: arrivals, a loss, new enemies, shots, the end of a
        /// wave or a break, a win.
        /// </summary>
        private void Settle()
        {
            // An enemy on the goal is gone before any tower can shoot it, even at the same moment.
            for (var i = 0; i < enemies.Count; i++)
            {
                if (!enemies[i].ReachedGoal) continue;
                enemies.RemoveAt(i--);
                EnemiesArrived++;
                GoalHealth = Math.Max(0, GoalHealth - HealthCostPerEnemy);
            }
            if (GoalHealth == 0)
            {
                Phase = BattlePhase.Lost;
                return;
            }
            // One thing can lead to another at the same moment (a new enemy in reach is shot and destroyed, so the
            // wave is gone and the break starts), so this repeats until nothing more happens. It ends: a tower fires
            // at most once before it reloads, and a spawn or the start of a wave sets a timer above 0.
            bool changed;
            do
            {
                changed = false;
                var running = Phase == BattlePhase.Running;
                if (running && inWave && spawned < waveSizes[Wave - 1] && spawnLeft <= Moment)
                {
                    enemies.Add(NewEnemy());
                    spawned++;
                    spawnLeft += SpawnInterval;
                    changed = true;
                }
                if (Fire()) changed = true;
                if (!running) return;
                if (inWave && spawned == waveSizes[Wave - 1] && enemies.Count == 0)
                {
                    inWave = false;
                    if (Wave == WaveCount)
                    {
                        Phase = BattlePhase.Won;
                        return;
                    }
                    breakLeft = WaveBreak;
                    changed = true;
                }
                if (!inWave && breakLeft <= Moment)
                {
                    StartWave(Wave + 1);
                    changed = true;
                }
            } while (changed);
        }

        /// <summary>Starts this wave: its first enemy comes at once.</summary>
        private void StartWave(int wave)
        {
            Wave = wave;
            inWave = true;
            enemies.Add(NewEnemy());
            spawned = 1;
            spawnLeft = SpawnInterval;
        }

        private Enemy NewEnemy() => new Enemy(Lane, EnemySpeed, EnemyHealth);

        /// <summary>
        /// Every ready tower with a target fires, in the order they were placed. An enemy at 0 health leaves the lane
        /// at once, so the towers after it aim at the next one in reach or hold their shot.
        /// </summary>
        /// <returns>True if any tower fired.</returns>
        private bool Fire()
        {
            var fired = false;
            foreach (var tower in towers)
            {
                var hit = tower.Fire(Moment, TowerDamage, TowerFireInterval);
                if (hit == null) continue;
                fired = true;
                if (hit.Health > 0) continue;
                enemies.Remove(hit);
                EnemiesDestroyed++;
                Money += KillReward;
            }
            return fired;
        }
    }

    /// <summary>Where a battle stands. Spec: Specs/waves.md.</summary>
    public enum BattlePhase
    {
        /// <summary>Before the waves are started. Enemies sent by hand still walk.</summary>
        Waiting,
        /// <summary>From the start of the first wave until the battle is won or lost, breaks included.</summary>
        Running,
        /// <summary>The last wave is gone and the goal has health left. Nothing moves or comes any more.</summary>
        Won,
        /// <summary>The goal's health reached 0. Nothing moves or comes any more.</summary>
        Lost,
    }
}
