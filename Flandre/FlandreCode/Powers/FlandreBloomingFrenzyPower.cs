using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Powers;

/// <summary>
///     愈发绽放的狂暴：每当你触发超杀时，获得狂暴并回复生命。
/// </summary>
[RegisterPower]
public sealed class FlandreBloomingFrenzyPower : ModPowerTemplate
{
    private const string OverkillKeywordId = "FLANDRE_KEYWORD_OVERKILL";

    private class Data
    {
        public decimal HealAmount;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<string> RegisteredKeywordIds => [OverkillKeywordId];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.FromPower<FlandreFrenzyPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HealVar(0)
    ];

    protected override object InitInternalData() => new Data();

    public void AddHealBonus(decimal healBonus)
    {
        if (healBonus <= 0)
            return;

        var data = GetInternalData<Data>();
        data.HealAmount += healBonus;
        DynamicVars.Heal.BaseValue = data.HealAmount;
    }

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        if (result.OverkillDamage <= 0 || target.IsPlayer)
            return;

        if (dealer != Owner && dealer?.PetOwner != Owner.Player)
            return;

        Flash();
        await PowerCmd.Apply<FlandreFrenzyPower>(choiceContext, Owner, Amount, Owner, null);

        var heal = GetInternalData<Data>().HealAmount;
        if (heal > 0)
            await CreatureCmd.Heal(Owner, heal);
    }
}
