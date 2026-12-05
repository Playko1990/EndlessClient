using System;

namespace EOLib.Domain.Character
{
    public sealed class SkillTreeBonuses
    {
        public double CritChancePercent { get; }
        public double CritDamagePercent { get; }
        public double MoveSpeedPercent { get; }
        public double AttackSpeedPercent { get; }
        public double GoldDropPercent { get; }
        public double ExpGainPercent { get; }
        public double LuckPercent { get; }
        public double MaxHpPercent { get; }
        public double HeavyDamagePercent { get; }
        public double MaxTpPercent { get; }
        public double SpellAttackPercent { get; }
        public int PetDamage { get; }
        public int PetHeal { get; }
        public double InstanceKillPercent { get; }
        public double SpellPowerPercent { get; }
        public int SpellHeal { get; }

        public SkillTreeBonuses(
            double critChancePercent,
            double critDamagePercent,
            double moveSpeedPercent,
            double attackSpeedPercent,
            double goldDropPercent,
            double expGainPercent,
            double luckPercent,
            double maxHpPercent,
            double heavyDamagePercent,
            double maxTpPercent,
            double spellAttackPercent,
            int petDamage,
            int petHeal,
            double instanceKillPercent,
            double spellPowerPercent,
            int spellHeal)
        {
            CritChancePercent = critChancePercent;
            CritDamagePercent = critDamagePercent;
            MoveSpeedPercent = moveSpeedPercent;
            AttackSpeedPercent = attackSpeedPercent;
            GoldDropPercent = goldDropPercent;
            ExpGainPercent = expGainPercent;
            LuckPercent = luckPercent;
            MaxHpPercent = maxHpPercent;
            HeavyDamagePercent = heavyDamagePercent;
            MaxTpPercent = maxTpPercent;
            SpellAttackPercent = spellAttackPercent;
            PetDamage = petDamage;
            PetHeal = petHeal;
            InstanceKillPercent = instanceKillPercent;
            SpellPowerPercent = spellPowerPercent;
            SpellHeal = spellHeal;
        }

        public static SkillTreeBonuses FromRanks(Func<SkillTreeStat, int> getRank)
        {
            return new SkillTreeBonuses(
                critChancePercent: RankBonus(getRank, SkillTreeStat.CritChance, SkillTreeFormulas.CritChancePercentPerRank, SkillTreeFormulas.CritChanceCapPercent),
                critDamagePercent: RankBonus(getRank, SkillTreeStat.CritDamage, SkillTreeFormulas.CritDamagePercentPerRank, SkillTreeFormulas.CritDamageCapPercent),
                moveSpeedPercent: RankBonus(getRank, SkillTreeStat.MoveSpeed, SkillTreeFormulas.MoveSpeedPercentPerRank, SkillTreeFormulas.MoveSpeedCapPercent),
                attackSpeedPercent: RankBonus(getRank, SkillTreeStat.AttackSpeed, SkillTreeFormulas.AttackSpeedPercentPerRank, SkillTreeFormulas.AttackSpeedCapPercent),
                goldDropPercent: RankBonus(getRank, SkillTreeStat.GoldDrop, SkillTreeFormulas.GoldDropPercentPerRank, SkillTreeFormulas.GoldDropCapPercent),
                expGainPercent: RankBonus(getRank, SkillTreeStat.ExpGain, SkillTreeFormulas.ExpGainPercentPerRank, SkillTreeFormulas.ExpGainCapPercent),
                luckPercent: RankBonus(getRank, SkillTreeStat.Luck, SkillTreeFormulas.LuckPercentPerRank, SkillTreeFormulas.LuckCapPercent),
                maxHpPercent: RankBonus(getRank, SkillTreeStat.MaxHP, SkillTreeFormulas.MaxHpPercentPerRank, SkillTreeFormulas.MaxHpCapPercent),
                heavyDamagePercent: RankBonus(getRank, SkillTreeStat.HeavyDamage, SkillTreeFormulas.HeavyDamagePercentPerRank, SkillTreeFormulas.HeavyDamageCapPercent),
                maxTpPercent: getRank(SkillTreeStat.MaxTP) * SkillTreeFormulas.MaxTpPercentPerRank,
                spellAttackPercent: RankBonus(getRank, SkillTreeStat.SpellAttack, SkillTreeFormulas.SpellAttackPercentPerRank, SkillTreeFormulas.SpellAttackCapPercent),
                petDamage: getRank(SkillTreeStat.PetDamage) * SkillTreeFormulas.PetDamagePerRank,
                petHeal: getRank(SkillTreeStat.PetHeal) * SkillTreeFormulas.PetHealPerRank,
                instanceKillPercent: RankBonus(getRank, SkillTreeStat.InstanceKill, SkillTreeFormulas.InstanceKillPercentPerRank, SkillTreeFormulas.InstanceKillCapPercent),
                spellPowerPercent: getRank(SkillTreeStat.SpellPower) * SkillTreeFormulas.SpellPowerPercentPerRank,
                spellHeal: getRank(SkillTreeStat.SpellHeal) * SkillTreeFormulas.SpellHealPerRank);
        }

        private static double RankBonus(Func<SkillTreeStat, int> getRank, SkillTreeStat stat, double perRank, double cap) =>
            Math.Min(cap, getRank(stat) * perRank);
    }

    public static class SkillTreeFormulas
    {
        // Every skill uses 0/100 points. Per-point rates keep the previous maxed effect at 100.

        // Crit Chance: was 0/40 at +0.5%/pt (20% max) → +0.2%/pt
        public const double CritChancePercentPerRank = 0.2;
        public const double CritChanceCapPercent = 20;
        public const int CritChanceMaxRank = 100;

        // Crit Damage: was 0/50 at +0.5%/pt (25% max) → +0.25%/pt
        public const double CritDamagePercentPerRank = 0.25;
        public const double CritDamageCapPercent = 25;
        public const int CritDamageMaxRank = 100;

        // Move / Atk Speed: already 0/100 at +1%/pt
        public const double MoveSpeedPercentPerRank = 1;
        public const double MoveSpeedCapPercent = 100;
        public const int MoveSpeedMaxRank = 100;

        public const double AttackSpeedPercentPerRank = 1;
        public const double AttackSpeedCapPercent = 100;
        public const int AttackSpeedMaxRank = 100;

        // Gold Drop: already 0/100 at +0.5%/pt (50% max)
        public const double GoldDropPercentPerRank = 0.5;
        public const double GoldDropCapPercent = 50;
        public const int GoldDropMaxRank = 100;

        // Exp Gain: was 0/70 at +0.5%/pt (35% max) → +0.35%/pt
        public const double ExpGainPercentPerRank = 0.35;
        public const double ExpGainCapPercent = 35;
        public const int ExpGainMaxRank = 100;

        // Luck: was 0/200 at +0.1%/pt (20% max) → +0.2%/pt
        public const double LuckPercentPerRank = 0.2;
        public const double LuckCapPercent = 20;
        public const int LuckMaxRank = 100;

        // Max HP: already 0/100 at +0.3%/pt (30% max)
        public const double MaxHpPercentPerRank = 0.3;
        public const double MaxHpCapPercent = 30;
        public const int MaxHpMaxRank = 100;

        // Heavy Damage: was 0/40 at +0.5%/pt (20% max) → +0.2%/pt
        public const double HeavyDamagePercentPerRank = 0.2;
        public const double HeavyDamageCapPercent = 20;
        public const int HeavyDamageMaxRank = 100;

        // Max TP: already 0/100 at +1%/pt
        public const double MaxTpPercentPerRank = 1;
        public const int MaxTpMaxRank = 100;

        // Spell Atk: melee chance to cast a random learned attack spell.
        // Was 0/40 at +0.5%/pt (20% max) → +0.2%/pt on 0/100.
        public const double SpellAttackPercentPerRank = 0.2;
        public const double SpellAttackCapPercent = 20;
        public const int SpellAttackMaxRank = 100;

        // Pet Damage / Heal: already 0/100 at +1 flat/pt
        public const int PetDamagePerRank = 1;
        public const int PetDamageMaxRank = 100;
        public const int PetHealPerRank = 1;
        public const int PetHealMaxRank = 100;

        // Instance Kill: +0.025%/pt (2.5% max at 100).
        public const double InstanceKillPercentPerRank = 0.025;
        public const double InstanceKillCapPercent = 2.5;
        public const int InstanceKillMaxRank = 100;

        // Spell Damage: already 0/100 at +1%/pt
        public const double SpellPowerPercentPerRank = 1;
        public const int SpellPowerMaxRank = 100;

        // Spell Heal: already 0/100 at +2 flat/pt
        public const int SpellHealPerRank = 2;
        public const int SpellHealMaxRank = 100;

        public const int DefaultMaxRank = 100;

        public static int GetMaxRank(SkillTreeStat stat) => DefaultMaxRank;
    }
}
