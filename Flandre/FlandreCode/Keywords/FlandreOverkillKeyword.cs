using STS2RitsuLib.Interop.AutoRegistration;

namespace Flandre.Keywords;

// 注册 mod 关键词「超杀」，供遗物描述悬停提示与卡牌引用。
[RegisterOwnedCardKeyword("overkill")]
public sealed class FlandreOverkillKeyword;
