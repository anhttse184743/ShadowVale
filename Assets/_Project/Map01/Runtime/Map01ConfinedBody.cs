using System;
using ShadowVale.AI.Contracts;
using UnityEngine;

namespace ShadowVale.Map01
{
    /// <summary>
    /// The body the shared FSM drives a Map 1 guard through: the guard's own NavMesh body, with every destination the
    /// brain picks passed through <see cref="Confine"/> first. The C3 commander's keeps him inside the command post's
    /// fence (a commander who finds no cover would otherwise close in on Nam, out into the forest). Null = anywhere.
    /// The controller's own moves (posts, cutscenes) go to the inner body and are not confined.
    /// </summary>
    public sealed class Map01ConfinedBody : IEnemyBody
    {
        private readonly IEnemyBody inner;
        public Func<Vector3, Vector3> Confine { get; set; }
        /// <summary>
        /// True while a take of his own holds him where he stands (the commander's throw, order, call and break-free,
        /// Map01CommanderActions): the brain's moves and turns wait. The last destination asked for meanwhile is kept and
        /// walked to on <see cref="ReleaseHold"/>.
        /// </summary>
        public Func<bool> Held { get; set; }
        private Vector3? pending;
        private bool IsHeld => Held != null && Held();

        public Map01ConfinedBody(IEnemyBody inner) { this.inner = inner; }

        private Vector3 Allowed(Vector3 destination) => Confine != null ? Confine(destination) : destination;

        public Vector3 Position => inner.Position;
        public Vector3 Forward => inner.Forward;
        public Vector3 Velocity => inner.Velocity;
        public bool FacesManually { get => inner.FacesManually; set => inner.FacesManually = value; }
        public Quaternion Rotation { get => inner.Rotation; set { if (!IsHeld) inner.Rotation = value; } }
        public float HealthFraction => inner.HealthFraction;
        public bool IsDead => inner.IsDead;
        public void MoveTo(Vector3 destination) { if (IsHeld) { pending = Allowed(destination); return; } inner.MoveTo(Allowed(destination)); }
        public void MoveToIfNew(Vector3 destination) { if (IsHeld) { pending = Allowed(destination); return; } inner.MoveToIfNew(Allowed(destination)); }
        public void Stop() => inner.Stop();
        public void Resume() { if (!IsHeld) inner.Resume(); }
        public bool HasArrived(float tolerance) => inner.HasArrived(tolerance);
        public void SetPace(float scale) => inner.SetPace(scale);
        public void Face(Vector3 point) { if (!IsHeld) inner.Face(point); }
        public void Turn(float degrees) { if (!IsHeld) inner.Turn(degrees); }

        /// <summary>A hold begins: he stops where he is (his path kept).</summary>
        public void BeginHold() { pending = null; inner.Stop(); }

        /// <summary>The hold is over: on along his path, or to the last destination the brain asked for while held.</summary>
        public void ReleaseHold()
        {
            inner.Resume();
            if (pending is Vector3 to) { pending = null; inner.MoveTo(to); }
        }
        public void Animate(bool moving) => inner.Animate(moving);
        public bool TrySampleReachable(Vector3 desired, float maxDistance, out Vector3 point)
        {
            if (!inner.TrySampleReachable(desired, maxDistance, out point)) return false;
            if (Confine == null) return true;
            // A point outside the bounds is not reachable for him: the peek and duck spots stay inside too.
            return (Confine(point) - point).sqrMagnitude < .01f;
        }
    }
}
