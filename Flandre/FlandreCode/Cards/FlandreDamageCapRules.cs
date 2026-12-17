using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace Flandre.Cards;

/// <summary>
///     与「无视限伤」相关的共用判定与攻击流程。
/// </summary>
internal static class FlandreDamageCapRules
{
    private sealed record SuspendedCapPower(PowerModel Power, int Amount);

    /// <summary>
    ///     目标当前生命不超过最大生命的 50%。
    /// </summary>
    public static bool IsBelowHalfHealth(Creature creature) =>
        creature.MaxHp > 0 && creature.CurrentHp * 2 <= creature.MaxHp;

    /// <summary>
    ///     打出卡牌攻击；若需要无视限伤，则在结算前暂时移除目标身上的限伤能力。
    /// </summary>
    public static async Task ExecuteCardAttack(
        PlayerChoiceContext choiceContext,
        CardModel card,
        Creature target,
        decimal damage,
        bool ignoreTargetDamageCap,
        CardPlay? cardPlay = null)
    {
        if (!ignoreTargetDamageCap)
        {
            await DamageCmd.Attack(damage)
                .FromCard(card, cardPlay)
                .Targeting(target)
                .Execute(choiceContext);
            return;
        }

        var suspended = await SuspendDamageCapPowers(target);
        try
        {
            await DamageCmd.Attack(damage)
                .FromCard(card, cardPlay)
                .Targeting(target)
                .Execute(choiceContext);
        }
        finally
        {
            await RestoreDamageCapPowers(choiceContext, target, card, suspended);
        }
    }

    private static async Task<List<SuspendedCapPower>> SuspendDamageCapPowers(Creature target)
    {
        var suspended = new List<SuspendedCapPower>();

        foreach (var power in target.Powers.ToList())
        {
            if (power is not (IntangiblePower or HardToKillPower))
                continue;

            suspended.Add(new SuspendedCapPower(power, power.Amount));
            await PowerCmd.Remove(power);
        }

        return suspended;
    }

    private static async Task RestoreDamageCapPowers(
        PlayerChoiceContext choiceContext,
        Creature target,
        CardModel card,
        IReadOnlyList<SuspendedCapPower> suspended)
    {
        if (!target.IsAlive)
            return;

        var applier = card.Owner.Creature;

        foreach (var entry in suspended)
        {
            switch (entry.Power)
            {
                case IntangiblePower:
                    await PowerCmd.Apply<IntangiblePower>(
                        choiceContext,
                        target,
                        entry.Amount,
                        applier,
                        card,
                        silent: true);
                    break;
                case HardToKillPower:
                    await PowerCmd.Apply<HardToKillPower>(
                        choiceContext,
                        target,
                        entry.Amount,
                        applier,
                        card,
                        silent: true);
                    break;
            }
        }
    }
}
