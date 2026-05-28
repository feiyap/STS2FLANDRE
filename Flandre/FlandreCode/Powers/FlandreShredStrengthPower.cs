using Flandre.Cards.Basic;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Combat.Powers;
using STS2RitsuLib.Interop.AutoRegistration;

namespace Flandre.Powers;

/// <summary>
///     「撕碎」授予的本回合临时力量。
/// </summary>
[RegisterPower]
public sealed class FlandreShredStrengthPower : ModTemporaryAppliedPowerTemplate<FlandreShred, StrengthPower>;
