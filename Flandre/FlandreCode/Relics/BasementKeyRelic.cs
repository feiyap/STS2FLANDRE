using System.Linq;
using Flandre.Cards;
using Flandre.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Relics;

/// <summary>
///     地下室的钥匙（罕见）：
///     你获得的“X 场战斗后移除”的卡的 X + 3；获得遗物时，牌组中此类卡的 X + 3；
///     每当 1 张卡牌因场次耗尽从牌组中移除时，获得 50 金币。
/// </summary>
[RegisterRelic(typeof(FlandreRelicPool))]
public sealed class BasementKeyRelic : ModRelicTemplate, IFlandreTabooRemovedListener
{
    private const string ExtraCombatsKey = "ExtraCombats";
    private const int ExtraCombats = 3;
    private const int GoldReward = 50;

    public override RelicRarity Rarity => RelicRarity.Uncommon;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(ExtraCombatsKey, ExtraCombats),
        new GoldVar(GoldReward)
    ];

    public override RelicAssetProfile AssetProfile => new(
        IconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png",
        IconOutlinePath: $"{Entry.ResPath}/images/relics/{GetType().Name}_outline.png",
        BigIconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png");

    public override Task AfterObtained()
    {
        var extendedAny = false;
        foreach (var card in Owner.Deck.Cards.ToList())
        {
            if (!FlandreTabooRules.IsTabooCard(card))
                continue;

            FlandreTabooRules.ExtendCombats(card, DynamicVars[ExtraCombatsKey].IntValue);
            extendedAny = true;
        }

        if (extendedAny)
            Flash();

        return Task.CompletedTask;
    }

    public override bool TryModifyCardBeingAddedToDeckLate(CardModel card, out CardModel? newCard)
    {
        newCard = null;
        if (card.Owner != Owner || !FlandreTabooRules.IsTabooCard(card))
            return false;

        var cloned = Owner.RunState.CloneCard(card);
        FlandreTabooRules.ExtendCombats(cloned, DynamicVars[ExtraCombatsKey].IntValue);
        newCard = cloned;
        Flash();
        return true;
    }

    public async Task OnTabooCardRemovedAsync(CardModel card)
    {
        Flash();
        await PlayerCmd.GainGold(DynamicVars.Gold.BaseValue, Owner);
    }
}
