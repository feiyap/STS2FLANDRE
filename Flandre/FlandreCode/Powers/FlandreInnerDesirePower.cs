using System.Linq;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Powers;

/// <summary>
///     内心的欲望：2 回合后若仍存活则自爆，对所有敌人造成伤害；死亡时将负面效果传染给随机敌人。
/// </summary>
[RegisterPower]
public sealed class FlandreInnerDesirePower : ModPowerTemplate
{
    private const string DamageKey = "Damage";
    private const string TurnsKey = "Turns";
    private const int TurnsUntilExplosion = 2;
    private const int ExplosionDamage = 20;

    private class Data
    {
        public int EnemyTurnsSeen;
        public bool SpreadingDebuffs;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(ExplosionDamage, ValueProp.Move),
        new DynamicVar(TurnsKey, TurnsUntilExplosion)
    ];

    protected override object InitInternalData() => new Data();

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Enemy || !Owner.IsAlive || !participants.Contains(Owner))
            return;

        var data = GetInternalData<Data>();
        data.EnemyTurnsSeen++;

        if (data.EnemyTurnsSeen < TurnsUntilExplosion)
            return;

        await Explode(choiceContext);
    }

    public override async Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        bool wasRemovalPrevented,
        float deathAnimLength)
    {
        if (wasRemovalPrevented || creature != Owner)
            return;

        var data = GetInternalData<Data>();
        if (data.SpreadingDebuffs)
            return;

        data.SpreadingDebuffs = true;
        await SpreadDebuffsToRandomEnemy(choiceContext);
    }

    private async Task Explode(PlayerChoiceContext choiceContext)
    {
        if (!Owner.IsAlive)
            return;

        var targets = CombatState.HittableEnemies
            .Where(e => e.IsAlive && e != Owner)
            .ToList();

        if (targets.Count > 0)
        {
            await CreatureCmd.Damage(
                choiceContext,
                targets,
                DynamicVars[DamageKey].BaseValue,
                ValueProp.Move,
                Owner,
                null);
        }

        if (Owner.IsAlive)
            await CreatureCmd.Kill(Owner);
    }

    private async Task SpreadDebuffsToRandomEnemy(PlayerChoiceContext choiceContext)
    {
        var debuffs = Owner.Powers
            .Where(p => p != this && p.TypeForCurrentAmount == PowerType.Debuff)
            .Select(p => (PowerModel)p.ClonePreservingMutability())
            .ToList();

        if (debuffs.Count == 0)
            return;

        var candidates = CombatState.Enemies
            .Where(e => e.IsAlive && e != Owner)
            .ToList();

        if (candidates.Count == 0)
            return;

        var target = CombatState.RunState.Rng.CombatTargets.NextItem(candidates);
        if (target == null)
            return;

        foreach (var debuff in debuffs)
        {
            var existing = PowerCmd.FindExistingInstanceForStacking(debuff, target, debuff.Applier);
            if (existing != null)
            {
                IgnoreTemporaryNextInstance(existing);
                await PowerCmd.ModifyAmount(choiceContext, existing, debuff.Amount, debuff.Applier, null);
            }
            else
            {
                var copy = (PowerModel)debuff.ClonePreservingMutability();
                IgnoreTemporaryNextInstance(copy);
                await PowerCmd.Apply(choiceContext, copy, target, debuff.Amount, debuff.Applier, null);
            }
        }
    }

    private static void IgnoreTemporaryNextInstance(PowerModel power)
    {
        if (power is ITemporaryPower temporaryPower)
            temporaryPower.IgnoreNextInstance();
    }
}
