#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace Bomberman.Engine
{
    public enum GameState
    {
        Waiting,
        Playing,
        Paused,
        GameOver
    }

    public class BombermanCore
    {
        public const int TicksPerSecond = 12;
        public const int MatchDuration = 180;
        public const int FuseTicks = 3 * TicksPerSecond;
        public const int ExplosionTicks = 6;
        public const int MaxPauseTicks = 30 * TicksPerSecond;

        private readonly List<Player> _players = new();
        private readonly List<Bomb> _bombs = new();
        private readonly List<PowerUp> _powerUps = new();
        private readonly List<Explosion> _explosions = new();

        public IReadOnlyList<Player> Players => _players;
        public IReadOnlyList<Bomb> Bombs => _bombs;
        public IReadOnlyList<PowerUp> PowerUps => _powerUps;
        public IReadOnlyList<Explosion> Explosions => _explosions;

        public GameState State { get; private set; } = GameState.Waiting;
        public Grid GameGrid { get; }
        public MatchSettings Settings { get; }
        public int ActiveSeed { get; private set; }

        public Player? PausedBy { get; private set; }
        public int PauseRemainingTicks { get; private set; }
        public int PauseRemainingSeconds => PauseRemainingTicks / TicksPerSecond;

        public int RemainingTicks { get; private set; }
        public bool NoTime => RemainingTicks <= 0;
        public int RemainingSeconds => RemainingTicks / TicksPerSecond;

        public event Action<Bomb, IReadOnlyList<(int x, int y)>>? BombExplosion;
        public event Action<Explosion>? ExplosionEnded;
        public event Action<Bomb>? BombPlaced;
        public event Action<int, int>? BlockDestroyed;
        public event Action<Player>? PlayerDied;
        public event Action<Player, PowerUp, int, int>? PowerUpCollected;
        public event Action<PowerUp>? PowerUpRevealed;
        public event Action<Player, PowerUp>? PowerUpExpired;
        public event Action<GameState>? GameStateChange;

        public BombermanCore(int gridWidth = 15, int gridHeight = 13, MatchSettings? settings = null)
        {
            Settings = settings ?? new MatchSettings();

            if (Settings.MapMode == MapMode.Custom && Settings.CustomMap != null)
            {
                GameGrid = new Grid(Settings.CustomMap.Width, Settings.CustomMap.Height);
                GameGrid.LoadFromCustomMap(Settings.CustomMap);
            }
            else
            {
                GameGrid = new Grid(gridWidth, gridHeight);
            }

            RemainingTicks = MatchDuration * TicksPerSecond;
        }

        public bool Start()
        {
            if (State != GameState.Waiting || _players.Count < 2) return false;

            GenerateMap();
            ChangeState(GameState.Playing);
            return true;
        }

        public void Tick()
        {
            if (State == GameState.Paused)
            {
                PauseRemainingTicks--;
                if (PauseRemainingTicks <= 0)
                {
                    PausedBy = null;
                    PauseRemainingTicks = 0;
                    ChangeState(GameState.Playing);
                }
                return;
            }

            if (State != GameState.Playing) return;

            RemainingTicks--;
            if (RemainingTicks <= 0)
            {
                ChangeState(GameState.GameOver);
                return;
            }

            foreach (var player in _players) player.Tick();

            TickExplosions();
            if (State != GameState.Playing) return;

            foreach (var bomb in _bombs.ToList())
            {
                if (!bomb.HasExploded) bomb.Tick();
            }
        }

        public bool RequestPause(Player requester)
        {
            if (State != GameState.Playing) return false;
            if (!_players.Contains(requester) || !requester.IsAlive) return false;
            if (Settings.MaxPausesPerPlayer.HasValue && requester.PausesUsed >= Settings.MaxPausesPerPlayer.Value) return false;

            requester.IncrementPausesUsed();
            PausedBy = requester;
            PauseRemainingTicks = MaxPauseTicks;
            ChangeState(GameState.Paused);
            return true;
        }

        public bool RequestResume(Player requester)
        {
            if (State != GameState.Paused) return false;
            if (requester != PausedBy) return false;

            PausedBy = null;
            PauseRemainingTicks = 0;
            ChangeState(GameState.Playing);
            return true;
        }

        private void TickExplosions()
        {
            for (int i = _explosions.Count - 1; i >= 0; i--)
            {
                var explosion = _explosions[i];
                explosion.Tick();
                if (explosion.IsExpired)
                {
                    _explosions.RemoveAt(i);
                    ExplosionEnded?.Invoke(explosion);
                    continue;
                }

                ApplyExplosionDamage(explosion.Owner, explosion.Cells);
                ChainBombsInExplosion(explosion.Cells);
            }
        }

        private void ChainBombsInExplosion(IReadOnlyList<(int x, int y)> cells)
        {
            var toExplode = new List<Bomb>();
            foreach (var (x, y) in cells)
            {
                var bomb = GetBomb(x, y);
                if (bomb != null && !bomb.HasExploded && !toExplode.Contains(bomb))
                {
                    toExplode.Add(bomb);
                }
            }

            foreach (var bomb in toExplode) bomb.Explode();
        }

        private void ChangeState(GameState newState)
        {
            State = newState;
            GameStateChange?.Invoke(newState);
        }

        public bool AddPlayer(Player player)
        {
            if (State != GameState.Waiting) return false;
            if (_players.Contains(player)) return false;
            if (_players.Count >= 4) return false;
            if (!GameGrid.IsWalkable(player.X, player.Y)) return false;

            _players.Add(player);
            return true;
        }

        public bool IsWalkable(int x, int y, bool noClip = false)
        {
            return GameGrid.IsWalkable(x, y, noClip);
        }

        public bool HasBomb(int x, int y)
        {
            return GameGrid.HasBomb(x, y, _bombs);
        }

        public bool HasActiveExplosion(int x, int y)
        {
            return _explosions.Any(e => !e.IsExpired && e.Contains(x, y));
        }

        public Bomb? GetBomb(int x, int y)
        {
            return _bombs.FirstOrDefault(b => b.X == x && b.Y == y);
        }

        public int CountBombs(Player player)
        {
            return _bombs.Count(b => b.Owner == player);
        }

        public void AddBomb(Bomb bomb)
        {
            _bombs.Add(bomb);
            BombPlaced?.Invoke(bomb);
        }

        private void GenerateMap()
        {
            ActiveSeed = Settings.Seed ?? new Random().Next();
            var rng = new Random(ActiveSeed);
            var placedWalls = new List<(int x, int y)>();

            if (Settings.MapMode == MapMode.Classic)
            {
                for (int x = 1; x < GameGrid.Width - 1; x++)
                {
                    for (int y = 1; y < GameGrid.Height - 1; y++)
                    {
                        if (GameGrid.GetTile(x, y) != TileType.Empty) continue;
                        if (IsSpawnSafe(x, y)) continue;

                        if (rng.NextDouble() < 0.3)
                        {
                            GameGrid.PlaceDestructibleWall(x, y);
                            placedWalls.Add((x, y));
                        }
                    }
                }
            }
            else
            {
                for (int x = 1; x < GameGrid.Width - 1; x++)
                {
                    for (int y = 1; y < GameGrid.Height - 1; y++)
                    {
                        if (GameGrid.GetTile(x, y) == TileType.DestructibleWall)
                        {
                            placedWalls.Add((x, y));
                        }
                    }
                }
            }

            if (!Settings.PowerUpsEnabled || placedWalls.Count == 0) return;

            for (int i = placedWalls.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var temp = placedWalls[i];
                placedWalls[i] = placedWalls[j];
                placedWalls[j] = temp;
            }

            int powerUpCount = (int)Math.Round(placedWalls.Count * 0.1);
            var powerTypes = (PowerType[])Enum.GetValues(typeof(PowerType));

            for (int i = 0; i < powerUpCount; i++)
            {
                var (x, y) = placedWalls[i];
                var randomType = powerTypes[rng.Next(powerTypes.Length)];
                _powerUps.Add(new PowerUp(x, y, randomType, true));
            }
        }

        public bool TryCollectPowerUp(Player player)
        {
            var powerUp = _powerUps.FirstOrDefault(p => p.X == player.X && p.Y == player.Y && !p.IsHidden);
            if (powerUp is null) return false;

            _powerUps.Remove(powerUp);
            player.AddPowerUp(powerUp);
            return true;
        }

        public void ApplyExplosionDamage(Player owner, IReadOnlyList<(int x, int y)> blastCells)
        {
            foreach (var player in _players)
            {
                if (!player.IsAlive) continue;

                bool hit = false;
                for (int i = 0; i < blastCells.Count; i++)
                {
                    if (blastCells[i].x == player.X && blastCells[i].y == player.Y)
                    {
                        hit = true;
                        break;
                    }
                }

                if (!hit) continue;
                if (player == owner && player.HasPowerUp(PowerType.BlastNoClip)) continue;
                if (player.HasPowerUp(PowerType.Invincible)) continue;

                player.Die();
                if (player != owner) owner.AddScore(500);
                NotifyPlayerDied(player);
            }
        }

        public void CheckPlayerExplosionHazard(Player player)
        {
            if (!player.IsAlive) return;

            foreach (var explosion in _explosions)
            {
                if (explosion.IsExpired || !explosion.Contains(player.X, player.Y)) continue;
                if (player == explosion.Owner && player.HasPowerUp(PowerType.BlastNoClip)) continue;
                if (player.HasPowerUp(PowerType.Invincible)) continue;

                player.Die();
                if (player != explosion.Owner) explosion.Owner.AddScore(500);
                NotifyPlayerDied(player);
                return;
            }
        }

        private bool IsSpawnSafe(int x, int y)
        {
            return _players.Any(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y) <= 1);
        }

        public void NotifyBombExploded(Bomb bomb, IReadOnlyList<(int x, int y)> blastCells)
        {
            _bombs.Remove(bomb);
            _explosions.Add(new Explosion(bomb.Owner, blastCells, ExplosionTicks));
            BombExplosion?.Invoke(bomb, blastCells);
        }

        public void NotifyBlockDestroyed(int x, int y)
        {
            BlockDestroyed?.Invoke(x, y);

            var powerUp = _powerUps.FirstOrDefault(p => p.X == x && p.Y == y && p.IsHidden);
            if (powerUp != null)
            {
                powerUp.Reveal();
                NotifyPowerUpRevealed(powerUp);
            }
        }

        public void NotifyPlayerDied(Player player)
        {
            PlayerDied?.Invoke(player);

            if (State == GameState.Playing && _players.Count(p => p.IsAlive) <= 1)
            {
                ChangeState(GameState.GameOver);
            }
        }

        public void NotifyPowerUpCollected(Player player, PowerUp powerUp)
        {
            PowerUpCollected?.Invoke(player, powerUp, player.X, player.Y);
        }

        public void NotifyPowerUpRevealed(PowerUp powerUp)
        {
            PowerUpRevealed?.Invoke(powerUp);
        }

        public void NotifyPowerUpExpired(Player player, PowerUp powerUp)
        {
            PowerUpExpired?.Invoke(player, powerUp);
        }
    }
}
