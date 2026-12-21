using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Powers;

/// <summary>
///     绯夜狂想曲：回合开始时，失去 3 点生命，获得 1 点能量与 1 点力量。
/// </summary>
[RegisterPower]
public sealed class FlandreScarletRhapsodyPower : ModPowerTemplate
{
    private const string StrengthVarName = nameof(StrengthPower);

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override bool IncludeEnergyHoverTip => true;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(3),
        new EnergyVar(1),
        new PowerVar<StrengthPower>(1)
    ];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner)
            return;

        Flash();
        for (var i = 0; i < Amount; i++)
        {
            if (Owner.IsDead)
                break;

            await CreatureCmd.Damage(
                choiceContext,
                Owner,
                DynamicVars.HpLoss.BaseValue,
                ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
                null);

            if (Owner.IsDead)
                break;

            await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, player);
            await PowerCmd.Apply<StrengthPower>(
                choiceContext,
                Owner,
                DynamicVars[StrengthVarName].BaseValue,
                Owner,
                null);
        }
    }
}
