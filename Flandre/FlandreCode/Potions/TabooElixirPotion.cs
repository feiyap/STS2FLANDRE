using System.Linq;
using Flandre.Cards;
using Flandre.Characters;
using Flandre.Enchantments;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Potions;

/// <summary>
///     禁忌魔药（稀有）：向牌库加入一张自己卡池的随机稀有牌，但使其获得「附魔：禁忌」。
/// </summary>
[RegisterPotion(typeof(FlandrePotionPool))]
public sealed class TabooElixirPotion : ModPotionTemplate
{
    public override PotionRarity Rarity => PotionRarity.Rare;

    public override PotionUsage Usage => PotionUsage.AnyTime;

    public override TargetType TargetType => TargetType.Self;

    public override PotionAssetProfile AssetProfile => new(
        ImagePath: $"{Entry.ResPath}/images/potions/{GetType().Name}.png",
        OutlinePath: $"{Entry.ResPath}/images/potions/{GetType().Name}_outline.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        HoverTipFactory.FromEnchantment<TabooEnchantment>(FlandreTabooRules.DefaultCombatsUntilRemoval);

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        var tabooEnchantment = ModelDb.Enchantment<TabooEnchantment>();
        var candidates = Owner.Character.CardPool
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(c => c.Rarity == CardRarity.Rare && tabooEnchantment.CanEnchant(c))
            .ToList();

        if (candidates.Count == 0)
            return;

        var picked = Owner.RunState.Rng.Niche.NextItem(candidates);
        if (picked == null)
            return;

        var card = Owner.RunState.CreateCard(picked, Owner);
        CardCmd.Enchant<TabooEnchantment>(card, FlandreTabooRules.DefaultCombatsUntilRemoval);
        var addResult = await CardPileCmd.Add(card, PileType.Deck);
        CardCmd.PreviewCardPileAdd(addResult);
    }
}
