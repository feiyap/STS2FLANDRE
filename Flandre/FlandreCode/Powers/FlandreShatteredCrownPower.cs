using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Powers;

/// <summary>
///     破碎王冕：在你的回合中，当你没有手牌时，失去 1 点生命并抽 1 张牌。
/// </summary>
[RegisterPower]
public sealed class FlandreShatteredCrownPower : ModPowerTemplate
{
    private const string HpLossKey = "HpLoss";
    private const string CardsKey = "Cards";

    private bool _triggering;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(HpLossKey, 1m),
        new DynamicVar(CardsKey, 1m)
    ];

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner.Player)
            return;

        await TryTrigger(choiceContext);
    }

    public override async Task AfterCardDiscarded(PlayerChoiceContext choiceContext, CardModel card)
    {
        if (card.Owner != Owner.Player)
            return;

        await TryTrigger(choiceContext);
    }

    public override async Task AfterCardExhausted(PlayerChoiceContext choiceContext, CardModel card, bool causedByEthereal)
    {
        if (card.Owner != Owner.Player)
            return;

        await TryTrigger(choiceContext);
    }

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        DamageResult result,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource)
    {
        if (target != Owner || result.UnblockedDamage <= 0)
            return;

        await TryTrigger(choiceContext);
    }

    private async Task TryTrigger(PlayerChoiceContext choiceContext)
    {
        if (_triggering || CombatState.CurrentSide != Owner.Side)
            return;

        var player = Owner.Player;
        if (player is null || player.PlayerCombatState.Hand.Cards.Count != 0)
            return;

        _triggering = true;
        try
        {
            await CreatureCmd.Damage(
                choiceContext,
                Owner,
                DynamicVars[HpLossKey].BaseValue,
                ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
                null);

            if (player.PlayerCombatState.Hand.Cards.Count == 0)
                await CardPileCmd.Draw(choiceContext, (int)DynamicVars[CardsKey].BaseValue, player);
        }
        finally
        {
            _triggering = false;
        }
    }
}
