using System;
using System.Collections.Generic;
using AutomaticTypeMapper;
using EOLib.Config;
using EOLib.Shared;

namespace EOLib.Domain.Character
{
    public interface ISkillTreeLockConfig
    {
        bool Enabled { get; }

        int GetGoldCost(SkillTreeStat stat);

        void Reload();
    }

    [AutoMappedType(IsSingleton = true)]
    public class SkillTreeLockConfig : ISkillTreeLockConfig
    {
        private const string FeatureSection = "Feature";
        private const string CostsSection = "Costs";
        private const int DefaultCost = 1000;

        private readonly Dictionary<SkillTreeStat, int> _costs = new Dictionary<SkillTreeStat, int>();
        private bool _enabled;

        public bool Enabled
        {
            get
            {
                EnsureLoaded();
                return _enabled;
            }
        }

        public SkillTreeLockConfig()
        {
            Reload();
        }

        public int GetGoldCost(SkillTreeStat stat)
        {
            EnsureLoaded();
            return _costs.TryGetValue(stat, out var cost) ? Math.Max(0, cost) : DefaultCost;
        }

        public void Reload()
        {
            _enabled = false;
            _costs.Clear();
            foreach (SkillTreeStat stat in Enum.GetValues(typeof(SkillTreeStat)))
                _costs[stat] = DefaultCost;

            EnsureDefaultFileExists();

            var file = new IniReader(Constants.SkillTreeLocksFile);
            if (!file.Load())
                return;

            if (file.GetValue(FeatureSection, "Enabled", out bool enabled))
                _enabled = enabled;

            foreach (SkillTreeStat stat in Enum.GetValues(typeof(SkillTreeStat)))
            {
                if (file.GetValue(CostsSection, stat.ToString(), out string costRaw) &&
                    int.TryParse(costRaw, out var cost))
                {
                    _costs[stat] = Math.Max(0, cost);
                }
            }
        }

        private void EnsureLoaded()
        {
            // Singleton loads in ctor; Reload() can be called after Scott edits the ini.
        }

        private static void EnsureDefaultFileExists()
        {
            try
            {
                var path = Constants.SkillTreeLocksFile;
                var dir = System.IO.Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
                    System.IO.Directory.CreateDirectory(dir);

                if (System.IO.File.Exists(path))
                    return;

                System.IO.File.WriteAllText(path, DefaultFileContents);
            }
            catch
            {
                // Config is optional; missing file means feature stays off with defaults after Reload fails.
            }
        }

        private const string DefaultFileContents =
@"# Skill tree gold purchase lock
# Edit costs below. Set Enabled=false to disable locks and use the normal spend flow.

[Feature]
Enabled=true

[Costs]
CritChance=1000
CritDamage=1000
MoveSpeed=1000
AttackSpeed=1000
GoldDrop=1500
ExpGain=1500
Luck=2000
MaxHP=1000
HeavyDamage=1500
MaxTP=1000
SpellAttack=1500
PetDamage=1000
PetHeal=1000
InstanceKill=2500
SpellPower=1500
SpellHeal=1000
";
    }
}
