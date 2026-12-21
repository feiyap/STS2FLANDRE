using Flandre.Characters;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Relics;

/// <summary>
///     古老的 U.N.OWEN（稀有）：你造成的伤害提升 15%；每经过 1 幕，额外提升 15%。
/// </summary>
[RegisterRelic(typeof(FlandreRelicPool))]
public sealed class AncientUnOwenRelic : ModRelicTemplate
{
    private const string PercentKey = "Percent";
    private const int PercentPerAct = 15;

    public override RelicRarity Rarity => RelicRarity.Rare;

    public override bool ShowCounter => true;

    public override int DisplayAmount => GetBonusPercent();

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(PercentKey, PercentPerAct)
    ];

    public override RelicAssetProfile AssetProfile => new(
        IconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png",
        IconOutlinePath: $"{Entry.ResPath}/images/relics/{GetType().Name}_outline.png",
        BigIconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png");

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!props.IsPoweredAttack())
            return 1m;

        if (dealer != Owner.Creature && dealer?.PetOwner != Owner)
            return 1m;

        if (target == Owner.Creature)
            return 1m;

        return 1m + GetBonusPercent() / 100m;
    }

    private int GetBonusPercent()
    {
        var actIndex = Owner?.RunState?.CurrentActIndex ?? 0;
        return (Math.Max(0, actIndex) + 1) * PercentPerAct;
    }
}
