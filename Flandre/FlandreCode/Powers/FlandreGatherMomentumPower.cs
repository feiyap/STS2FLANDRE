using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Powers;

/// <summary>
///     蓄势：下 1 张攻击牌造成的伤害提升 100%（翻倍）；打出该攻击牌后层数 -1。
/// </summary>
[RegisterPower]
public sealed class FlandreGatherMomentumPower : ModPowerTemplate
{
    private class Data
    {
        public CardModel? AttackToDouble;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override object InitInternalData() => new Data();

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner.Creature != Owner || cardPlay.Card.Type != CardType.Attack)
            return Task.CompletedTask;

        var data = GetInternalData<Data>();
        if (data.AttackToDouble == null)
            data.AttackToDouble = cardPlay.Card;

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
        if (!props.IsPoweredAttack() || cardSource == null || dealer != Owner)
            return 1m;

        var data = GetInternalData<Data>();
        if (data.AttackToDouble == null)
            return cardSource.Pile?.Type != PileType.Play ? 2m : 1m;

        return cardSource == data.AttackToDouble ? 2m : 1m;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var data = GetInternalData<Data>();
        if (data.AttackToDouble == null || cardPlay.Card != data.AttackToDouble)
            return;

        data.AttackToDouble = null;
        await PowerCmd.Decrement(this);
    }
}
