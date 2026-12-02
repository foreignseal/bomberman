namespace Bomberman.Engine;

public class Player
{
    // Speed is counted as how many ticks for one tile movement.
    public const int BaseMovement = 4;
    public const int FastMovement = 2;

    public const int MaxBombsCap = 3;

    private readonly BombermanCore _game;

    public int X { get; private set; }
    public int Y { get; private set; }
    public bool IsAlive { get; private set; } = true;
    public int Score { get; private set; }
    
    public int MoveCooldownTicks { get; private set; }

    private readonly List<PowerUp> _activePowerUps = new();
    public IReadOnlyList<PowerUp> ActivePowerUps => _activePowerUps;

    public Player(int startX, int startY, BombermanCore game)
    {
        X = startX;
        Y = startY;
        _game = game;
    }

    public void Tick()
    {
        if (MoveCooldownTicks > 0) MoveCooldownTicks--;
        
        foreach (var pUp in _activePowerUps)
        {
            pUp.Tick();
        }

        _activePowerUps.RemoveAll(p => p.IsExpired);
    }

    public bool Move(int dx, int dy)
    {
        if (_game.State != GameState.Playing || !IsAlive || MoveCooldownTicks > 0) return false;

        if (Math.Abs(dx) + Math.Abs(dy) != 1) return false;

        int tX = X + dx;
        int tY = Y + dy;

        if (!_game.IsWalkable(tX, tY, HasPowerUp(PowerType.NoClip))) return false;
        if (!_game.HasBomb(tX, tY) && !HasPowerUp(PowerType.BombNoClip)) return false;

        X = tX;
        Y = tY;

        MoveCooldownTicks = HasPowerUp(PowerType.Speed) ? FastMovement : BaseMovement;
        return true;
    }

    public Bomb? PlaceBomb ()
    {
        if (_game.State != GameState.Playing || !IsAlive) return null;
        if (_game.GameGrid.GetTile(X, Y) != TileType.Empty) return null;
        if (_game.HasBomb(X, Y)) return null;

        int currentCap = HasPowerUp(PowerType.MoreBomb) ? 10 : MaxBombsCap;
        if (_game.CountBombs(this) >= currentCap) return null;

        var bomb = new Bomb(X, Y, this, _game);
        _game.AddBomb(bomb);

        return bomb;
    }

    public void Remote(Bomb bomb)
    {
        if (!IsAlive || !HasPowerUp(PowerType.Remote)) return;
        if (bomb.Owner != this) return;

        bomb.Explode();
    }

    public void AddScore(int points)
    {
        Score += points;
    }

    public void AddPowerUp(PowerUp powerUp)
    {
        if (_activePowerUps.FirstOrDefault(p => p.Type == powerUp.Type) is { } existingPowerUp)
        {
            existingPowerUp.Refresh();
            return;
        }

        _activePowerUps.Add(powerUp);
    }

    public void Die() => IsAlive = false;
    public bool HasPowerUp(PowerType type) => _activePowerUps.Any(p => p.Type == type && !p.IsExpired);
}