using Bomberman;
using Bomberman.Engine;

if (args.Length > 0 && (args[0].Equals("test", StringComparison.OrdinalIgnoreCase) || args[0].Equals("testes", StringComparison.OrdinalIgnoreCase)))
{
    return Tests.Run();
}

Console.WriteLine("Simulation Bomberman");

var game = new BombermanCore(15, 13);
var p1 = new Player(1, 1, game);
var p2 = new Player(13, 11, game);

string Name(Player p) => p == p1 ? "Player 1" : "Player 2";
int curTick = 0;
string Prefix() => $"[Tick {curTick,3} | {game.RemainingSeconds,3}s]";

game.GameStateChange += state =>
    Console.WriteLine($"{Prefix()} New game state: {state}");

game.BombPlaced += bomb =>
    Console.WriteLine($"{Prefix()} {Name(bomb.Owner)} placed a bomb ({bomb.X}, {bomb.Y})");

game.BombExplosion += (bomb, cells) =>
    Console.WriteLine($"{Prefix()} {Name(bomb.Owner)}'s Bomb ({bomb.X}, {bomb.Y}) exploded ({cells.Count} cells)");

game.BlockDestroyed += (x, y) =>
    Console.WriteLine($"{Prefix()} Wall destroyed ({x}, {y})");

game.PowerUpRevealed += pu =>
    Console.WriteLine($"{Prefix()} Power-Up revealed! ({pu.X}, {pu.Y}): {pu.Type}");

game.PowerUpCollected += (player, pu, x, y) =>
    Console.WriteLine($"{Prefix()} {Name(player)} got {pu.Type} ({x}, {y}) (Score: {player.Score})");

game.PowerUpExpired += (player, pu) =>
    Console.WriteLine($"{Prefix()} Power-up {pu.Type} ({Name(player)}) expired.");

game.PlayerDied += player =>
    Console.WriteLine($"{Prefix()} {Name(player)} was killed!");

void Next(int ticks)
{
    for (int i = 0; i < ticks && game.State == GameState.Playing; i++)
    {
        curTick++;
        game.Tick();
    }
}

void MoveIt(Player player, int dx, int dy)
{
    while (player.MoveCooldownTicks > 0 && game.State == GameState.Playing)
    {
        Next(1);
    }

    if (player.Move(dx, dy))
    {
        Console.WriteLine($"{Prefix()} {Name(player)} moved ({player.X}, {player.Y})");
    }
}

game.AddPlayer(p1);
game.AddPlayer(p2);
game.Start();

int walls = 0;
for (int x = 0; x < game.GameGrid.Width; x++)
{
    for (int y = 0; y < game.GameGrid.Height; y++)
    {
        if (game.GameGrid.GetTile(x, y) == TileType.DestructibleWall) walls++;
    }
}

Console.WriteLine($"{Prefix()} Map generated ({game.GameGrid.Width}x{game.GameGrid.Height}): {walls} walls || {game.PowerUps.Count} Power-Ups.\n");

for (int x = 1; x < game.GameGrid.Width - 1; x++)
{
    if (game.GameGrid.GetTile(x, 1) == TileType.DestructibleWall)
        game.GameGrid.SetTile(x, 1, TileType.Empty);
}
for (int y = 1; y < game.GameGrid.Height - 1; y++)
{
    if (game.GameGrid.GetTile(13, y) == TileType.DestructibleWall)
        game.GameGrid.SetTile(13, y, TileType.Empty);
}

game.GameGrid.SetTile(4, 1, TileType.DestructibleWall);
game.GameGrid.SetTile(12, 7, TileType.Empty);

Console.WriteLine();
Console.WriteLine("--- Phase 1: Movement and Wall Destruction ---");
MoveIt(p1, 1, 0);
MoveIt(p1, 1, 0);
p1.PlaceBomb();
MoveIt(p1, -1, 0);
MoveIt(p1, -1, 0);
MoveIt(p1, 0, 1);
Next(BombermanCore.FuseTicks);

Console.WriteLine();
Console.WriteLine("--- Phase 2: Power-ups and Remote Detonation ---");
p1.AddPowerUp(new PowerUp(p1.X, p1.Y, PowerType.Speed, false));
p1.AddPowerUp(new PowerUp(p1.X, p1.Y, PowerType.Remote, false));
MoveIt(p1, 0, -1);

while (p1.X < 13 && game.State == GameState.Playing)
{
    MoveIt(p1, 1, 0);
}

while (p1.Y < 8 && game.State == GameState.Playing)
{
    MoveIt(p1, 0, 1);
}

Console.WriteLine("\n--- Phase 3: Attack on Player 2 ---");
var finalBomb = p1.PlaceBomb();
MoveIt(p1, 0, -1);
MoveIt(p1, -1, 0);
if (finalBomb != null)
{
    Console.WriteLine($"{Prefix()} Player 1 activated remote!");
    p1.Remote(finalBomb);
    Next(2);
}

Console.WriteLine();
Console.WriteLine("=== FINAL SUMMARY ===");
Console.WriteLine($"State: {game.State} | Remaining time: {game.RemainingSeconds}s");
Console.WriteLine($"Player 1 -> Alive: {p1.IsAlive} | Position: ({p1.X}, {p1.Y}) | Score: {p1.Score}");
Console.WriteLine($"Player 2 -> Alive: {p2.IsAlive} | Position: ({p2.X}, {p2.Y}) | Score: {p2.Score}");
Console.WriteLine("\nTests: dotnet run --project bomberman -- testes");

return 0;
