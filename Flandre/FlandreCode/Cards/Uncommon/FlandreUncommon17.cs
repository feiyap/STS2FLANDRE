using Flandre.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Uncommon;

/// <summary>
///     威胁：给予所有敌人 1 层虚弱、易伤与脆弱。（强化：重复 1 次。）
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
public sealed class FlandreUncommon17 : ModCardTemplate
{
    private const int DebuffStacks = 1;

    private const int BaseEnergyCost = 1;
    private const CardType CardKind = CardType.Skill;
    private const CardRarity CardRarityValue = CardRarity.Uncommon;
    private const TargetType CardTarget = TargetType.Self;
    private const bool ShowInCardLibrary = true;

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
    [
        HoverTipFactory.FromPower<WeakPower>(),
        HoverTipFactory.FromPower<VulnerablePower>(),
        HoverTipFactory.FromPower<FrailPower>()
    ];

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    public FlandreUncommon17() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var repeat = IsUpgraded ? 2 : 1;
        for (var i = 0; i < repeat; i++)
            await ApplyDebuffsToAllEnemies(choiceContext);
    }

    private async Task ApplyDebuffsToAllEnemies(PlayerChoiceContext choiceContext)
    {
        foreach (var enemy in CombatState!.HittableEnemies)
        {
            await PowerCmd.Apply<WeakPower>(
                choiceContext,
                enemy,
                DebuffStacks,
                Owner.Creature,
                this);

            await PowerCmd.Apply<VulnerablePower>(
                choiceContext,
                enemy,
                DebuffStacks,
                Owner.Creature,
                this);

            await PowerCmd.Apply<FrailPower>(
                choiceContext,
                enemy,
                DebuffStacks,
                Owner.Creature,
                this);
        }
    }
}
