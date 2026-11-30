using AutomaticTypeMapper;
using EOLib.Domain.Character;
using EOLib.IO;
using EOLib.IO.Extensions;
using EOLib.IO.Pub;
using EOLib.IO.Repositories;

namespace EOLib.Domain.Item
{
    [AutoMappedType]
    public class ItemEquipValidator : IItemEquipValidator
    {
        private readonly IECFFileProvider _ecfFileProvider;
        private readonly IPaperdollProvider _paperdollProvider;

        public ItemEquipValidator(IECFFileProvider ecfFileProvider,
                                  IPaperdollProvider paperdollProvider)
        {
            _ecfFileProvider = ecfFileProvider;
            _paperdollProvider = paperdollProvider;
        }

        public (ItemEquipResult, string, bool) ValidateItemEquip(Character.Character c, EIFRecord itemData)
        {
            if (!_paperdollProvider.VisibleCharacterPaperdolls.ContainsKey(c.ID))
            {
                // emulate client login bug: when the paperdoll doesn't exist, show an "already equipped" message
                // see: https://eoserv.net/bugs/view_bug/441
                return (ItemEquipResult.AlreadyEquipped, string.Empty, false);
            }

            var paperdoll = _paperdollProvider.VisibleCharacterPaperdolls[c.ID].Paperdoll;
            var equipLocation = itemData.GetEquipLocation();

            var isAlternateEquipLocation = false;

            switch (itemData.Type)
            {
                case ItemType.Armlet:
                case ItemType.Bracer:
                case ItemType.Ring:
                    if (paperdoll[equipLocation] != 0)
                    {
                        isAlternateEquipLocation = true;
                        if (paperdoll[equipLocation + 1] != 0)
                            return (ItemEquipResult.AlreadyEquipped, string.Empty, false);
                    }
                    break;
                case ItemType.Armor:
                    if (c.RenderProperties.Gender != itemData.Gender)
                        return (ItemEquipResult.WrongGender, string.Empty, false);
                    break;
            }

            var reqs = new[]
            {
                itemData.StrReq, itemData.IntReq, itemData.WisReq,
                itemData.AgiReq, itemData.ConReq, itemData.ChaReq
            };
            var reqNames = new[] { "STR", "INT", "WIS", "AGI", "CON", "CHA" };
            var statKeys = new[]
            {
                CharacterStat.Strength, CharacterStat.Intelligence, CharacterStat.Wisdom,
                CharacterStat.Agility, CharacterStat.Constitution, CharacterStat.Charisma
            };
            for (var i = 0; i < reqs.Length; i++)
            {
                if (reqs[i] > c.Stats[statKeys[i]])
                    return (ItemEquipResult.StatRequirementNotMet, $" {reqs[i]} {reqNames[i]}", isAlternateEquipLocation);
            }


            if (itemData.ClassReq > 0 && itemData.ClassReq != c.ClassID)
            {
                return (ItemEquipResult.ClassRequirementNotMet, _ecfFileProvider.ECFFile[itemData.ClassReq].Name, isAlternateEquipLocation);
            }

            if (paperdoll[equipLocation] != 0 && !isAlternateEquipLocation)
            {
                return (ItemEquipResult.AlreadyEquipped, string.Empty, isAlternateEquipLocation);
            }

            return (ItemEquipResult.Ok, string.Empty, isAlternateEquipLocation);
        }
    }

    public interface IItemEquipValidator
    {
        (ItemEquipResult Result, string Detail, bool IsAlternateEquipLocation) ValidateItemEquip(Character.Character mainCharacter, EIFRecord itemData);
    }
}
