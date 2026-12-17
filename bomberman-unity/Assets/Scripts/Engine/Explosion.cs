#nullable enable

using System.Collections.Generic;

namespace Bomberman.Engine
{
    public class Explosion
    {
        public Player Owner { get; }
        public IReadOnlyList<(int x, int y)> Cells { get; }
        public int RemainingTicks { get; private set; }
        public bool IsExpired => RemainingTicks <= 0;

        public Explosion(Player owner, IReadOnlyList<(int x, int y)> cells, int durationTicks)
        {
            Owner = owner;
            Cells = cells;
            RemainingTicks = durationTicks;
        }

        public void Tick()
        {
            if (RemainingTicks > 0) RemainingTicks--;
        }

        public bool Contains(int x, int y)
        {
            for (int i = 0; i < Cells.Count; i++)
            {
                if (Cells[i].x == x && Cells[i].y == y) return true;
            }
            return false;
        }
    }
}
