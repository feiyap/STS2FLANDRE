using System.Linq;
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
///     狂乱之血：每失去 4 次生命，获得 1 点能量并对所有敌人造成伤害。
/// </summary>
[RegisterPower]
public sealed class FlandreFrenziedBloodPower : ModPowerTemplate
{
    private const string DamageKey = "Damage";
    private const int HpLossesPerTrigger = 4;

    private class Data
    {
        public int HpLossCount;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new EnergyVar(1),
        new DamageVar(12, ValueProp.Unpowered)
    ];

    protected override object InitInternalData() => new Data();

    protected override bool IncludeEnergyHoverTip => true;

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Owner || result.UnblockedDamage <= 0)
            return;

        var data = GetInternalData<Data>();
        data.HpLossCount++;

        while (data.HpLossCount >= HpLossesPerTrigger)
        {
            data.HpLossCount -= HpLossesPerTrigger;

            for (var i = 0; i < Amount; i++)
            {
                await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner.Player!);

                var enemies = CombatState.HittableEnemies.ToList();
                if (enemies.Count == 0)
                    continue;

                await CreatureCmd.Damage(
                    choiceContext,
                    enemies,
                    DynamicVars[DamageKey].BaseValue,
                    ValueProp.Unpowered,
                    Owner);
            }
        }
    }
}
