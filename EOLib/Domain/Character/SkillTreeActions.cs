using System;
using System.Collections.Generic;
using System.Linq;
using AutomaticTypeMapper;
using EOLib.Config;
using EOLib.Domain.Chat;
using EOLib.Domain.Item;
using EOLib.Domain.Login;
using EOLib.Shared;

namespace EOLib.Domain.Character
{
    [AutoMappedType]
    public class SkillTreeActions : ISkillTreeActions
    {
        private const string PurchasedPrefix = "Purchased";

        private readonly ISkillTreeRepository _skillTreeRepository;
        private readonly ISkillTreeProvider _skillTreeProvider;
        private readonly ICharacterProvider _characterProvider;
        private readonly ICharacterRepository _characterRepository;
        private readonly IPlayerInfoProvider _playerInfoProvider;
        private readonly IConfigurationProvider _configurationProvider;
        private readonly ISkillTreeLockConfig _lockConfig;
        private readonly ICharacterInventoryProvider _inventoryProvider;
        private readonly IItemActions _itemActions;
        private readonly IChatActions _chatActions;

        public SkillTreeActions(ISkillTreeRepository skillTreeRepository,
                                ISkillTreeProvider skillTreeProvider,
                                ICharacterProvider characterProvider,
                                ICharacterRepository characterRepository,
                                IPlayerInfoProvider playerInfoProvider,
                                IConfigurationProvider configurationProvider,
                                ISkillTreeLockConfig lockConfig,
                                ICharacterInventoryProvider inventoryProvider,
                                IItemActions itemActions,
                                IChatActions chatActions)
        {
            _skillTreeRepository = skillTreeRepository;
            _skillTreeProvider = skillTreeProvider;
            _characterProvider = characterProvider;
            _characterRepository = characterRepository;
            _playerInfoProvider = playerInfoProvider;
            _configurationProvider = configurationProvider;
            _lockConfig = lockConfig;
            _inventoryProvider = inventoryProvider;
            _itemActions = itemActions;
            _chatActions = chatActions;
        }

        public void EnsureLoaded()
        {
            var key = CurrentKey();
            if (string.IsNullOrEmpty(key) || _skillTreeRepository.LoadedKey == key)
                return;

            Load(key);
        }

        public int GetAvailablePoints()
        {
            EnsureLoaded();
            // SkillPoints is remaining unspent. Server #skill sync consumes from the same pool.
            return Math.Max(0, _characterProvider.MainCharacter.Stats[CharacterStat.SkillPoints]);
        }

        public bool IsSkillLocked(SkillTreeStat stat)
        {
            EnsureLoaded();
            if (!_lockConfig.Enabled)
                return false;

            return !_skillTreeProvider.IsPurchased(stat);
        }

        public int GetUnlockGoldCost(SkillTreeStat stat) => _lockConfig.GetGoldCost(stat);

        public bool TryPurchaseSkill(SkillTreeStat stat)
        {
            EnsureLoaded();

            if (!_lockConfig.Enabled || _skillTreeProvider.IsPurchased(stat))
                return true;

            var cost = _lockConfig.GetGoldCost(stat);
            var gold = _inventoryProvider.ItemInventory.FirstOrDefault(x => x.ItemID == 1);
            var have = gold?.Amount ?? 0;
            if (have < cost)
                return false;

            if (cost > 0)
                _itemActions.JunkItem(1, cost);

            _skillTreeRepository.SetPurchased(stat, true);
            Save();
            return true;
        }

        public bool TrySpendPoint(SkillTreeStat stat)
        {
            EnsureLoaded();

            if (IsSkillLocked(stat))
                return false;

            if (GetAvailablePoints() <= 0)
                return false;

            var currentRank = _skillTreeProvider.GetRank(stat);
            if (currentRank >= SkillTreeFormulas.GetMaxRank(stat))
                return false;

            _skillTreeRepository.SetRank(stat, currentRank + 1);
            Save();
            SyncRankToServer(stat);
            // Optimistic local decrement so the HUD updates before STATSKILL_ACCEPT arrives.
            // Server refresh (when present) overwrites with the authoritative remaining value.
            var character = _characterRepository.MainCharacter;
            if (character != null)
            {
                var remaining = Math.Max(0, character.Stats[CharacterStat.SkillPoints] - 1);
                _characterRepository.MainCharacter = character.WithStats(
                    character.Stats.WithNewStat(CharacterStat.SkillPoints, remaining));
            }
            return true;
        }

        public void Save()
        {
            var key = _skillTreeRepository.LoadedKey ?? CurrentKey();
            if (string.IsNullOrEmpty(key))
                return;

            var file = new IniReader(Constants.SkillTreeFile);
            file.Load();

            if (!file.Sections.ContainsKey(key))
                file.Sections[key] = new SortedList<string, string>();

            var section = file.Sections[key];
            foreach (SkillTreeStat skillStat in Enum.GetValues(typeof(SkillTreeStat)))
            {
                section[skillStat.ToString()] = _skillTreeProvider.GetRank(skillStat).ToString();
                section[PurchasedKey(skillStat)] = _skillTreeProvider.IsPurchased(skillStat) ? "1" : "0";
            }

            file.Save();
            _skillTreeRepository.LoadedKey = key;
        }

        public void ClearForCharacter(Character character)
        {
            if (character == null)
                return;

            var host = _configurationProvider.Host;
            var account = _playerInfoProvider.LoggedInAccountName;
            if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(account))
                return;

            var keysToRemove = new List<string>
            {
                BuildKey(host, account, character.ID)
            };

            // Legacy key used character name; remove so a remade same-name char cannot inherit ranks.
            if (!string.IsNullOrEmpty(character.Name))
                keysToRemove.Add($"{host}:{account}:{character.Name}");

            var file = new IniReader(Constants.SkillTreeFile);
            if (!file.Load())
            {
                ResetIfLoaded(keysToRemove);
                return;
            }

            var removed = false;
            foreach (var key in keysToRemove)
            {
                if (file.Sections.Remove(key))
                    removed = true;
            }

            if (removed)
                file.Save();

            ResetIfLoaded(keysToRemove);
        }

        private void Load(string key)
        {
            _skillTreeRepository.ClearRanks();
            _skillTreeRepository.ClearPurchases();
            _skillTreeRepository.LoadedKey = key;

            var file = new IniReader(Constants.SkillTreeFile);
            if (!file.Load() || !file.Sections.ContainsKey(key))
                return;

            var section = file.Sections[key];
            foreach (SkillTreeStat skillStat in Enum.GetValues(typeof(SkillTreeStat)))
            {
                if (section.TryGetValue(skillStat.ToString(), out var value) &&
                    int.TryParse(value, out var rank) &&
                    rank > 0)
                {
                    _skillTreeRepository.SetRank(
                        skillStat,
                        Math.Min(rank, SkillTreeFormulas.GetMaxRank(skillStat)));
                }

                if (section.TryGetValue(PurchasedKey(skillStat), out var purchasedRaw) &&
                    (purchasedRaw == "1" ||
                     string.Equals(purchasedRaw, "true", StringComparison.OrdinalIgnoreCase)))
                {
                    _skillTreeRepository.SetPurchased(skillStat, true);
                }
                else if (_skillTreeProvider.GetRank(skillStat) > 0)
                {
                    // Already invested ranks imply the skill was unlocked before gold-locks existed.
                    _skillTreeRepository.SetPurchased(skillStat, true);
                }
            }

            ReconcileWithServerPoints();
        }

        /// <summary>
        /// Wipe remake leftovers only. Do NOT use remaining skill points in the ceiling:
        /// spending lowers remaining while TotalSpent rises, so level+remaining falsely wiped
        /// ranks around the halfway mark (~30 with a typical admin starter pack).
        /// ClearForCharacter already clears ini on character delete; this only catches stale
        /// ranks that no character of this level could ever have spent.
        /// </summary>
        private void ReconcileWithServerPoints()
        {
            var character = _characterProvider.MainCharacter;
            if (character == null)
                return;

            var level = Math.Max(0, character.Stats[CharacterStat.Level]);
            // Generous lifetime ceiling: enough for a full 0/100 tree several times over
            // once leveled, and at least 100 for admin-granted starter packs on low levels.
            var maxEarnable = Math.Max(100, level * SkillTreeFormulas.DefaultMaxRank);
            if (_skillTreeProvider.TotalSpent <= maxEarnable)
                return;

            _skillTreeRepository.ClearRanks();
            Save();
        }

        /// <summary>
        /// Pathways applies combat skills (including Instance Kill) from server ranks.
        /// Mirror each spent point with #skill so the live server matches the HUD.
        /// </summary>
        private void SyncRankToServer(SkillTreeStat stat)
        {
            var node = GetServerSkillCommand(stat);
            if (string.IsNullOrEmpty(node))
                return;

            try
            {
                _chatActions.SendChatToServer($"#skill {node} 1", string.Empty, ChatType.Command);
            }
            catch
            {
                // Spending still succeeds locally; server sync is best-effort for combat effects.
            }
        }

        private static string GetServerSkillCommand(SkillTreeStat stat) => stat switch
        {
            SkillTreeStat.CritChance => "crit",
            SkillTreeStat.CritDamage => "critdamage",
            SkillTreeStat.MoveSpeed => "speed",
            SkillTreeStat.AttackSpeed => "attack",
            SkillTreeStat.GoldDrop => "gold",
            SkillTreeStat.ExpGain => "exp",
            SkillTreeStat.Luck => "luck",
            SkillTreeStat.MaxHP => "hp",
            SkillTreeStat.HeavyDamage => "heavy",
            SkillTreeStat.MaxTP => "tp",
            SkillTreeStat.SpellAttack => "spell",
            SkillTreeStat.PetDamage => "petdamage",
            SkillTreeStat.PetHeal => "petheal",
            SkillTreeStat.InstanceKill => "instance",
            SkillTreeStat.SpellPower => "spelldmg",
            SkillTreeStat.SpellHeal => "spellheal",
            _ => null
        };

        private static string PurchasedKey(SkillTreeStat stat) => PurchasedPrefix + stat;

        private string CurrentKey()
        {
            var host = _configurationProvider.Host;
            var account = _playerInfoProvider.LoggedInAccountName;
            var character = _characterProvider.MainCharacter;

            if (string.IsNullOrEmpty(host) ||
                string.IsNullOrEmpty(account) ||
                character == null ||
                character.ID <= 0)
            {
                return null;
            }

            return BuildKey(host, account, character.ID);
        }

        private static string BuildKey(string host, string account, int characterId) =>
            $"{host}:{account}:{characterId}";

        private void ResetIfLoaded(IEnumerable<string> keys)
        {
            var loaded = _skillTreeRepository.LoadedKey;
            if (string.IsNullOrEmpty(loaded))
                return;

            foreach (var key in keys)
            {
                if (string.Equals(loaded, key, StringComparison.Ordinal))
                {
                    _skillTreeRepository.ResetState();
                    return;
                }
            }
        }
    }

    public interface ISkillTreeActions
    {
        void EnsureLoaded();

        int GetAvailablePoints();

        bool IsSkillLocked(SkillTreeStat stat);

        int GetUnlockGoldCost(SkillTreeStat stat);

        bool TryPurchaseSkill(SkillTreeStat stat);

        bool TrySpendPoint(SkillTreeStat stat);

        void Save();

        void ClearForCharacter(Character character);
    }
}
