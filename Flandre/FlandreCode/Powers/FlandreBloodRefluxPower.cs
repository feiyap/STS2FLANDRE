using Flandre.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Powers;

/// <summary>
///     血液逆流：在复仇状态下，每当你失去生命时，回复等同于层数的生命。
/// </summary>
[RegisterPower]
public sealed class FlandreBloodRefluxPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<string> RegisteredKeywordIds => [FlandreVengeanceRules.KeywordId];

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Owner
            || result.UnblockedDamage <= 0
            || CombatState.CurrentSide != Owner.Side
            || !FlandreVengeanceRules.IsInVengeance(Owner))
            return;

        await CreatureCmd.Heal(Owner, Amount);
    }
}
