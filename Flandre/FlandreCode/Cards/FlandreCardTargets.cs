using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using STS2RitsuLib.Combat.CardTargeting;

namespace Flandre.Cards;

/// <summary>
///     模组自定义卡牌目标类型注册。
/// </summary>
public static class FlandreCardTargets
{
    /// <summary>
    ///     单体目标：当前生命值并列最低的存活敌人之一（由玩家手动选择）。
    /// </summary>
    public static TargetType AnyLowestHpEnemy { get; private set; }

    public static void Register()
    {
        AnyLowestHpEnemy = CustomTargetType.RegisterSingleTargetType(
            Entry.ModId,
            "LOWEST_HP_ENEMY",
            IsLowestHpEnemy);
    }

    private static bool IsLowestHpEnemy(Creature creature)
    {
        if (creature is not { IsAlive: true, IsEnemy: true })
            return false;

        var enemies = creature.CombatState?.Enemies.Where(e => e.IsAlive).ToList();
        if (enemies == null || enemies.Count == 0)
            return false;

        var minHp = enemies.Min(e => e.CurrentHp);
        return creature.CurrentHp == minHp;
    }
}
