using System.Linq;
using Flandre.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Keywords;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Ancient;

/// <summary>
///     禁忌「莱瓦汀」（先古）：保留；消耗；造成 24 点伤害；复仇状态下额外造成 12/24 点伤害；
///     斩杀时，永久获得 1/2 点力量，获得 2 点能量。
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
public sealed class FlandreLaevateinn : ModCardTemplate
{
    private const string StrengthVarName = nameof(StrengthPower);

    private const int BaseEnergyCost = 2;
    private const CardType CardKind = CardType.Attack;
    private const CardRarity CardRarityValue = CardRarity.Ancient;
    private const TargetType CardTarget = TargetType.AnyEnemy;
    private const bool ShowInCardLibrary = true;

    private int _permanentStrengthGained;

    public override bool CanBeGeneratedInCombat => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];

    protected override bool ShouldGlowGoldInternal =>
        FlandreVengeanceRules.IsInVengeance(Owner.Creature);

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.Static(StaticHoverTip.Fatal),
        HoverTipFactory.FromPower<StrengthPower>(),
        EnergyHoverTip,
        ..ModKeywordExtensions.ToHoverTips([FlandreVengeanceRules.KeywordId])
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(24, ValueProp.Move),
        new ExtraDamageVar(12),
        new PowerVar<StrengthPower>(1),
        new EnergyVar(2)
    ];

    public FlandreLaevateinn() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
    {
    }

    [SavedProperty]
    public int PermanentStrengthGained
    {
        get => _permanentStrengthGained;
        set
        {
            AssertMutable();
            _permanentStrengthGained = value;
        }
    }

    public void AddPermanentStrength(int amount)
    {
        if (amount <= 0)
            return;

        PermanentStrengthGained += amount;
    }

    public override async Task BeforeCombatStart()
    {
        if (Pile?.Type != PileType.Deck || PermanentStrengthGained <= 0)
            return;

        await PowerCmd.Apply<StrengthPower>(
            new BlockingPlayerChoiceContext(),
            Owner.Creature,
            PermanentStrengthGained,
            Owner.Creature,
            this);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var shouldTriggerFatal = cardPlay.Target.Powers.All(p => p.ShouldOwnerDeathTriggerFatal());

        var damage = DynamicVars.Damage.BaseValue;
        if (FlandreVengeanceRules.IsInVengeance(Owner.Creature))
            damage += DynamicVars.ExtraDamage.BaseValue;

        var executed = await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        if (!shouldTriggerFatal || !executed.Results.SelectMany(r => r).Any(r => r.WasTargetKilled))
            return;

        var strengthGain = DynamicVars[StrengthVarName].IntValue;
        (DeckVersion as FlandreLaevateinn)?.AddPermanentStrength(strengthGain);
        if (DeckVersion == null)
            AddPermanentStrength(strengthGain);

        await PowerCmd.Apply<StrengthPower>(
            choiceContext,
            Owner.Creature,
            strengthGain,
            Owner.Creature,
            this);

        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.ExtraDamage.UpgradeValueBy(12);
        DynamicVars[StrengthVarName].UpgradeValueBy(1);
    }
}
