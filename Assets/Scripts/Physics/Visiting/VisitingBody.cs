
using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;

namespace RelativisticEffectsInUnity
{
    [RequireComponent(typeof(RelativisticObject))]
    public class VisitingBody : MonoBehaviour
    {
        /// <summary>
        /// Body this visiting body is currently under the influence of
        /// </summary>
        public VisitableBody CurrentHost;

        /// <summary>
        /// Object that this follows when not visiting.
        /// </summary>
        public RelativisticObject SystemObject { get; private set; }

        /// <summary>
        /// The <see cref="GameObject"/> that this <see cref="VisitingBody"/> manages.
        /// Defaults to the <see cref="GameObject"/> this component is attached to.
        /// </summary>
        public GameObject FollowingObject;

        public bool CurrentlyVisiting => CurrentHost != null;
        private Action<VisitingBody, VisitableBody> _leaveCallback = null;

        /// <summary>
        /// True if this will automatically leave when outside of the <see cref="CurrentHost"/>'s visit radius.
        /// </summary>
        public bool AutoLeave = true;

        /// <summary>
        /// Invoked when visiting a <see cref="VisitableBody"/> before the <see cref="VisitableBody.VisitEvent"/>
        /// is invoked.
        /// </summary>
        public UnityEvent<VisitingBody, VisitableBody> VisitEvent;

        /// <summary>
        /// Invoked when leaving a <see cref="VisitableBody"/> before the <see cref="VisitableBody.LeaveEvent"/>
        /// is invoked.
        /// </summary>
        public UnityEvent<VisitingBody, VisitableBody> LeaveEvent;

        public VisitorPhysics VisitorPhysics { get; private set; } = null;

        /// <summary>World-scene instance. Follows the region instance through TransformSync.</summary>
        private RelativisticRigidbody WorldRigidbody => VisitorPhysics == null ? null : VisitorPhysics.RelativisticBody;

        /// <summary>Region-scene instance. Authoritative while visiting.</summary>
        private RelativisticRigidbody RegionRigidbody =>
            VisitorPhysics != null && VisitorPhysics.OtherInstance != null ? VisitorPhysics.OtherInstance.RelativisticBody : null;

        /// <summary>Host tetrad. Set at Visit, transported every system substep.</summary>
        public HostFrame Frame => _frame;
        private HostFrame _frame;

        /// <summary>Last committed system state while visiting. Source of tau accumulation.</summary>
        private PhaseState _last;



        private void Start()
        {
            if (FollowingObject == null)
            {
                FollowingObject = gameObject;
            }

            SystemObject = GetComponent<RelativisticObject>();
            VisitEvent ??= new();
            LeaveEvent ??= new();

            var vp = GetComponentInChildren<VisitorPhysics>();
            if (vp != null && vp.isActiveAndEnabled)
            {
                VisitorPhysics = vp;

                if (VisitorPhysics.RelativisticBody != null)
                {
                    VisitorPhysics.RelativisticBody.Mass = SystemObject.Mass;
                }
            }
        }



        private void FixedUpdate()
        {
            // State is written by RelativisticSystem each substep through StepState. Only the leave check runs here.
            if (AutoLeave && CurrentlyVisiting && CurrentHost.OutsideLeaveRadius(this))
            {
                Leave();
            }
        }



        // ---------------------------------------------------------------- system -> region

        public void Visit(VisitableBody body, Action<VisitingBody, VisitableBody> leaveCallback = null)
        {
            // Leave if already visiting
            if (AutoLeave && body.OutsideLeaveRadius(this)) return;
            Leave();

            var sys = body.Body.CurrentSystem;
            var metric = sys.Metric;
            var host = body.Body.CurrentState;
            var vis = SystemObject.CurrentState;

            // Host tetrad at the host event.
            var gH = metric.Covariant(host.q);
            var U = FrameTransfer.FourVelocity(gH, host.p.yzw, host.mass);
            var frame = FrameTransfer.BuildFrame(gH, U, body.BasisInSystem());

            // Visitor 4-velocity from the mass shell at the visitor event.
            var gV = metric.Covariant(vis.q);
            var uV = FrameTransfer.FourVelocity(gV, vis.p.yzw, vis.mass);

            // Move along the visitor worldline to the event simultaneous with the host in the host frame.
            var dx = new double4(0.0, vis.q.yzw - host.q.yzw);
            var hostFrameTime = -FrameTransfer.Inner(gH, dx, U);
            var gammaRel = -FrameTransfer.Inner(gH, uV, U);
            dx += (-hostFrameTime / gammaRel) * uV;

            // Identify tangent spaces by components, then restore g_H(u, u) = -1.
            if (!FrameTransfer.Renormalize(gH, uV, U, out var uH))
            {
                Debug.LogWarning($"{name}: no future-directed renormalization at host; entering at rest.");
                uH = U;
            }

            var x = new double3(
                FrameTransfer.Inner(gH, dx, frame.e1),
                FrameTransfer.Inner(gH, dx, frame.e2),
                FrameTransfer.Inner(gH, dx, frame.e3)) / body.SysLengthPerUnit;
            var uT = FrameTransfer.ToTetrad(gH, frame, uH);

            CurrentHost = body;
            SystemObject.CurrentSystem = sys;
            _frame = frame;
            _last = vis;
            _leaveCallback = leaveCallback;

            body.Visit(this);   // creates the region instance

            var regionRrb = RegionRigidbody;
            if (regionRrb != null)
            {
                regionRrb.Mass = SystemObject.Mass;

                // Place the region instance at x. Move the VisitorPhysics root so child offsets are kept.
                var delta = body.RegionWorldPosition(x) - regionRrb.Rb.position;
                VisitorPhysics.OtherInstance.transform.position += delta;
                Physics.SyncTransforms();

                // Set velocity on the region instance after Instantiate. Runtime velocity is not cloned.
                regionRrb.FourVelocity = new double4(uT.x, body.BasisToWorld(uT.yzw));
            }

            if (WorldRigidbody != null)
            {
                WorldRigidbody.Mass = SystemObject.Mass;
                WorldRigidbody.FourVelocity = new double4(uT.x, body.BasisToWorld(uT.yzw));
            }

            VisitEvent.Invoke(this, body);
        }



        // ---------------------------------------------------------------- region -> system

        /// <summary>
        /// Advances the committed state. Called by RelativisticSystem once per substep, after the region step.
        /// </summary>
        public PhaseState StepState(in PhaseState host, double dtCoord)
        {
            if (!CurrentlyVisiting) return SystemObject.CurrentState;
            _last = ComputeState(host, _last, dtCoord);
            return _last;
        }



        /// <summary>Current system state without committing it. Used by radius checks and Leave.</summary>
        public PhaseState OffsetFromVisiting()
        {
            if (!CurrentlyVisiting) return SystemObject.CurrentState;
            var host = CurrentHost.Body.CurrentState;
            return ComputeState(host, _last, math.max(0.0, host.t - _last.t));
        }



        private PhaseState ComputeState(in PhaseState host, in PhaseState prev, double dtCoord)
        {
            var metric = SystemObject.CurrentSystem.Metric;
            var f = _frame;
            var rrb = RegionRigidbody;

            double3 x;
            double4 uT;
            if (rrb != null)
            {
                x = CurrentHost.RegionLocalPosition(rrb.Rb.position);
                var fv = rrb.FourVelocity;
                uT = new double4(fv.x, CurrentHost.WorldToBasis(fv.yzw));
            }
            else
            {
                // No region physics: the visitor is carried rigidly at its rendered offset, at rest in the host frame.
                x = CurrentHost.RegionLocalPosition(FollowingObject.transform.position);
                uT = new double4(1.0, 0.0, 0.0, 0.0);
            }

            var u0 = FrameTransfer.ComposeTetrad(f, uT);

            // Region-local position to a system event, then back along the visitor worldline to t = host t.
            var dq = CurrentHost.SysLengthPerUnit * (x.x * f.e1 + x.y * f.e2 + x.z * f.e3);
            var qV = host.q + dq;
            qV.yzw -= (u0.yzw / u0.x) * dq.x;
            qV.x = host.q.x;

            // Metric at the visitor event. Restore g_V(u, u) = -1, then lower with the same metric.
            var gV = metric.Covariant(qV);
            if (!FrameTransfer.Renormalize(gV, u0, f.U, out var u))
            {
                u = u0;
            }

            var m = SystemObject.Mass;
            var s = prev;
            s.q = qV;
            s.t = host.t;
            s.p = m * math.mul(gV, u);
            s.dtaudt = 1.0 / u.x;
            s.tau = prev.tau + dtCoord / u.x;
            s.mass = m;
            s.removed = 0;
            return s;
        }



        // ---------------------------------------------------------------- frame transport

        internal void TransportFrame(IMetric metric, in PhaseState prevHost, in PhaseState newHost, double dtCoord,
                                     VisitableBody.FrameTransportKind kind)
        {
            var g1 = metric.Covariant(newHost.q);
            var U1 = FrameTransfer.FourVelocity(g1, newHost.p.yzw, newHost.mass);

            switch (kind)
            {
                case VisitableBody.FrameTransportKind.Rebuild:
                    _frame = FrameTransfer.BuildFrame(g1, U1, CurrentHost.BasisInSystem());
                    break;

                case VisitableBody.FrameTransportKind.Carry:
                    _frame = FrameTransfer.Carry(g1, U1, _frame);
                    break;

                case VisitableBody.FrameTransportKind.ParallelTransport:
                    var g0 = metric.Covariant(prevHost.q);
                    var U0 = FrameTransfer.FourVelocity(g0, prevHost.p.yzw, prevHost.mass);
                    var dTau = 0.5 * (prevHost.dtaudt + newHost.dtaudt) * dtCoord;
                    _frame = FrameTransfer.Transport(metric, _frame, 0.5 * (prevHost.q + newHost.q), 0.5 * (U0 + U1),
                                                     dTau, g1, U1);
                    break;
            }
        }



        public void Leave()
        {
            if (CurrentlyVisiting)
            {
                SystemObject.PushState(OffsetFromVisiting());
                FollowingObject.transform.SetParent(SystemObject.transform);
                FollowingObject.transform.localPosition = Vector3.zero;
                var visiting = CurrentHost;
                CurrentHost = null;

                visiting.Leave(this);
                LeaveEvent.Invoke(this, visiting);
                _leaveCallback?.Invoke(this, visiting);
                _leaveCallback = null;
            }
        }
    }
}
