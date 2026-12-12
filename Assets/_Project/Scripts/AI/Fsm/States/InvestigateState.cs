using UnityEngine;

namespace ShadowVale.AI.Fsm.States
{
    /// <summary>
    /// Hurry to the noise (or the last-seen spot while hunting), stand and look around for a while,
    /// then walk back to where he came from — his post, or the spot on his patrol.
    /// </summary>
    public sealed class InvestigateState : EnemyStateBase
    {
        private const float StoppedSqrSpeed = .0025f; // 5 cm/s

        public override void Tick(EnemyContext ctx, float deltaTime)
        {
            var m = ctx.Memory; var t = ctx.Tuning; var body = ctx.Body;
            if (ctx.Alerted)
            {
                if (m.SearchUntil <= 0)
                {
                    body.SetPace(t.InvestigatePace);
                    body.MoveToIfNew(m.InvestigatePoint);
                    if (body.HasArrived(t.InvestigateArriveDistance)) m.SearchUntil = ctx.Now + t.SearchSeconds;
                    body.Animate(true);
                    return;
                }
                body.Stop();
                body.Turn(Mathf.Sin(ctx.Now * 1.2f) * t.LookAroundDegreesPerSecond * deltaTime);
                body.Animate(true);
                if (ctx.Now < m.SearchUntil) return;
                // Nothing there: back to where he came from.
                m.AlertUntil = 0; m.SearchUntil = 0; m.Returning = true;
                body.SetPace(1f);
                return;
            }
            // Walking back.
            body.MoveToIfNew(m.ReturnPoint);
            // A guard with no loop must have come to a stop before he faces out again: the last steps to his post would
            // turn him back along his way and leave him looking aside (a stone lure left the sentry 62° off his watch).
            bool patrols = m.PatrolPoints != null && m.PatrolPoints.Length > 0;
            // Measured on the ground too: a finished path is asked for again every frame and never reports an arrival.
            var left = m.ReturnPoint - body.Position; left.y = 0f;
            bool arrived = patrols ? body.HasArrived(t.ReturnArriveDistance)
                : body.Velocity.sqrMagnitude < StoppedSqrSpeed
                    && (left.magnitude <= t.ReturnArriveDistance || body.HasArrived(t.ReturnArriveDistance));
            if (arrived)
            {
                m.Returning = false;
                body.Rotation = m.ReturnRotation;
                if (patrols) body.MoveTo(m.PatrolPoints[m.PatrolIndex]);
            }
            body.Animate(true);
        }
    }
}
