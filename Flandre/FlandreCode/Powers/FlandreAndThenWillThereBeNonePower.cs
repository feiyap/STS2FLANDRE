using Flandre.Cards;
using Flandre.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Powers;

/// <summary>
///     秘弹「之后就一个人都没有了吗？」：
///     你视为始终处于复仇状态；每个回合你失去的生命不超过最大生命值的 20%。
/// </summary>
[RegisterPower]
public sealed class FlandreAndThenWillThereBeNonePower : ModPowerTemplate
{
    private const decimal MaxHpLossRatioPerTurn = 0.2m;

    private class Data
    {
        public int RoundNumber = -1;
        public decimal HpLostThisRound;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<string> RegisteredKeywordIds => [FlandreVengeanceRules.KeywordId];

    protected override object InitInternalData() => new Data();

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        FlandreVengeanceVisuals.RefreshVengeanceState(Owner);
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        FlandreVengeanceVisuals.RefreshVengeanceState(oldOwner);
        return Task.CompletedTask;
    }

    public override decimal ModifyHpLostAfterOstyLate(
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        DamagePreviewTiming timing)
    {
        if (target != Owner || amount <= 0m)
            return amount;

        var data = SyncRoundData();
        var maxLossThisRound = Math.Floor(Owner.MaxHp * MaxHpLossRatioPerTurn);
        var remainingCap = Math.Max(0m, maxLossThisRound - data.HpLostThisRound);
        return Math.Min(amount, remainingCap);
    }

    public override Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Owner || result.UnblockedDamage <= 0m)
            return Task.CompletedTask;

        var data = SyncRoundData();
        data.HpLostThisRound += result.UnblockedDamage;
        return Task.CompletedTask;
    }

    private Data SyncRoundData()
    {
        var data = GetInternalData<Data>();
        var currentRound = CombatState.RoundNumber;
        if (data.RoundNumber != currentRound)
        {
            data.RoundNumber = currentRound;
            data.HpLostThisRound = 0m;
        }

        return data;
    }
}
