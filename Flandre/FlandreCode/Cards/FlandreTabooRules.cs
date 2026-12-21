using Flandre.Enchantments;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Flandre.Cards;

/// <summary>
///     拥有「X 场战斗后从牌组移除」机制的禁忌卡牌统一接口。
/// </summary>
public interface IFlandreTabooCard
{
    int CombatsUntilRemoval { get; set; }

    int CombatsSeen { get; set; }

    void SyncTabooDynamicVar();
}

/// <summary>
///     监听禁忌卡牌因场次耗尽从牌组移除的遗物/模型接口。
/// </summary>
public interface IFlandreTabooRemovedListener
{
    Task OnTabooCardRemovedAsync(CardModel card);
}

/// <summary>
///     「禁忌」场次计数与移除逻辑共用辅助类，供卡牌、遗物（如地下室的钥匙）与附魔联动。
/// </summary>
public static class FlandreTabooRules
{
    public const int DefaultCombatsUntilRemoval = 5;
    public const string CombatsVarName = "Combats";

    public static event Func<Player, CardModel, Task>? TabooCardRemoved;

    public static DynamicVar CreateCombatsVar(int combats = DefaultCombatsUntilRemoval) =>
        new(CombatsVarName, combats);

    public static void SyncDynamicVar(CardModel card, int combatsUntilRemoval, int combatsSeen)
    {
        var remaining = Math.Max(0, combatsUntilRemoval - combatsSeen);
        if (card.DynamicVars.ContainsKey(CombatsVarName))
            card.DynamicVars[CombatsVarName].BaseValue = remaining;
    }

    public static bool IsTabooCard(CardModel card) =>
        card is IFlandreTabooCard || card.Enchantment is TabooEnchantment;

    public static void ExtendCombats(CardModel card, int extraCombats)
    {
        if (extraCombats <= 0)
            return;

        if (card is IFlandreTabooCard tabooCard)
        {
            tabooCard.CombatsUntilRemoval += extraCombats;
            tabooCard.SyncTabooDynamicVar();
        }

        if (card.Enchantment is TabooEnchantment tabooEnchantment)
            tabooEnchantment.Amount += extraCombats;
    }

    public static async Task HandleAfterCombatEnd<TCard>(TCard card)
        where TCard : CardModel, IFlandreTabooCard
    {
        var pile = card.Pile;
        if (pile == null || pile.Type != PileType.Deck)
            return;

        card.CombatsSeen++;
        if (card.CombatsSeen < card.CombatsUntilRemoval || card.Pile?.Type != PileType.Deck)
            return;

        var owner = card.Owner;
        await CardPileCmd.RemoveFromDeck(card);
        await NotifyCardRemovedAsync(owner, card);
    }

    public static async Task NotifyCardRemovedAsync(Player owner, CardModel card)
    {
        foreach (var listener in owner.Relics.OfType<IFlandreTabooRemovedListener>().ToList())
            await listener.OnTabooCardRemovedAsync(card);

        var handlers = TabooCardRemoved;
        if (handlers == null)
            return;

        foreach (var handler in handlers.GetInvocationList().Cast<Func<Player, CardModel, Task>>())
            await handler(owner, card);
    }
}
