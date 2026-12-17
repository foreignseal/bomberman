#nullable enable

using System.Collections.Generic;

namespace Bomberman.Engine
{
    public enum TileType
    {
        Empty,
        SolidWall,
        DestructibleWall
    }

    public class Grid
    {
        private readonly TileType[,] _tiles;

        public int Width { get; }
        public int Height { get; }

        public Grid(int w, int h)
        {
            Width = w;
            Height = h;
            _tiles = new TileType[w, h];

            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    if (x == 0 || x == w - 1 || y == 0 || y == h - 1)
                    {
                        _tiles[x, y] = TileType.SolidWall;
                    }
                    else if (x % 2 == 0 && y % 2 == 0)
                    {
                        _tiles[x, y] = TileType.SolidWall;
                    }
                    else
                    {
                        _tiles[x, y] = TileType.Empty;
                    }
                }
            }
        }

        public void LoadFromCustomMap(CustomMapData customMap)
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    _tiles[x, y] = customMap.GetTile(x, y);
                }
            }
        }

        public bool IsInside(int x, int y) =>
            x >= 0 && x < Width && y >= 0 && y < Height;

        public TileType GetTile(int x, int y) =>
            IsInside(x, y) ? _tiles[x, y] : TileType.SolidWall;

        public void SetTile(int x, int y, TileType tile)
        {
            if (IsInside(x, y)) _tiles[x, y] = tile;
        }

        public bool IsWalkable(int x, int y, bool canPassDestructibleWalls = false)
        {
            if (!IsInside(x, y)) return false;

            var tile = _tiles[x, y];
            return tile == TileType.Empty || (canPassDestructibleWalls && tile == TileType.DestructibleWall);
        }

        public bool HasBomb(int x, int y, List<Bomb> bombs)
        {
            if (!IsInside(x, y)) return false;
            foreach (var bomb in bombs)
            {
                if (bomb.X == x && bomb.Y == y) return true;
            }
            return false;
        }

        public bool DestroyWall(int x, int y)
        {
            if (!IsInside(x, y) || _tiles[x, y] != TileType.DestructibleWall) return false;

            _tiles[x, y] = TileType.Empty;
            return true;
        }

        public void PlaceDestructibleWall(int x, int y)
        {
            if (!IsInside(x, y) || _tiles[x, y] != TileType.Empty) return;
            _tiles[x, y] = TileType.DestructibleWall;
        }
    }
}