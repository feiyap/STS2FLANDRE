using Flandre.Cards;
using MegaCrit.Sts2.Core.Combat;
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
///     狂暴：造成伤害 +Amount，受到伤害 -Amount；持有者回合结束时层数减半（向下取整）。
/// </summary>
[RegisterPower]
public sealed class FlandreFrenzyPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override decimal ModifyDamageAdditive(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!props.IsPoweredAttack())
            return 0m;

        var multiplier = GetEffectMultiplier();

        if (Owner == dealer)
            return Amount * multiplier;

        if (target == Owner)
            return -Amount * multiplier;

        return 0m;
    }

    private decimal GetEffectMultiplier() =>
        Owner.GetPower<FlandreVengefulSoulPower>() is not null
        && FlandreVengeanceRules.IsInVengeance(Owner)
            ? 2m
            : 1m;

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner))
            return;

        var reduction = Amount / 2;
        if (reduction <= 0)
            return;

        await PowerCmd.ModifyAmount(choiceContext, this, -reduction, null, null);
    }
}
