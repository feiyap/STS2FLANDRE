using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.MonsterMoves;

namespace Flandre.Monsters;

/// <summary>
///     内心的欲望：20 生命，不主动攻击，由 <see cref="Powers.FlandreInnerDesirePower" /> 驱动自爆与死亡效果。
/// </summary>
[RegisterMonster]
public sealed class FlandreInnerDesireMonster : ModMonsterTemplate
{
    private const int InitialHp = 20;

    public override int MinInitialHp => InitialHp;

    public override int MaxInitialHp => InitialHp;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var idle = new MoveState("IDLE_MOVE", IdleMove, new StunIntent());
        return ModMonsterMoveStateMachines.SingleMoveLoop(idle);
    }

    private static Task IdleMove(IReadOnlyList<Creature> _) => Task.CompletedTask;
}
