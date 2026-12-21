using MegaCrit.Sts2.Core.Entities.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace Flandre.Powers;

/// <summary>
///     血腥夜愿：你的名字中有“打击”的牌改为指向所有敌人（由 <see cref="Cards.FlandreBloodyNightWishRules" /> 联动）。
/// </summary>
[RegisterPower]
public sealed class FlandreBloodyNightWishPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;
}
