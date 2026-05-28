using STS2RitsuLib.Interop.AutoRegistration;

namespace Flandre.Keywords;

// 注册 mod 关键词「复仇」，供卡牌描述悬停提示与效果判定说明。
[RegisterOwnedCardKeyword("vengeance")]
public sealed class FlandreVengeanceKeyword;
