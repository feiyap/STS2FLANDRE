using MegaCrit.Sts2.Core.Entities.Creatures;

namespace Flandre.Cards;

/// <summary>
///     「复仇」关键词的共用判定：当前生命不超过最大生命的 50%。
/// </summary>
public static class FlandreVengeanceRules
{
    public const string KeywordId = "FLANDRE_KEYWORD_VENGEANCE";

    public static bool IsInVengeance(Creature creature) =>
        creature.MaxHp > 0 && creature.CurrentHp * 2 <= creature.MaxHp;
}
