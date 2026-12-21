using System.Linq;
using Flandre.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Flandre.Cards;

/// <summary>
///     「血腥夜愿」目标重定向规则：
///     当持有 <see cref="FlandreBloodyNightWishPower" /> 时，所有含“打击”标签或名称的敌方单体卡牌改为指向所有敌人。
/// </summary>
public static class FlandreBloodyNightWishRules
{
    private static Harmony? _harmony;

    public static void Register()
    {
        if (_harmony != null)
            return;

        _harmony = new Harmony($"{Entry.ModId}.BloodyNightWish");

        _harmony.Patch(
            AccessTools.PropertyGetter(typeof(CardModel), nameof(CardModel.TargetType)),
            postfix: new HarmonyMethod(typeof(FlandreBloodyNightWishRules), nameof(OnGetTargetTypePostfix)));

        _harmony.Patch(
            AccessTools.Method(typeof(CardModel), nameof(CardModel.OnPlayWrapper)),
            prefix: new HarmonyMethod(typeof(FlandreBloodyNightWishRules), nameof(OnPlayWrapperPrefix)));

        _harmony.Patch(
            AccessTools.Method(typeof(AttackCommand), nameof(AttackCommand.Targeting), [typeof(Creature)]),
            prefix: new HarmonyMethod(typeof(FlandreBloodyNightWishRules), nameof(OnAttackTargetingPrefix)));
    }

    public static bool IsStrikeCard(CardModel card)
    {
        if (card.Tags.Contains(CardTag.Strike))
            return true;

        try
        {
            var title = card.Title;
            return !string.IsNullOrEmpty(title) &&
                   (title.Contains("打击", StringComparison.Ordinal) ||
                    title.Contains("Strike", StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return false;
        }
    }

    public static bool ShouldTargetAllEnemies(CardModel card)
    {
        if (card.IsCanonical || card.CombatState == null)
            return false;

        var ownerCreature = card.Owner?.Creature;
        if (ownerCreature == null || ownerCreature.GetPower<FlandreBloodyNightWishPower>() == null)
            return false;

        return IsStrikeCard(card);
    }

    private static void OnGetTargetTypePostfix(CardModel __instance, ref TargetType __result)
    {
        if (__result == TargetType.AnyEnemy && ShouldTargetAllEnemies(__instance))
            __result = TargetType.AllEnemies;
    }

    private static void OnPlayWrapperPrefix(
        CardModel __instance,
        PlayerChoiceContext choiceContext,
        ref Creature? target)
    {
        if (target != null || !ShouldTargetAllEnemies(__instance))
            return;

        target = __instance.CombatState?.HittableEnemies.FirstOrDefault();
    }

    private static bool OnAttackTargetingPrefix(
        AttackCommand __instance,
        Creature target,
        ref AttackCommand __result)
    {
        if (__instance.ModelSource is not CardModel card)
            return true;

        if (!ShouldTargetAllEnemies(card) || card.CombatState == null)
            return true;

        __result = __instance.TargetingAllOpponents(card.CombatState);
        return false;
    }
}
