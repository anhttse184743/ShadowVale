using UnityEngine;

namespace ShadowVale.AI.Fsm.States
{
    /// <summary>
    /// Walks his patrol loop point to point; a guard with no loop holds his post. At each point he stands for
    /// that point's stop (<see cref="EnemyBlackboard.PatrolStops"/>, else the tuning's pause) facing that point's yaw
    /// (<see cref="EnemyBlackboard.PatrolYaws"/>, else as he came).
    /// </summary>
    public sealed class PatrolState : EnemyStateBase
    {
        public override void Tick(EnemyContext ctx, float deltaTime)
        {
            var m = ctx.Memory; var body = ctx.Body;
            if (ctx.Now < m.PatrolPauseUntil)
            {
                body.Stop(); body.Animate(false);
                if (!float.IsNaN(m.PatrolHoldYaw)) body.Face(body.Position + Quaternion.Euler(0f, m.PatrolHoldYaw, 0f) * Vector3.forward);
                return;
            }
            body.Resume();
            var points = m.PatrolPoints;
            if (points != null && points.Length > 0 && body.HasArrived(ctx.Tuning.PatrolArriveDistance))
            {
                int reached = m.PatrolIndex;
                m.PatrolIndex = (m.PatrolIndex + 1) % points.Length;
                body.MoveTo(points[m.PatrolIndex]);
                float stop = m.PatrolStops != null && reached < m.PatrolStops.Length && m.PatrolStops[reached] > 0f
                    ? m.PatrolStops[reached] : ctx.Tuning.PatrolPauseSeconds;
                m.PatrolHoldYaw = m.PatrolYaws != null && reached < m.PatrolYaws.Length ? m.PatrolYaws[reached] : float.NaN;
                if (stop > 0f) { m.PatrolPauseUntil = ctx.Now + stop; body.Stop(); }
            }
            body.Animate(true);
        }
    }
}
