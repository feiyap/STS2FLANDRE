using Flandre.Characters;
using Flandre.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Keywords;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Rare;

/// <summary>
///     秘弹「之后就一个人都没有了吗？」：你视为始终处于复仇状态；每回合失去的生命不超过最大生命值的 20%。（强化：3/2 费。）
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
public sealed class FlandreRare20 : ModCardTemplate
{
    private const string PowerVarName = nameof(FlandreAndThenWillThereBeNonePower);

    private const int BaseEnergyCost = 3;
    private const CardType CardKind = CardType.Power;
    private const CardRarity CardRarityValue = CardRarity.Rare;
    private const TargetType CardTarget = TargetType.Self;
    private const bool ShowInCardLibrary = true;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        ModKeywordExtensions.ToHoverTips([FlandreVengeanceRules.KeywordId]);

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<FlandreAndThenWillThereBeNonePower>(1)
    ];

    public FlandreRare20() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<FlandreAndThenWillThereBeNonePower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[PowerVarName].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
