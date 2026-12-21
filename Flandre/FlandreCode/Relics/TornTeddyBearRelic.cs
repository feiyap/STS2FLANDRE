using Flandre.Cards;
using Flandre.Characters;
using Flandre.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Relics;

/// <summary>
///     破损的泰迪熊（普通）：每场战斗开始时获得 3 层狂暴；若开战时生命值 ≤ 50%，改为获得 6 层狂暴。
/// </summary>
[RegisterRelic(typeof(FlandreRelicPool))]
public sealed class TornTeddyBearRelic : ModRelicTemplate
{
    private const string BaseFrenzyKey = "BaseFrenzy";
    private const string VengeanceFrenzyKey = "VengeanceFrenzy";

    public override RelicRarity Rarity => RelicRarity.Common;

    protected override IEnumerable<string> RegisteredKeywordIds => [FlandreVengeanceRules.KeywordId];

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.FromPower<FlandreFrenzyPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(BaseFrenzyKey, 3m),
        new DynamicVar(VengeanceFrenzyKey, 6m)
    ];

    public override RelicAssetProfile AssetProfile => new(
        IconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png",
        IconOutlinePath: $"{Entry.ResPath}/images/relics/{GetType().Name}_outline.png",
        BigIconPath: $"{Entry.ResPath}/images/relics/{GetType().Name}.png");

    public override async Task BeforeCombatStart()
    {
        var isHalfHpOrBelow = Owner.Creature.MaxHp > 0 && Owner.Creature.CurrentHp * 2 <= Owner.Creature.MaxHp;
        var stacks = isHalfHpOrBelow
            ? DynamicVars[VengeanceFrenzyKey].BaseValue
            : DynamicVars[BaseFrenzyKey].BaseValue;

        Flash();
        await PowerCmd.Apply<FlandreFrenzyPower>(
            new BlockingPlayerChoiceContext(),
            Owner.Creature,
            stacks,
            Owner.Creature,
            null);
    }
}
