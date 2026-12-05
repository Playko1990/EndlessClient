using System;
using System.Collections.Generic;
using System.Linq;
using AutomaticTypeMapper;

namespace EOLib.Domain.Character
{
    public interface ISkillTreeRepository : IResettable
    {
        string LoadedKey { get; set; }

        IReadOnlyDictionary<SkillTreeStat, int> Ranks { get; }

        IReadOnlyCollection<SkillTreeStat> PurchasedSkills { get; }

        void SetRank(SkillTreeStat stat, int rank);

        void SetPurchased(SkillTreeStat stat, bool purchased);

        bool IsPurchased(SkillTreeStat stat);

        void ClearRanks();

        void ClearPurchases();
    }

    public interface ISkillTreeProvider
    {
        string LoadedKey { get; }

        int GetRank(SkillTreeStat stat);

        int TotalSpent { get; }

        int GetAvailablePoints(int serverSkillPoints);

        bool IsPurchased(SkillTreeStat stat);

        SkillTreeBonuses GetBonuses();
    }

    [AutoMappedType(IsSingleton = true)]
    public class SkillTreeRepository : ISkillTreeRepository, ISkillTreeProvider
    {
        private readonly Dictionary<SkillTreeStat, int> _ranks;
        private readonly HashSet<SkillTreeStat> _purchased;

        public string LoadedKey { get; set; }

        public IReadOnlyDictionary<SkillTreeStat, int> Ranks => _ranks;

        public IReadOnlyCollection<SkillTreeStat> PurchasedSkills => _purchased;

        public int TotalSpent => _ranks.Values.Sum();

        public SkillTreeRepository()
        {
            _ranks = CreateEmptyRanks();
            _purchased = new HashSet<SkillTreeStat>();
            ResetState();
        }

        public int GetRank(SkillTreeStat stat) =>
            _ranks.TryGetValue(stat, out var rank) ? rank : 0;

        public int GetAvailablePoints(int serverSkillPoints) =>
            Math.Max(0, serverSkillPoints - TotalSpent);

        public bool IsPurchased(SkillTreeStat stat) => _purchased.Contains(stat);

        public SkillTreeBonuses GetBonuses() => SkillTreeBonuses.FromRanks(GetRank);

        public void SetRank(SkillTreeStat stat, int rank)
        {
            if (rank < 0)
                throw new ArgumentOutOfRangeException(nameof(rank));

            _ranks[stat] = rank;
        }

        public void SetPurchased(SkillTreeStat stat, bool purchased)
        {
            if (purchased)
                _purchased.Add(stat);
            else
                _purchased.Remove(stat);
        }

        public void ClearRanks()
        {
            foreach (var key in _ranks.Keys.ToList())
                _ranks[key] = 0;
        }

        public void ClearPurchases() => _purchased.Clear();

        public void ResetState()
        {
            LoadedKey = null;
            ClearRanks();
            ClearPurchases();
        }

        private static Dictionary<SkillTreeStat, int> CreateEmptyRanks()
        {
            var ranks = new Dictionary<SkillTreeStat, int>();
            foreach (SkillTreeStat stat in Enum.GetValues(typeof(SkillTreeStat)))
                ranks[stat] = 0;
            return ranks;
        }
    }
}
