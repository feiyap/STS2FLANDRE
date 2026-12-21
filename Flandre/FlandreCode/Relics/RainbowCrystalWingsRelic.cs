using System.Linq;
using Flandre.Characters;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Relics;

/// <summary>
///     七彩水晶翼（罕见）：打出攻击牌时，若为手中最后一张牌，造成伤害翻倍。
/// </summary>
[RegisterRelic(typeof(FlandreRelicPool))]
public sealed class RainbowCrystalWingsRelic : ModRelicTemplate
{
    private CardModel? _attackToDouble;

    public override RelicRarity Rarity => RelicRarity.Uncommon;

    public override RelicAssetProfile AssetProfile => new(
        IconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png",
        IconOutlinePath: $"{Entry.ResPath}/images/relics/{GetType().Name}_outline.png",
        BigIconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png");

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner || cardPlay.Card.Type != CardType.Attack)
            return Task.CompletedTask;

        if (Owner.PlayerCombatState?.Hand.Cards.All(c => c == cardPlay.Card) == true)
        {
            _attackToDouble = cardPlay.Card;
            Flash();
        }

        return Task.CompletedTask;
    }

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!props.IsPoweredAttack() || cardSource == null || dealer != Owner.Creature)
            return 1m;

        if (_attackToDouble == null)
        {
            if (cardSource.Type == CardType.Attack &&
                cardSource.Pile?.Type != PileType.Play &&
                Owner.PlayerCombatState?.Hand.Cards.All(c => c == cardSource) == true)
            {
                return 2m;
            }

            return 1m;
        }

        return cardSource == _attackToDouble ? 2m : 1m;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (_attackToDouble != null && cardPlay.Card == _attackToDouble)
            _attackToDouble = null;

        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom _)
    {
        _attackToDouble = null;
        return Task.CompletedTask;
    }
}
