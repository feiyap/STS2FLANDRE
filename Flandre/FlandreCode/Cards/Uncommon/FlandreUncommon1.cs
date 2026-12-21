using Flandre.Cards;
using Flandre.Characters;
using Flandre.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Keywords;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Uncommon;

/// <summary>
///     无尽的愤怒：造成 3/5 点伤害并获得 1 层狂暴；不处于复仇状态时失去 3 点生命，将此牌返回手牌且本回合费用变为 1。
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
public sealed class FlandreUncommon1 : ModCardTemplate
{
    private const string FrenzyVarName = nameof(FlandreFrenzyPower);
    private const int NonVengeanceHpLoss = 3;

    private const int BaseEnergyCost = 0;
    private const CardType CardKind = CardType.Attack;
    private const CardRarity CardRarityValue = CardRarity.Uncommon;
    private const TargetType CardTarget = TargetType.AnyEnemy;
    private const bool ShowInCardLibrary = true;

    protected override bool ShouldGlowGoldInternal =>
        FlandreVengeanceRules.IsInVengeance(Owner.Creature);

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.FromPower<FlandreFrenzyPower>(), ..ModKeywordExtensions.ToHoverTips([FlandreVengeanceRules.KeywordId])];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(3, ValueProp.Move),
        new PowerVar<FlandreFrenzyPower>(1),
        new HpLossVar(NonVengeanceHpLoss)
    ];

    public FlandreUncommon1() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        await PowerCmd.Apply<FlandreFrenzyPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[FrenzyVarName].BaseValue,
            Owner.Creature,
            this);

        if (FlandreVengeanceRules.IsInVengeance(Owner.Creature))
            return;

        await CreatureCmd.Damage(
            choiceContext,
            Owner.Creature,
            NonVengeanceHpLoss,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
            this,
            cardPlay);

        EnergyCost.SetThisTurn(1);
        InvokeEnergyCostChanged();
        await CardPileCmd.Add(this, PileType.Hand);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
    }
}
