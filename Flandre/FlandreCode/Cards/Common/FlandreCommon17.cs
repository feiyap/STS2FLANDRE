using Flandre.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Common;

/// <summary>
///     禁忌时刻：获得 9/12 点格挡；在 5 场战斗后从牌组中移除。
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
public sealed class FlandreCommon17 : ModCardTemplate, IFlandreTabooCard
{
    private const int BaseEnergyCost = 1;
    private const CardType CardKind = CardType.Skill;
    private const CardRarity CardRarityValue = CardRarity.Common;
    private const TargetType CardTarget = TargetType.Self;
    private const bool ShowInCardLibrary = true;

    private int _combatsUntilRemoval = FlandreTabooRules.DefaultCombatsUntilRemoval;
    private int _combatsSeen;

    public override bool GainsBlock => true;

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(9, ValueProp.Move),
        FlandreTabooRules.CreateCombatsVar()
    ];

    public FlandreCommon17() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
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
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
    }

    public override Task AfterCombatEnd(CombatRoom _) =>
        FlandreTabooRules.HandleAfterCombatEnd(this);

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
    }
}
