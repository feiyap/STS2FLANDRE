using System.Linq;
using Flandre.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Cards.Uncommon;

/// <summary>
///     血气斩：造成 9/12 点伤害；同时攻击除该目标外生命值最低的一个敌人；若只有一个目标，额外造成 4/6 点伤害。
/// </summary>
[RegisterCard(typeof(FlandreCardPool))]
public sealed class FlandreUncommon2 : ModCardTemplate
{
    private const int BaseEnergyCost = 1;
    private const CardType CardKind = CardType.Attack;
    private const CardRarity CardRarityValue = CardRarity.Uncommon;
    private const TargetType CardTarget = TargetType.AnyEnemy;
    private const bool ShowInCardLibrary = true;

    protected override bool ShouldGlowGoldInternal =>
        CombatState?.HittableEnemies.Count() == 1;

    public override CardAssetProfile AssetProfile => new(
        PortraitPath: $"{Entry.ResPath}/images/cards/{GetType().Name}.png");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9, ValueProp.Move),
        new ExtraDamageVar(4)
    ];

    public FlandreUncommon2() : base(BaseEnergyCost, CardKind, CardRarityValue, CardTarget, ShowInCardLibrary)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);

        var enemies = CombatState!.HittableEnemies.ToList();
        var primaryDamage = DynamicVars.Damage.BaseValue;

        if (enemies.Count == 1)
            primaryDamage += DynamicVars.ExtraDamage.BaseValue;

        await DamageCmd.Attack(primaryDamage)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .Execute(choiceContext);

        var secondaryTarget = FindLowestHpEnemyExcluding(enemies, cardPlay.Target);
        if (secondaryTarget != null)
        {
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(secondaryTarget)
                .Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars.ExtraDamage.UpgradeValueBy(2);
    }

    private static Creature? FindLowestHpEnemyExcluding(IEnumerable<Creature> enemies, Creature primary) =>
        enemies
            .Where(e => e.IsAlive && e != primary)
            .OrderBy(e => e.CurrentHp)
            .FirstOrDefault();
}
