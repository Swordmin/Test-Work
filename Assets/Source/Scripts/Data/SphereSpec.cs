using System.Globalization;

namespace BallBlastClone
{
    public class SphereSpec
    {
        private readonly int _tier;
        private readonly float _hp;
        private readonly float _rewardMultiplier;
        private readonly bool _isBomb;
        private readonly bool _isBombItem;

        public SphereSpec(int tier, float hp, float rewardMultiplier = 1f, bool isBomb = false)
            : this(tier, hp, rewardMultiplier, isBomb, false)
        {
        }

        private SphereSpec(int tier, float hp, float rewardMultiplier, bool isBomb, bool isBombItem)
        {
            _tier = tier;
            _hp = hp;
            _rewardMultiplier = rewardMultiplier;
            _isBomb = isBomb;
            _isBombItem = isBombItem;
        }

        public int Tier => _tier;
        public float Hp => _hp;
        public float RewardMultiplier => _rewardMultiplier;
        public bool IsBomb => _isBomb;
        public bool IsBombItem => _isBombItem;

        public bool HasBonus => _rewardMultiplier > 1.001f;

        public string BonusText =>
            "x" + _rewardMultiplier.ToString("0.##", CultureInfo.InvariantCulture);

        public static SphereSpec BombItem() => new SphereSpec(-1, 0f, 1f, false, true);
    }
}
