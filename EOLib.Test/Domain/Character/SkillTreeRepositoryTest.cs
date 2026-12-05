using EOLib.Domain.Character;
using NUnit.Framework;

namespace EOLib.Test.Domain.Character
{
    [TestFixture]
    public class SkillTreeRepositoryTest
    {
        private SkillTreeRepository _repository;

        [SetUp]
        public void SetUp()
        {
            _repository = new SkillTreeRepository();
        }

        [Test]
        public void AvailablePointsSubtractSpentRanks()
        {
            _repository.SetRank(SkillTreeStat.CritChance, 2);
            _repository.SetRank(SkillTreeStat.MaxHP, 3);

            Assert.That(_repository.TotalSpent, Is.EqualTo(5));
            Assert.That(_repository.GetAvailablePoints(8), Is.EqualTo(3));
            Assert.That(_repository.GetAvailablePoints(2), Is.EqualTo(0));
        }

        [Test]
        public void BonusesScaleWithRanks()
        {
            _repository.SetRank(SkillTreeStat.CritChance, 5);      // 5 * 0.2 = 1
            _repository.SetRank(SkillTreeStat.CritDamage, 2);      // 2 * 0.25 = 0.5
            _repository.SetRank(SkillTreeStat.MoveSpeed, 4);
            _repository.SetRank(SkillTreeStat.AttackSpeed, 3);
            _repository.SetRank(SkillTreeStat.GoldDrop, 5);        // 5 * 0.5 = 2.5
            _repository.SetRank(SkillTreeStat.ExpGain, 2);         // 2 * 0.35 ≈ 0.7? wait old test expected 1 at rank 2 with 0.5
            // Keep meaningful checks against new rates:
            _repository.SetRank(SkillTreeStat.Luck, 7);            // 7 * 0.2 = 1.4
            _repository.SetRank(SkillTreeStat.MaxHP, 6);           // 6 * 0.3 = 1.8
            _repository.SetRank(SkillTreeStat.HeavyDamage, 5);     // 5 * 0.2 = 1
            _repository.SetRank(SkillTreeStat.MaxTP, 3);
            _repository.SetRank(SkillTreeStat.SpellAttack, 10);    // 10 * 0.05 = 0.5
            _repository.SetRank(SkillTreeStat.PetDamage, 5);
            _repository.SetRank(SkillTreeStat.PetHeal, 6);
            _repository.SetRank(SkillTreeStat.InstanceKill, 4);    // 4 * 0.025 = 0.1
            _repository.SetRank(SkillTreeStat.SpellPower, 3);
            _repository.SetRank(SkillTreeStat.SpellHeal, 4);

            var bonuses = _repository.GetBonuses();

            Assert.That(bonuses.CritChancePercent, Is.EqualTo(1));
            Assert.That(bonuses.CritDamagePercent, Is.EqualTo(0.5));
            Assert.That(bonuses.MoveSpeedPercent, Is.EqualTo(4));
            Assert.That(bonuses.AttackSpeedPercent, Is.EqualTo(3));
            Assert.That(bonuses.GoldDropPercent, Is.EqualTo(2.5));
            Assert.That(bonuses.ExpGainPercent, Is.EqualTo(0.7).Within(0.0001));
            Assert.That(bonuses.LuckPercent, Is.EqualTo(1.4).Within(0.0001));
            Assert.That(bonuses.MaxHpPercent, Is.EqualTo(1.8).Within(0.0001));
            Assert.That(bonuses.HeavyDamagePercent, Is.EqualTo(1));
            Assert.That(bonuses.MaxTpPercent, Is.EqualTo(3));
            Assert.That(bonuses.SpellAttackPercent, Is.EqualTo(0.5).Within(0.0001));
            Assert.That(bonuses.PetDamage, Is.EqualTo(5));
            Assert.That(bonuses.PetHeal, Is.EqualTo(6));
            Assert.That(bonuses.InstanceKillPercent, Is.EqualTo(0.1).Within(0.0001));
            Assert.That(bonuses.SpellPowerPercent, Is.EqualTo(3));
            Assert.That(bonuses.SpellHeal, Is.EqualTo(8));
        }

        [Test]
        public void MoveAndAttackSpeedCapAtDouble()
        {
            _repository.SetRank(SkillTreeStat.MoveSpeed, SkillTreeFormulas.MoveSpeedMaxRank);
            _repository.SetRank(SkillTreeStat.AttackSpeed, SkillTreeFormulas.AttackSpeedMaxRank);

            var bonuses = _repository.GetBonuses();
            Assert.That(bonuses.MoveSpeedPercent, Is.EqualTo(100));
            Assert.That(bonuses.AttackSpeedPercent, Is.EqualTo(100));
        }

        [Test]
        public void CritChanceCapsAtTwentyPercent()
        {
            _repository.SetRank(SkillTreeStat.CritChance, SkillTreeFormulas.CritChanceMaxRank);
            Assert.That(_repository.GetBonuses().CritChancePercent, Is.EqualTo(20));
        }

        [Test]
        public void MaxedEffectsMatchPreviousCaps()
        {
            _repository.SetRank(SkillTreeStat.CritDamage, 100);
            _repository.SetRank(SkillTreeStat.ExpGain, 100);
            _repository.SetRank(SkillTreeStat.Luck, 100);
            _repository.SetRank(SkillTreeStat.HeavyDamage, 100);
            _repository.SetRank(SkillTreeStat.SpellAttack, 100);
            _repository.SetRank(SkillTreeStat.InstanceKill, 100);

            var bonuses = _repository.GetBonuses();
            Assert.That(bonuses.CritDamagePercent, Is.EqualTo(25));
            Assert.That(bonuses.ExpGainPercent, Is.EqualTo(35));
            Assert.That(bonuses.LuckPercent, Is.EqualTo(20));
            Assert.That(bonuses.HeavyDamagePercent, Is.EqualTo(20));
            Assert.That(bonuses.SpellAttackPercent, Is.EqualTo(5));
            Assert.That(bonuses.InstanceKillPercent, Is.EqualTo(2.5).Within(0.0001));
        }

        [Test]
        public void ResetStateClearsRanksAndLoadedKey()
        {
            _repository.LoadedKey = "host:account:char";
            _repository.SetRank(SkillTreeStat.Luck, 4);

            _repository.ResetState();

            Assert.That(_repository.LoadedKey, Is.Null);
            Assert.That(_repository.TotalSpent, Is.EqualTo(0));
            Assert.That(_repository.GetRank(SkillTreeStat.Luck), Is.EqualTo(0));
        }

        [Test]
        public void MaxRanksAreOneHundredForEverySkill()
        {
            foreach (SkillTreeStat stat in System.Enum.GetValues(typeof(SkillTreeStat)))
                Assert.That(SkillTreeFormulas.GetMaxRank(stat), Is.EqualTo(100), stat.ToString());
        }
    }
}
