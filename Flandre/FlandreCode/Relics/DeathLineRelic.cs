using Flandre.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Relics;

/// <summary>
///     初始遗物「直死之线」：超杀时，对随机敌人造成溢出伤害量的伤害。
/// </summary>
[RegisterRelic(typeof(FlandreRelicPool))]
[RegisterCharacterStarterRelic(typeof(FlandreCharacter))]
[RegisterTouchOfOrobasRefinement(typeof(DeathPointRelic))]
public sealed class DeathLineRelic : ModRelicTemplate
{
    private const string OverkillKeywordId = "FLANDRE_KEYWORD_OVERKILL";

    private bool _isResolvingOverkill;

    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<string> RegisteredKeywordIds => [OverkillKeywordId];

    public override RelicAssetProfile AssetProfile => new(
        IconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png",
        IconOutlinePath: $"{Entry.ResPath}/images/relics/{GetType().Name}_outline.png",
        BigIconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png");

    public override async Task AfterDamageGiven(
        PlayerChoiceContext choiceContext,
        Creature? dealer,
        DamageResult result,
        ValueProp props,
        Creature target,
        CardModel? cardSource)
    {
        if (_isResolvingOverkill || result.OverkillDamage <= 0)
            return;

        if (!IsOwnerDealer(dealer, Owner) || target.IsPlayer)
            return;

        var combatState = Owner.Creature.CombatState;
        if (combatState == null)
            return;

        var enemies = combatState.HittableEnemies.ToList();
        if (enemies.Count == 0)
            return;

        _isResolvingOverkill = true;
        try
        {
            Flash();
            var randomTarget = Owner.RunState.Rng.CombatTargets.NextItem(enemies);
            if (randomTarget != null)
            {
                await CreatureCmd.Damage(
                    choiceContext,
                    randomTarget,
                    result.OverkillDamage,
                    ValueProp.Unpowered,
                    Owner.Creature);
            }
        }
        finally
        {
            _isResolvingOverkill = false;
        }
    }

    private static bool IsOwnerDealer(Creature? dealer, Player owner) =>
        dealer == owner.Creature || dealer?.PetOwner == owner;
}
