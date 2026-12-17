#nullable enable

using System;

namespace Bomberman.Engine
{
    public enum MapMode
    {
        Classic,
        Custom
    }

    public class CustomMapData
    {
        public string Name { get; }
        public int Width { get; }
        public int Height { get; }
        public TileType[] Tiles { get; }

        public CustomMapData(string name, int width, int height, TileType[] tiles)
        {
            if (tiles.Length != width * height)
            {
                throw new ArgumentException("Tiles length must match width * height.");
            }

            Name = name;
            Width = width;
            Height = height;
            Tiles = tiles;
        }

        public TileType GetTile(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return TileType.SolidWall;
            return Tiles[y * Width + x];
        }
    }

    public class MatchSettings
    {
        public MapMode MapMode { get; set; } = MapMode.Classic;
        public int? Seed { get; set; }
        public bool PowerUpsEnabled { get; set; } = true;
        public int? MaxPausesPerPlayer { get; set; }
        public CustomMapData? CustomMap { get; set; }
    }
}
