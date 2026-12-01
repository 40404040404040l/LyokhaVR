using System;

namespace LyokhaVR
{
    /// <summary>Independent weighted rolls: no distance tiers or guaranteed equal-value sessions.</summary>
    public static class ContainerLoot
    {
        public static ItemKind RollKind(Random random)
        {
            int roll = random.Next(1000);
            return roll < 400 ? ItemKind.Bottle : roll < 500 ? ItemKind.PlasticBottle :
                roll < 700 ? ItemKind.Can : roll < 800 ? ItemKind.AluminumCan :
                roll < 840 ? ItemKind.EnergyCan : roll < 890 ? ItemKind.Scrap :
                roll < 940 ? ItemKind.Battery : roll < 970 ? ItemKind.LargeScrap : roll < 990 ? ItemKind.Wallet :
                roll < 995 ? ItemKind.Phone : ItemKind.PhoneBox;
        }

        public static ItemKind[] RollBatch(Random random)
        {
            var batch = new ItemKind[random.Next(5, 8)];
            for (int i = 0; i < batch.Length; i++) batch[i] = RollKind(random);
            return batch;
        }
    }

    public sealed class ContainerRefillClock
    {
        public double Delay { get; }
        public double Remaining { get; private set; }
        public bool Waiting { get; private set; }
        public ContainerRefillClock(double delay = 60)
        {
            if (double.IsNaN(delay) || double.IsInfinity(delay) || delay <= 0)
                throw new ArgumentOutOfRangeException(nameof(delay));
            Delay = delay; Remaining = delay;
        }
        public bool Tick(double seconds, bool hasUsefulFinds)
        {
            if (hasUsefulFinds) { Waiting = false; Remaining = Delay; return false; }
            if (!Waiting) { Waiting = true; Remaining = Delay; return false; }
            if (!double.IsNaN(seconds) && !double.IsInfinity(seconds) && seconds > 0)
                Remaining = Math.Max(0, Remaining - seconds);
            return Remaining <= 0;
        }
        public void Reset() { Waiting = false; Remaining = Delay; }
    }
}
