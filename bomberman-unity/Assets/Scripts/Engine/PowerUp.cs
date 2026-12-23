#nullable enable

namespace Bomberman.Engine
{
    public enum PowerType
    {
        MoreBomb,
        MoreRange,
        Speed,
        Remote,
        NoClip,
        BombNoClip,
        BlastNoClip,
        Invincible
    }

    public class PowerUp
    {
        public int X { get; }
        public int Y { get; }
        public PowerType Type { get; }
        public bool IsHidden { get; private set; }

        public int TotalTicks { get; }
        public int RemainingTicks { get; private set; }
        public float RemainingRatio => TotalTicks > 0 ? (float)RemainingTicks / TotalTicks : 0f;
        public bool IsExpired => RemainingTicks <= 0;

        public PowerUp(int x, int y, PowerType type, bool isHidden = true)
        {
            X = x;
            Y = y;
            Type = type;
            IsHidden = isHidden;
            TotalTicks = GetDuration(type) * BombermanCore.TicksPerSecond;
            RemainingTicks = TotalTicks;
        }

        public void Reveal() => IsHidden = false;

        public void Tick()
        {
            if (RemainingTicks > 0) RemainingTicks--;
        }

        public void Refresh()
        {
            RemainingTicks = TotalTicks;
        }

        public int GetDuration(PowerType type)
        {
            return type switch
            {
                PowerType.MoreBomb => 30,
                PowerType.MoreRange => 10,
                PowerType.Speed => 15,
                PowerType.Remote => 15,
                PowerType.NoClip => 10,
                PowerType.BombNoClip => 10,
                PowerType.BlastNoClip => 10,
                PowerType.Invincible => 10,
                _ => 0
            };
        }
    }
}
