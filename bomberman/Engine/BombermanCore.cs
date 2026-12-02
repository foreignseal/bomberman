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
    
    public IReadOnlyList<Player> Players => _players;
    public IReadOnlyList<Bomb> Bombs => _bombs;

    public GameState State { get; set; } = GameState.Waiting;
    public Grid GameGrid { get; }
    
    public int RemainingTicks { get; private set; }
    public bool NoTime => RemainingTicks <= 0;
    public int RemainingSeconds => RemainingTicks / TicksPerSecond;

    public event Action<int, int> BombExplosion;
    public event Action<int, int> BlockDestroyed;
    public event Action<Player> PlayerDied;
    public event Action<Player, PowerUp, int, int> PowerUpCollected;
    public event Action<GameState> GameStateChange;

    public BombermanCore(int gridWidth, int gridHeight)
    {
        GameGrid = new Grid(gridWidth, gridHeight);
        RemainingTicks = MatchDuration * TicksPerSecond;
    }

    public bool Start()
    {
        if (State != GameState.Waiting || _players.Count < 2) return false;

        ChangeState(GameState.Playing);
        return true;
    }

    public void Tick()
    {
        if (State != GameState.Playing) return;

        if (RemainingTicks > 0) RemainingTicks--;
        else ChangeState(GameState.GameOver);

        foreach (var player in _players) player.Tick();
        foreach (var bomb in _bombs) bomb.Tick();


    }

    private void ChangeState(GameState newState)
    {
        State = newState;
        GameStateChange?.Invoke(newState);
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
    }

    public void NotifyBombExploded(Bomb bomb)
    {
        BombExplosion?.Invoke(bomb.X, bomb.Y);
        _bombs.Remove(bomb);
    }

    public void NotifyPlayerDied(Player player)
    {
        PlayerDied?.Invoke(player);
    }
}