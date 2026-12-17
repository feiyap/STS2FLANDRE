using System.Linq;
using Flandre.Cards;
using Flandre.Characters;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Keywords;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Uncommon;

/// <summary>
///     终结：造成 14/18 点伤害；目标生命低于 50% 时无视限伤；复仇状态下额外造成 14/18 点伤害。
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
public sealed class FlandreUncommon3 : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const CardType CardKind = CardType.Attack;
    private const CardRarity CardRarityValue = CardRarity.Uncommon;
    private const TargetType CardTarget = TargetType.AnyEnemy;
    private const bool ShowInCardLibrary = true;

    protected override bool ShouldGlowGoldInternal =>
        FlandreVengeanceRules.IsInVengeance(Owner.Creature) ||
        CombatState?.HittableEnemies.Any(FlandreDamageCapRules.IsBelowHalfHealth) == true;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        ModKeywordExtensions.ToHoverTips([FlandreVengeanceRules.KeywordId]);

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(14, ValueProp.Move),
        new ExtraDamageVar(14)
    ];

    public FlandreUncommon3() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var damage = DynamicVars.Damage.BaseValue;
        if (FlandreVengeanceRules.IsInVengeance(Owner.Creature))
            damage += DynamicVars.ExtraDamage.BaseValue;

        await FlandreDamageCapRules.ExecuteCardAttack(
            choiceContext,
            this,
            cardPlay.Target,
            damage,
            FlandreDamageCapRules.IsBelowHalfHealth(cardPlay.Target));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars.ExtraDamage.UpgradeValueBy(4);
    }
}
