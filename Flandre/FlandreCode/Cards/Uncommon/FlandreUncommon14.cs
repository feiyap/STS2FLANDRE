using Flandre.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Uncommon;

/// <summary>
///     禁忌「鲁莽的子弹」：对所有敌人造成 11/15 点伤害；给予所有敌人与自身 2 层易伤；5 场战斗后从牌组移除。
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
public sealed class FlandreUncommon14 : ModCardTemplate, IFlandreTabooCard
{
    private const int VulnerableStacks = 2;

    private const int BaseEnergyCost = 1;
    private const CardType CardKind = CardType.Attack;
    private const CardRarity CardRarityValue = CardRarity.Uncommon;
    private const TargetType CardTarget = TargetType.AllEnemies;
    private const bool ShowInCardLibrary = true;

    private int _combatsUntilRemoval = FlandreTabooRules.DefaultCombatsUntilRemoval;
    private int _combatsSeen;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.FromPower<VulnerablePower>()];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(11, ValueProp.Move),
        new PowerVar<VulnerablePower>(VulnerableStacks),
        FlandreTabooRules.CreateCombatsVar()
    ];

    public FlandreUncommon14() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
    {
    }

    [SavedProperty]
    public int CombatsUntilRemoval
    {
        get => _combatsUntilRemoval;
        set
        {
            AssertMutable();
            _combatsUntilRemoval = value;
            SyncTabooDynamicVar();
        }
    }

    [SavedProperty]
    public int CombatsSeen
    {
        get => _combatsSeen;
        set
        {
            AssertMutable();
            _combatsSeen = value;
            SyncTabooDynamicVar();
        }
    }

    public void SyncTabooDynamicVar() =>
        FlandreTabooRules.SyncDynamicVar(this, CombatsUntilRemoval, CombatsSeen);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .TargetingAllOpponents(CombatState!)
            .Execute(choiceContext);

        var vuln = DynamicVars.Vulnerable.BaseValue;
        await PowerCmd.Apply<VulnerablePower>(
            choiceContext,
            Owner.Creature,
            vuln,
            Owner.Creature,
            this);

        foreach (var enemy in CombatState!.HittableEnemies)
        {
            await PowerCmd.Apply<VulnerablePower>(
                choiceContext,
                enemy,
                vuln,
                Owner.Creature,
                this);
        }
    }

    public override Task AfterCombatEnd(CombatRoom _) =>
        FlandreTabooRules.HandleAfterCombatEnd(this);

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
    }
}
