namespace Bomberman.Engine;

public enum GameState
{
    Waiting,
    Playing,
    GameOver
}

public class BombermanCore
{
    public const int TicksPerSecond = 12;
    public const int MatchDuration = 180; // seconds
    public const int FuseTicks = 3 * TicksPerSecond;

    private readonly List<Player> _players = new();
    private readonly List<Bomb> _bombs = new();
    private readonly List<PowerUp> _powerUps = new();
    
    public IReadOnlyList<Player> Players => _players;
    public IReadOnlyList<Bomb> Bombs => _bombs;
    public IReadOnlyList<PowerUp> PowerUps => _powerUps;

    public GameState State { get; private set; } = GameState.Waiting;
    public Grid GameGrid { get; }
    
    public int RemainingTicks { get; private set; }
    public bool NoTime => RemainingTicks <= 0;
    public int RemainingSeconds => RemainingTicks / TicksPerSecond;

    public event Action<Bomb, IReadOnlyList<(int x, int y)>>? BombExplosion;
    public event Action<Bomb>? BombPlaced;
    public event Action<int, int>? BlockDestroyed;
    public event Action<Player>? PlayerDied;
    public event Action<Player, PowerUp, int, int>? PowerUpCollected;
    public event Action<PowerUp>? PowerUpRevealed;
    public event Action<Player, PowerUp>? PowerUpExpired;
    public event Action<GameState>? GameStateChange;

    public BombermanCore(int gridWidth = 15, int gridHeight = 13)
    {
        GameGrid = new Grid(gridWidth, gridHeight);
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
        if (State != GameState.Playing) return;

        RemainingTicks--;
        if (RemainingTicks <= 0)
        {
            ChangeState(GameState.GameOver);
            return;
        }

        foreach (var player in _players) player.Tick();
        foreach (var bomb in _bombs.ToList())
        {
            if (!bomb.HasExploded) bomb.Tick();
        }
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
        var placedWalls = new List<(int x, int y)>();
        var rng = Random.Shared;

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

        var wallArray = placedWalls.ToArray();
        rng.Shuffle(wallArray);

        int powerUpCount = (int)Math.Round(wallArray.Length * 0.1);
        var powerTypes = Enum.GetValues<PowerType>();

        for (int i = 0; i < powerUpCount; i++)
        {
            var (x, y) = wallArray[i];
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

    private bool IsSpawnSafe(int x, int y)
    {
        return _players.Any(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y) <= 1 );
    }

    public void NotifyBombExploded(Bomb bomb, IReadOnlyList<(int x, int y)> blastCells)
    {
        _bombs.Remove(bomb);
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