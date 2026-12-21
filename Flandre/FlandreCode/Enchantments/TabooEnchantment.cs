using Flandre.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Enchantments;

/// <summary>
///     附魔：禁忌 — 在 X 场战斗后从你的牌组中移除（默认 5 场）。
/// </summary>
[RegisterEnchantment]
public sealed class TabooEnchantment : ModEnchantmentTemplate
{
    public override EnchantmentAssetProfile AssetProfile => new(
        IconPath: $"{Entry.ResPath}/images/enchantments/{GetType().Name}.png");

    public override bool ShowAmount => true;

    public override bool HasExtraCardText => true;

    public override bool CanEnchantCardType(CardType cardType) =>
        cardType is CardType.Attack or CardType.Skill or CardType.Power;

    public override async Task AfterCombatEnd(CombatRoom _)
    {
        if (!HasCard)
            return;

        var card = Card;
        if (card.Pile?.Type != PileType.Deck)
            return;

        Amount--;
        if (Amount > 0 || card.Pile?.Type != PileType.Deck)
            return;

        var owner = card.Owner;
        await CardPileCmd.RemoveFromDeck(card);
        await FlandreTabooRules.NotifyCardRemovedAsync(owner, card);
    }
}
