using Flandre.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Keywords;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Ancient;

/// <summary>
///     陨灭（先古）：失去 1 点生命；造成 18/24 点伤害；复仇状态下额外造成 50 点伤害并回复 4 点生命。
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
public sealed class FlandreAnnihilation : ModCardTemplate
{
    private const int BaseEnergyCost = 2;
    private const CardType CardKind = CardType.Attack;
    private const CardRarity CardRarityValue = CardRarity.Ancient;
    private const TargetType CardTarget = TargetType.AnyEnemy;
    private const bool ShowInCardLibrary = true;

    protected override bool ShouldGlowGoldInternal =>
        FlandreVengeanceRules.IsInVengeance(Owner.Creature);

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        ModKeywordExtensions.ToHoverTips([FlandreVengeanceRules.KeywordId]);

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new HpLossVar(1),
        new DamageVar(18, ValueProp.Move),
        new ExtraDamageVar(50),
        new HealVar(4)
    ];

    public FlandreAnnihilation() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await CreatureCmd.Damage(
            choiceContext,
            Owner.Creature,
            DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
            this,
            cardPlay);

        var inVengeance = FlandreVengeanceRules.IsInVengeance(Owner.Creature);
        var damage = DynamicVars.Damage.BaseValue;
        if (inVengeance)
            damage += DynamicVars.ExtraDamage.BaseValue;

        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        if (inVengeance)
            await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
    }
}
