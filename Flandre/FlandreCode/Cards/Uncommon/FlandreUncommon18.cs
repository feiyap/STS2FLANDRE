using Flandre.Characters;
using Flandre.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Uncommon;

/// <summary>
///     弱点识破：消耗；施加 5/8 层弱点，自身每有 1 层力量额外施加 1 层弱点。
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
public sealed class FlandreUncommon18 : ModCardTemplate
{
    private const string WeaknessVarName = nameof(FlandreWeaknessPower);
    private const int BaseWeaknessStacks = 5;

    private const int BaseEnergyCost = 0;
    private const CardType CardKind = CardType.Skill;
    private const CardRarity CardRarityValue = CardRarity.Uncommon;
    private const TargetType CardTarget = TargetType.AnyEnemy;
    private const bool ShowInCardLibrary = true;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromKeyword(CardKeyword.Exhaust),
        HoverTipFactory.FromPower<FlandreWeaknessPower>()
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<FlandreWeaknessPower>(BaseWeaknessStacks)
    ];

    public FlandreUncommon18() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var bonusFromStrength = Math.Max(0, Owner.Creature.GetPowerAmount<StrengthPower>());
        var stacks = DynamicVars[WeaknessVarName].BaseValue + bonusFromStrength;
        await PowerCmd.Apply<FlandreWeaknessPower>(
            choiceContext,
            cardPlay.Target,
            stacks,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[WeaknessVarName].UpgradeValueBy(3);
    }
}
