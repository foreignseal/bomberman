using Bomberman.Engine;

namespace Bomberman;

public static class Tests
{
    private static int passed, failed;

    private static void Test(string name, Func<bool> verify)
    {
        bool ok;
        try { ok = verify(); }
        catch (Exception e) { ok = false; name += $" (error: {e.Message})"; }
        Console.WriteLine((ok ? "  ✔ " : "  ✘ ") + name);
        if (ok) passed++; else failed++;
    }

    private static (BombermanCore game, Player p1, Player p2) CreateReadyGame()
    {
        var game = new BombermanCore();
        var p1 = new Player(1, 1, game);
        var p2 = new Player(13, 11, game);
        game.AddPlayer(p1);
        game.AddPlayer(p2);
        game.Start();
        return (game, p1, p2);
    }

    private static void ClearWalls(BombermanCore game)
    {
        for (int x = 1; x < game.GameGrid.Width - 1; x++)
        {
            for (int y = 1; y < game.GameGrid.Height - 1; y++)
            {
                if (game.GameGrid.GetTile(x, y) == TileType.DestructibleWall)
                {
                    game.GameGrid.SetTile(x, y, TileType.Empty);
                }
            }
        }
    }

    private static void AdvanceTicks(BombermanCore game, int ticks)
    {
        for (int i = 0; i < ticks; i++) game.Tick();
    }

    public static int Run()
    {
        passed = 0;
        failed = 0;

        Test("1. Game starts in Waiting state", () =>
            new BombermanCore().State == GameState.Waiting);

        Test("2. Start() fails with fewer than 2 players", () =>
        {
            var game = new BombermanCore();
            game.AddPlayer(new Player(1, 1, game));
            return !game.Start() && game.State == GameState.Waiting;
        });

        Test("3. Start() transitions to Playing and fires GameStateChange", () =>
        {
            var game = new BombermanCore();
            GameState? lastState = null;
            game.GameStateChange += s => lastState = s;
            game.AddPlayer(new Player(1, 1, game));
            game.AddPlayer(new Player(13, 11, game));
            bool started = game.Start();
            return started && game.State == GameState.Playing && lastState == GameState.Playing;
        });

        Test("4. AddPlayer() rejects solid wall, duplicates, more than 4, and after Start", () =>
        {
            var game = new BombermanCore();
            var p1 = new Player(1, 1, game);
            var p2 = new Player(13, 1, game);
            var p3 = new Player(1, 11, game);
            var p4 = new Player(13, 11, game);
            var p5 = new Player(3, 1, game);
            var onWall = new Player(0, 0, game);

            bool rejectWall = !game.AddPlayer(onWall);
            bool addP1 = game.AddPlayer(p1);
            bool rejectDup = !game.AddPlayer(p1);
            bool addRest = game.AddPlayer(p2) && game.AddPlayer(p3) && game.AddPlayer(p4);
            bool rejectFifth = !game.AddPlayer(p5);

            var game2 = new BombermanCore();
            game2.AddPlayer(new Player(1, 1, game2));
            game2.AddPlayer(new Player(13, 11, game2));
            game2.Start();
            bool rejectAfterStart = !game2.AddPlayer(new Player(1, 11, game2));

            return rejectWall && addP1 && rejectDup && addRest && rejectFifth && rejectAfterStart;
        });

        Test("5. Spawn zones stay clear of destructible walls after Start()", () =>
        {
            var (game, p1, p2) = CreateReadyGame();
            bool p1Clear = game.GameGrid.GetTile(p1.X, p1.Y) == TileType.Empty
                && game.GameGrid.GetTile(p1.X + 1, p1.Y) == TileType.Empty
                && game.GameGrid.GetTile(p1.X, p1.Y + 1) == TileType.Empty;
            bool p2Clear = game.GameGrid.GetTile(p2.X, p2.Y) == TileType.Empty
                && game.GameGrid.GetTile(p2.X - 1, p2.Y) == TileType.Empty
                && game.GameGrid.GetTile(p2.X, p2.Y - 1) == TileType.Empty;
            return p1Clear && p2Clear;
        });

        Test("6. Ticks do not advance in Waiting and timeout leads to GameOver", () =>
        {
            var game = new BombermanCore();
            int initial = game.RemainingTicks;
            game.Tick();
            bool pausedInWaiting = game.RemainingTicks == initial;

            var (game2, _, _) = CreateReadyGame();
            GameState? lastState = null;
            game2.GameStateChange += s => lastState = s;
            AdvanceTicks(game2, BombermanCore.MatchDuration * BombermanCore.TicksPerSecond);

            return pausedInWaiting && game2.NoTime && game2.State == GameState.GameOver && lastState == GameState.GameOver;
        });

        Test("7. Movement enforces base cooldown, blocks diagonals and walls", () =>
        {
            var (game, p1, _) = CreateReadyGame();
            bool blockDiagonal = !p1.Move(1, 1);
            bool blockSolidWall = !p1.Move(-1, 0);
            bool moved = p1.Move(1, 0);
            bool blockedByCooldown = !p1.Move(1, 0);

            AdvanceTicks(game, Player.BaseMovement - 1);
            bool stillInCooldown = !p1.Move(-1, 0);
            game.Tick();
            bool movedAfterCooldown = p1.Move(-1, 0);

            return blockDiagonal && blockSolidWall && moved && blockedByCooldown && stillInCooldown && movedAfterCooldown;
        });

        Test("8. Placing bomb fires BombPlaced, blocks walking onto it, and enforces cap of 3", () =>
        {
            var (game, p1, _) = CreateReadyGame();
            ClearWalls(game);

            int placed = 0;
            game.BombPlaced += _ => placed++;

            var b1 = p1.PlaceBomb();
            bool blockSameTile = p1.PlaceBomb() is null;
            p1.Move(1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            bool blockWalkBack = !p1.Move(-1, 0);

            var b2 = p1.PlaceBomb();
            p1.Move(1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            var b3 = p1.PlaceBomb();
            p1.Move(1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            var b4 = p1.PlaceBomb();

            return b1 != null && blockSameTile && blockWalkBack
                && b2 != null && b3 != null && b4 == null && placed == 3;
        });

        Test("9. Bomb explodes after FuseTicks, destroys wall, awards 100 score, and fires events", () =>
        {
            var (game, p1, _) = CreateReadyGame();
            ClearWalls(game);
            game.GameGrid.SetTile(4, 1, TileType.DestructibleWall);

            bool explodedEvent = false;
            bool blockEvent = false;
            game.BombExplosion += (_, _) => explodedEvent = true;
            game.BlockDestroyed += (x, y) => { if (x == 4 && y == 1) blockEvent = true; };

            p1.Move(1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            var bomb = p1.PlaceBomb();
            p1.Move(-1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            p1.Move(0, 1);

            AdvanceTicks(game, BombermanCore.FuseTicks - Player.BaseMovement);

            return bomb != null && bomb.HasExploded
                && explodedEvent && blockEvent
                && game.GameGrid.GetTile(4, 1) == TileType.Empty
                && p1.IsAlive
                && p1.Score == 100
                && game.Bombs.Count == 0;
        });

        Test("10. Explosion kills opponent, awards 500 score, fires PlayerDied and GameOver", () =>
        {
            var game = new BombermanCore();
            var p1 = new Player(1, 1, game);
            var p2 = new Player(4, 1, game);
            game.AddPlayer(p1);
            game.AddPlayer(p2);
            game.Start();
            ClearWalls(game);

            Player? deadPlayer = null;
            GameState? finalState = null;
            game.PlayerDied += p => deadPlayer = p;
            game.GameStateChange += s => finalState = s;

            p1.Move(1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            p1.PlaceBomb();
            p1.Move(-1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            p1.Move(0, 1);
            AdvanceTicks(game, BombermanCore.FuseTicks);

            return !p2.IsAlive && p1.IsAlive
                && p1.Score == 500
                && deadPlayer == p2
                && game.State == GameState.GameOver
                && finalState == GameState.GameOver;
        });

        Test("11. Chain explosion detonates another bomb in blast range", () =>
        {
            var (game, p1, _) = CreateReadyGame();
            ClearWalls(game);

            var b1 = p1.PlaceBomb();
            p1.Move(1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            p1.Move(1, 0);
            var b2 = p1.PlaceBomb();

            b1!.Explode();

            return b1.HasExploded && b2 != null && b2.HasExploded && game.Bombs.Count == 0;
        });

        Test("12. Speed power-up lowers movement cooldown to FastMovement", () =>
        {
            var (game, p1, _) = CreateReadyGame();
            ClearWalls(game);

            p1.AddPowerUp(new PowerUp(1, 1, PowerType.Speed, false));
            p1.Move(1, 0);
            bool cooldownMatches = p1.MoveCooldownTicks == Player.FastMovement;
            AdvanceTicks(game, Player.FastMovement);
            bool movedFaster = p1.Move(1, 0);

            return cooldownMatches && movedFaster;
        });

        Test("13. MoreBomb power-up raises active bomb limit past 3", () =>
        {
            var (game, p1, _) = CreateReadyGame();
            ClearWalls(game);
            p1.AddPowerUp(new PowerUp(1, 1, PowerType.MoreBomb, false));

            int placed = 0;
            for (int i = 0; i < 4; i++)
            {
                if (p1.PlaceBomb() != null) placed++;
                p1.Move(1, 0);
                AdvanceTicks(game, Player.BaseMovement);
            }

            return placed == 4;
        });

        Test("14. MoreRange power-up extends blast radius past 5 tiles", () =>
        {
            var (game, p1, _) = CreateReadyGame();
            ClearWalls(game);
            game.GameGrid.SetTile(9, 1, TileType.DestructibleWall);

            p1.AddPowerUp(new PowerUp(1, 1, PowerType.MoreRange, false));
            var bomb = p1.PlaceBomb();
            bomb!.Explode();

            return game.GameGrid.GetTile(9, 1) == TileType.Empty;
        });

        Test("15. NoClip power-up allows walking through destructible walls but not solid walls", () =>
        {
            var (game, p1, _) = CreateReadyGame();
            game.GameGrid.SetTile(2, 1, TileType.DestructibleWall);

            bool blockedWithout = !p1.Move(1, 0);
            p1.AddPowerUp(new PowerUp(1, 1, PowerType.NoClip, false));
            bool passedDestructible = p1.Move(1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            bool blockedSolid = !p1.Move(0, 1);

            return blockedWithout && passedDestructible && blockedSolid;
        });

        Test("16. BombNoClip power-up allows walking onto tiles with bombs", () =>
        {
            var (game, p1, _) = CreateReadyGame();
            ClearWalls(game);

            p1.PlaceBomb();
            p1.Move(1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            p1.AddPowerUp(new PowerUp(2, 1, PowerType.BombNoClip, false));

            return p1.Move(-1, 0) && p1.X == 1 && p1.Y == 1;
        });

        Test("17. BlastNoClip power-up protects owner from own bomb but not from enemy bombs", () =>
        {
            var game = new BombermanCore();
            var p1 = new Player(1, 1, game);
            var p2 = new Player(3, 1, game);
            game.AddPlayer(p1);
            game.AddPlayer(p2);
            game.Start();
            ClearWalls(game);

            p1.AddPowerUp(new PowerUp(1, 1, PowerType.BlastNoClip, false));
            var b1 = p1.PlaceBomb();
            b1!.Explode();
            bool survivedOwn = p1.IsAlive;

            var game2 = new BombermanCore();
            var a = new Player(1, 1, game2);
            var b = new Player(3, 1, game2);
            game2.AddPlayer(a);
            game2.AddPlayer(b);
            game2.Start();
            ClearWalls(game2);

            a.AddPowerUp(new PowerUp(1, 1, PowerType.BlastNoClip, false));
            var enemyBomb = b.PlaceBomb();
            enemyBomb!.Explode();
            bool killedByEnemy = !a.IsAlive;

            return survivedOwn && killedByEnemy;
        });

        Test("18. Invincible power-up protects player from opponent bomb blast", () =>
        {
            var game = new BombermanCore();
            var p1 = new Player(1, 1, game);
            var p2 = new Player(3, 1, game);
            game.AddPlayer(p1);
            game.AddPlayer(p2);
            game.Start();
            ClearWalls(game);

            p1.AddPowerUp(new PowerUp(1, 1, PowerType.Invincible, false));
            p2.AddPowerUp(new PowerUp(3, 1, PowerType.BlastNoClip, false));
            var bomb = p2.PlaceBomb();
            bomb!.Explode();

            return p1.IsAlive && p2.IsAlive && game.State == GameState.Playing;
        });

        Test("19. Remote power-up detonates owner's bomb early on next tick", () =>
        {
            var (game, p1, _) = CreateReadyGame();
            ClearWalls(game);

            p1.AddPowerUp(new PowerUp(1, 1, PowerType.Remote, false));
            var bomb = p1.PlaceBomb();
            p1.Move(0, 1);
            AdvanceTicks(game, Player.BaseMovement);
            p1.Move(0, 1);

            p1.Remote(bomb!);
            game.Tick();

            return bomb!.HasExploded && game.Bombs.Count == 0;
        });

        Test("20. Power-up awards score, refreshes on duplicate, and fires PowerUpExpired", () =>
        {
            var (game, p1, _) = CreateReadyGame();
            int collected = 0;
            PowerType? expired = null;
            game.PowerUpCollected += (_, _, _, _) => collected++;
            game.PowerUpExpired += (_, p) => expired = p.Type;

            var pu1 = new PowerUp(1, 1, PowerType.NoClip, false);
            p1.AddPowerUp(pu1);
            int firstScore = p1.Score;

            AdvanceTicks(game, 20);
            int beforeRefresh = p1.ActivePowerUps[0].RemainingTicks;

            p1.AddPowerUp(new PowerUp(1, 1, PowerType.NoClip, false));
            int afterRefresh = p1.ActivePowerUps[0].RemainingTicks;
            int secondScore = p1.Score;

            AdvanceTicks(game, afterRefresh);

            return firstScore == 50
                && secondScore == 150
                && afterRefresh > beforeRefresh
                && collected == 2
                && !p1.HasPowerUp(PowerType.NoClip)
                && expired == PowerType.NoClip;
        });

        Test("21. Hidden power-up is revealed when wall breaks and collected on step", () =>
        {
            BombermanCore game;
            Player p1;
            int attempts = 0;
            do
            {
                (game, p1, _) = CreateReadyGame();
                attempts++;
            } while (game.PowerUps.Count == 0 && attempts < 20);

            if (game.PowerUps.Count == 0) return false;

            var target = game.PowerUps[0];
            PowerUp? revealed = null;
            PowerUp? collected = null;
            game.PowerUpRevealed += p => revealed = p;
            game.PowerUpCollected += (_, p, _, _) => collected = p;

            int bx = target.X;
            int by = target.Y;
            (int dx, int dy)[] dirs = { (1, 0), (-1, 0), (0, 1), (0, -1) };
            foreach (var (dx, dy) in dirs)
            {
                if (game.GameGrid.GetTile(target.X + dx, target.Y + dy) != TileType.SolidWall)
                {
                    bx = target.X + dx;
                    by = target.Y + dy;
                    break;
                }
            }

            game.GameGrid.SetTile(bx, by, TileType.Empty);
            var bomb = new Bomb(bx, by, p1, game);
            game.AddBomb(bomb);
            bomb.Explode();

            bool wasRevealed = !target.IsHidden && revealed == target;

            AdvanceTicks(game, BombermanCore.ExplosionTicks);

            var collector = new Player(bx, by, game);
            collector.Move(target.X - bx, target.Y - by);

            return wasRevealed && collected == target && collector.HasPowerUp(target.Type);
        });

        Test("22. Same seed generates identical walls and power-ups", () =>
        {
            var s1 = new MatchSettings { Seed = 12345, PowerUpsEnabled = true };
            var s2 = new MatchSettings { Seed = 12345, PowerUpsEnabled = true };
            var g1 = new BombermanCore(15, 13, s1);
            var g2 = new BombermanCore(15, 13, s2);
            g1.AddPlayer(new Player(1, 1, g1));
            g1.AddPlayer(new Player(13, 11, g1));
            g2.AddPlayer(new Player(1, 1, g2));
            g2.AddPlayer(new Player(13, 11, g2));
            g1.Start();
            g2.Start();

            for (int x = 0; x < g1.GameGrid.Width; x++)
            {
                for (int y = 0; y < g1.GameGrid.Height; y++)
                {
                    if (g1.GameGrid.GetTile(x, y) != g2.GameGrid.GetTile(x, y)) return false;
                }
            }

            if (g1.PowerUps.Count != g2.PowerUps.Count) return false;
            for (int i = 0; i < g1.PowerUps.Count; i++)
            {
                if (g1.PowerUps[i].X != g2.PowerUps[i].X
                    || g1.PowerUps[i].Y != g2.PowerUps[i].Y
                    || g1.PowerUps[i].Type != g2.PowerUps[i].Type) return false;
            }

            return g1.ActiveSeed == 12345 && g2.ActiveSeed == 12345;
        });

        Test("23. PowerUpsEnabled false spawns no power-ups", () =>
        {
            var settings = new MatchSettings { Seed = 42, PowerUpsEnabled = false };
            var game = new BombermanCore(15, 13, settings);
            game.AddPlayer(new Player(1, 1, game));
            game.AddPlayer(new Player(13, 11, game));
            game.Start();

            return game.PowerUps.Count == 0;
        });

        Test("24. Custom map loads tiles from CustomMapData", () =>
        {
            int w = 7, h = 5;
            var tiles = new TileType[w * h];
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    bool border = x == 0 || x == w - 1 || y == 0 || y == h - 1;
                    tiles[y * w + x] = border ? TileType.SolidWall : TileType.Empty;
                }
            }
            tiles[2 * w + 3] = TileType.DestructibleWall;

            var customMap = new CustomMapData("Arena", w, h, tiles);
            var settings = new MatchSettings { MapMode = MapMode.Custom, CustomMap = customMap, PowerUpsEnabled = false };
            var game = new BombermanCore(15, 13, settings);
            game.AddPlayer(new Player(1, 1, game));
            game.AddPlayer(new Player(5, 3, game));
            game.Start();

            return game.GameGrid.Width == w
                && game.GameGrid.Height == h
                && game.GameGrid.GetTile(3, 2) == TileType.DestructibleWall
                && game.GameGrid.GetTile(2, 2) == TileType.Empty;
        });

        Test("25. Explosion lingers for ExplosionTicks, kills player stepping in, and fires ExplosionEnded", () =>
        {
            var game = new BombermanCore();
            var p1 = new Player(1, 1, game);
            var p2 = new Player(1, 3, game);
            game.AddPlayer(p1);
            game.AddPlayer(p2);
            game.Start();
            ClearWalls(game);

            bool endedFired = false;
            game.ExplosionEnded += _ => endedFired = true;

            p1.Move(1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            var bomb = p1.PlaceBomb();
            p1.Move(-1, 0);
            AdvanceTicks(game, Player.BaseMovement);
            p1.Move(0, 1);

            bomb!.Explode();
            bool activeAfterDetonation = game.HasActiveExplosion(2, 1) && game.Explosions.Count == 1;

            AdvanceTicks(game, BombermanCore.ExplosionTicks - 1);
            bool stillActiveAtTick5 = game.HasActiveExplosion(2, 1) && !endedFired;

            game.Tick();
            bool clearedAtTick6 = !game.HasActiveExplosion(2, 1) && game.Explosions.Count == 0 && endedFired;

            var game2 = new BombermanCore();
            var a = new Player(1, 1, game2);
            var b = new Player(3, 2, game2);
            game2.AddPlayer(a);
            game2.AddPlayer(b);
            game2.Start();
            ClearWalls(game2);

            a.Move(1, 0);
            AdvanceTicks(game2, Player.BaseMovement);
            var bomb2 = a.PlaceBomb();
            a.Move(-1, 0);
            AdvanceTicks(game2, Player.BaseMovement);
            a.Move(0, 1);
            bomb2!.Explode();

            b.Move(0, -1);
            bool killedSteppingIntoFlame = !b.IsAlive && game2.State == GameState.GameOver;

            return activeAfterDetonation && stillActiveAtTick5 && clearedAtTick6 && killedSteppingIntoFlame;
        });

        Test("26. Pause freezes game, only pauser can resume, auto-resumes after 30s, and respects pause limit", () =>
        {
            var settings = new MatchSettings { MaxPausesPerPlayer = 1 };
            var game = new BombermanCore(15, 13, settings);
            var p1 = new Player(1, 1, game);
            var p2 = new Player(13, 11, game);
            game.AddPlayer(p1);
            game.AddPlayer(p2);
            game.Start();

            int ticksBefore = game.RemainingTicks;
            bool p1Paused = p1.RequestPause();
            bool isPaused = game.State == GameState.Paused && game.PausedBy == p1;

            AdvanceTicks(game, 10);
            bool matchTimeFrozen = game.RemainingTicks == ticksBefore;
            bool moveBlocked = !p1.Move(1, 0);
            bool p2CannotResume = !p2.RequestResume() && game.State == GameState.Paused;

            bool p1Resumed = p1.RequestResume();
            bool backToPlaying = game.State == GameState.Playing && game.PausedBy == null;
            bool p1BlockedSecondPause = !p1.RequestPause();

            bool p2Paused = p2.RequestPause();
            AdvanceTicks(game, BombermanCore.MaxPauseTicks);
            bool autoResumedAfter30s = game.State == GameState.Playing && game.PausedBy == null;

            return p1Paused && isPaused && matchTimeFrozen && moveBlocked
                && p2CannotResume && p1Resumed && backToPlaying
                && p1BlockedSecondPause && p2Paused && autoResumedAfter30s;
        });

        Console.WriteLine($"\n{passed} passed, {failed} failed.");
        return failed == 0 ? 0 : 1;
    }
}