using Flandre.Characters;
using Flandre.Powers;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Potions;

/// <summary>
///     狂暴秘饮（普通）：给予 6 层狂暴。
/// </summary>
[RegisterPotion(typeof(FlandrePotionPool))]
public sealed class FrenzyElixirPotion : ModPotionTemplate
{
    private const string FrenzyVarName = nameof(FlandreFrenzyPower);

    public override PotionRarity Rarity => PotionRarity.Common;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.Self;

    public override PotionAssetProfile AssetProfile => new(
        ImagePath: $"{Entry.ResPath}/images/potions/{GetType().Name}.png",
        OutlinePath: $"{Entry.ResPath}/images/potions/{GetType().Name}_outline.png");

    protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
        [HoverTipFactory.FromPower<FlandreFrenzyPower>()];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new PowerVar<FlandreFrenzyPower>(6)
    ];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, FlandreCharacter.ThemeColor);
        await PowerCmd.Apply<FlandreFrenzyPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[FrenzyVarName].BaseValue,
            Owner.Creature,
            null);
    }
}
