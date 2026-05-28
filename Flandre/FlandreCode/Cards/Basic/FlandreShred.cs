using System.Linq;
using Flandre.Characters;
using Flandre.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Basic;

/// <summary>
///     撕碎：本回合获得 3/5 点力量，丢弃 1 张牌。
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
[RegisterCharacterStarterCard(typeof(FlandreCharacter), 1)]
public sealed class FlandreShred : ModCardTemplate
{
    private const string StrengthVarName = nameof(FlandreShredStrengthPower);

    private const int BaseEnergyCost = 0;
    private const CardType CardKind = CardType.Skill;
    private const CardRarity CardRarityValue = CardRarity.Basic;
    private const TargetType CardTarget = TargetType.Self;
    private const bool ShowInCardLibrary = true;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.FromPower<StrengthPower>()];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<FlandreShredStrengthPower>(3)
    ];

    public FlandreShred() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<FlandreShredStrengthPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[StrengthVarName].BaseValue,
            Owner.Creature,
            this);

        var toDiscard = (await CardSelectCmd.FromHandForDiscard(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.DiscardSelectionPrompt, 1),
            null,
            this)).FirstOrDefault();

        if (toDiscard != null)
            await CardCmd.Discard(choiceContext, toDiscard);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[StrengthVarName].UpgradeValueBy(2);
    }
}
