#nullable enable

using System;
using System.Collections.Generic;

namespace Bomberman.Engine
{
    public class Bomb
    {
        private readonly BombermanCore _game;

        public Player Owner { get; }
        public int X { get; }
        public int Y { get; }

        public int RemainingFuse { get; private set; }

        public bool HasExploded { get; private set; }

        public Bomb(int x, int y, Player owner, BombermanCore game)
        {
            X = x;
            Y = y;
            Owner = owner;
            _game = game;
            RemainingFuse = BombermanCore.FuseTicks;
        }

        public void Tick()
        {
            if (!HasExploded && RemainingFuse > 0) RemainingFuse--;
            if (RemainingFuse <= 0 && !HasExploded) Explode();
        }

        public void RequestRemote()
        {
            if (!Owner.HasPowerUp(PowerType.Remote)) return;
            if (HasExploded) return;

            RemainingFuse = 0;
        }

        public IReadOnlyList<(int x, int y)> Explode()
        {
            if (HasExploded) return Array.Empty<(int x, int y)>();
            HasExploded = true;

            var blastCells = new List<(int x, int y)> { (X, Y) };
            var chainedBombs = new List<Bomb>();
            (int dx, int dy)[] directions = { (0, -1), (0, 1), (-1, 0), (1, 0) };

            int range = Owner.HasPowerUp(PowerType.MoreRange) ? 25 : 5;

            foreach (var (dx, dy) in directions)
            {
                for (int i = 1; i <= range; i++)
                {
                    int tX = X + dx * i;
                    int tY = Y + dy * i;
                    var tile = _game.GameGrid.GetTile(tX, tY);

                    if (tile == TileType.SolidWall) break;

                    blastCells.Add((tX, tY));

                    if (_game.GameGrid.DestroyWall(tX, tY))
                    {
                        Owner.AddScore(100);
                        _game.NotifyBlockDestroyed(tX, tY);
                        break;
                    }

                    var otherBomb = _game.GetBomb(tX, tY);
                    if (otherBomb != null && !otherBomb.HasExploded) chainedBombs.Add(otherBomb);
                }
            }

            _game.NotifyBombExploded(this, blastCells);
            _game.ApplyExplosionDamage(Owner, blastCells);

            foreach (var chained in chainedBombs) chained.Explode();

            return blastCells;
        }
    }
}
