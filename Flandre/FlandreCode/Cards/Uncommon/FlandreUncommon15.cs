using Flandre.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Uncommon;

/// <summary>
///     禁忌「刻耳柏洛斯割草机」：造成 30/40 点伤害；目标每损失 2 点生命，额外造成 1 点伤害；5 场战斗后从牌组移除。
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
public sealed class FlandreUncommon15 : ModCardTemplate, IFlandreTabooCard
{
    private const int MissingHpPerBonusDamage = 2;

    private const int BaseEnergyCost = 3;
    private const CardType CardKind = CardType.Attack;
    private const CardRarity CardRarityValue = CardRarity.Uncommon;
    private const TargetType CardTarget = TargetType.AnyEnemy;
    private const bool ShowInCardLibrary = true;

    private int _combatsUntilRemoval = FlandreTabooRules.DefaultCombatsUntilRemoval;
    private int _combatsSeen;

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(30, ValueProp.Move),
        FlandreTabooRules.CreateCombatsVar()
    ];

    public FlandreUncommon15() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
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
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var damage = DynamicVars.Damage.BaseValue + CalculateBonusDamage(cardPlay.Target);
        await DamageCmd.Attack(damage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);
    }

    public override Task AfterCombatEnd(CombatRoom _) =>
        FlandreTabooRules.HandleAfterCombatEnd(this);

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(10);
    }

    private static decimal CalculateBonusDamage(Creature target) =>
        Math.Max(0, target.MaxHp - target.CurrentHp) / MissingHpPerBonusDamage;
}
