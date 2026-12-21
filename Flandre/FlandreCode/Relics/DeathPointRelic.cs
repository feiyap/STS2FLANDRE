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
///     升级遗物「直死之点」：超杀时，对所有敌人造成溢出伤害量的伤害。
/// </summary>
[RegisterRelic(typeof(FlandreRelicPool))]
public sealed class DeathPointRelic : ModRelicTemplate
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
            await CreatureCmd.Damage(
                choiceContext,
                enemies,
                result.OverkillDamage,
                ValueProp.Unpowered,
                Owner.Creature);
        }
        finally
        {
            _isResolvingOverkill = false;
        }
    }

    private static bool IsOwnerDealer(Creature? dealer, Player owner) =>
        dealer == owner.Creature || dealer?.PetOwner == owner;
}
