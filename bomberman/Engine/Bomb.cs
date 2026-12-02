namespace Bomberman.Engine;

public class Bomb
{
    public int X { get; }
    public int Y { get; }
    public Player Owner { get; }
    private readonly BombermanCore _game;

    public Bomb(int x, int y, Player owner, BombermanCore game)
    {
        X = x;
        Y = y;
        Owner = owner;
        _game = game;
    }

    public void Tick()
    {  
    }
}