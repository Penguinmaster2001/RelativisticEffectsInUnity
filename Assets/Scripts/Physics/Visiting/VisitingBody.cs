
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
        public VisitableBody Visiting;

        /// <summary>
        /// Placeholder body for when this visiting body is not under the influence of any other body
        /// </summary>
        public RelativisticObject FreeBody { get; private set; }

        /// <summary>
        /// The <see cref="GameObject"/> that this <see cref="VisitingBody"/> manages
        /// </summary>
        public GameObject FollowingObject;

        public bool CurrentlyVisiting => Visiting != null;
        private Action<VisitingBody, VisitableBody> _leaveCallback = null;

        public bool AutoLeave = true;

        public UnityEvent<VisitingBody, VisitableBody> VisitEvent;
        public UnityEvent<VisitingBody, VisitableBody> LeaveEvent;

        public VisitorPhysics VisitorPhysics { get; private set; } = null;

        /// <summary>World-scene instance. Follows the region instance through TransformSync.</summary>
        private RelativisticRigidbody Rrb => VisitorPhysics == null ? null : VisitorPhysics.Rigidbody;

        /// <summary>Region-scene instance. Authoritative while visiting.</summary>
        private RelativisticRigidbody RegionRrb =>
            VisitorPhysics != null && VisitorPhysics.OtherInstance != null ? VisitorPhysics.OtherInstance.Rigidbody : null;

        /// <summary>Host tetrad. Set at Visit, transported every system substep.</summary>
        public HostFrame Frame => _frame;
        private HostFrame _frame;

        /// <summary>Last committed system state while visiting. Source of tau accumulation.</summary>
        private PhaseState _last;



        private void Start()
        {
            FreeBody = GetComponent<RelativisticObject>();
            VisitEvent ??= new();
            LeaveEvent ??= new();

            var vp = GetComponentInChildren<VisitorPhysics>();
            if (vp != null && vp.isActiveAndEnabled)
            {
                VisitorPhysics = vp;

                if (VisitorPhysics.Rigidbody != null)
                {
                    VisitorPhysics.Rigidbody.Mass = FreeBody.Mass;
                }
            }
        }



        private void FixedUpdate()
        {
            // State is written by RelativisticSystem each substep through StepState. Only the leave check runs here.
            if (AutoLeave && CurrentlyVisiting && Visiting.OutsideLeaveRadius(this))
            {
                Leave();
            }
        }



        // ---------------------------------------------------------------- system -> region

        public void Visit(VisitableBody body, Action<VisitingBody, VisitableBody> leaveCallback = null)
        {
            if (AutoLeave && body.OutsideLeaveRadius(this)) return;
            Leave();

            var sys = body.Body.CurrentSystem;
            var metric = sys.Metric;
            var host = body.Body.CurrentState;
            var vis = FreeBody.CurrentState;

            // Host tetrad at the host event.
            var gH = metric.Metric(host.q);
            var U = FrameTransfer.FourVelocity(gH, host.p.yzw, host.mass);
            var frame = FrameTransfer.BuildFrame(gH, U, body.BasisInSystem());

            // Visitor 4-velocity from the mass shell at the visitor event.
            var gV = metric.Metric(vis.q);
            var uV = FrameTransfer.FourVelocity(gV, vis.p.yzw, vis.mass);

            // Move along the visitor worldline to the event simultaneous with the host in the host frame.
            var dx = new double4(0.0, vis.q.yzw - host.q.yzw);
            var hostFrameTime = -FrameTransfer.Dot(gH, dx, U);
            var gammaRel = -FrameTransfer.Dot(gH, uV, U);
            dx += (-hostFrameTime / gammaRel) * uV;

            // Identify tangent spaces by components, then restore g_H(u, u) = -1.
            if (!FrameTransfer.Renormalize(gH, uV, U, out var uH))
            {
                Debug.LogWarning($"{name}: no future-directed renormalization at host; entering at rest.");
                uH = U;
            }

            var x = new double3(
                FrameTransfer.Dot(gH, dx, frame.e1),
                FrameTransfer.Dot(gH, dx, frame.e2),
                FrameTransfer.Dot(gH, dx, frame.e3)) / body.SysLengthPerUnit;
            var uT = FrameTransfer.ToTetrad(gH, frame, uH);

            Visiting = body;
            FreeBody.CurrentSystem = sys;
            _frame = frame;
            _last = vis;
            _leaveCallback = leaveCallback;

            body.Visit(this);   // creates the region instance

            var regionRrb = RegionRrb;
            if (regionRrb != null)
            {
                regionRrb.Mass = FreeBody.Mass;

                // Place the region instance at x. Move the VisitorPhysics root so child offsets are kept.
                var delta = body.RegionWorldPosition(x) - regionRrb.Rb.position;
                VisitorPhysics.OtherInstance.transform.position += delta;
                UnityEngine.Physics.SyncTransforms();

                // Set velocity on the region instance after Instantiate. Runtime velocity is not cloned.
                regionRrb.FourVelocity = new double4(uT.x, body.BasisToWorld(uT.yzw));
            }

            if (Rrb != null)
            {
                Rrb.Mass = FreeBody.Mass;
                Rrb.FourVelocity = new double4(uT.x, body.BasisToWorld(uT.yzw));
            }

            VisitEvent.Invoke(this, body);
        }



        // ---------------------------------------------------------------- region -> system

        /// <summary>
        /// Advances the committed state. Called by RelativisticSystem once per substep, after the region step.
        /// </summary>
        public PhaseState StepState(in PhaseState host, double dtCoord)
        {
            if (!CurrentlyVisiting) return FreeBody.CurrentState;
            _last = ComputeState(host, _last, dtCoord);
            return _last;
        }



        /// <summary>Current system state without committing it. Used by radius checks and Leave.</summary>
        public PhaseState OffsetFromVisiting()
        {
            if (!CurrentlyVisiting) return FreeBody.CurrentState;
            var host = Visiting.Body.CurrentState;
            return ComputeState(host, _last, math.max(0.0, host.t - _last.t));
        }



        private PhaseState ComputeState(in PhaseState host, in PhaseState prev, double dtCoord)
        {
            var metric = FreeBody.CurrentSystem.Metric;
            var f = _frame;
            var rrb = RegionRrb;

            double3 x;
            double4 uT;
            if (rrb != null)
            {
                x = Visiting.RegionLocalPosition(rrb.Rb.position);
                var fv = rrb.FourVelocity;
                uT = new double4(fv.x, Visiting.WorldToBasis(fv.yzw));
            }
            else
            {
                // No region physics: the visitor is carried rigidly at its rendered offset, at rest in the host frame.
                x = Visiting.RegionLocalPosition(FollowingObject.transform.position);
                uT = new double4(1.0, 0.0, 0.0, 0.0);
            }

            var u0 = FrameTransfer.ComposeTetrad(f, uT);

            // Region-local position to a system event, then back along the visitor worldline to t = host t.
            var dq = Visiting.SysLengthPerUnit * (x.x * f.e1 + x.y * f.e2 + x.z * f.e3);
            var qV = host.q + dq;
            qV.yzw -= (u0.yzw / u0.x) * dq.x;
            qV.x = host.q.x;

            // Metric at the visitor event. Restore g_V(u, u) = -1, then lower with the same metric.
            var gV = metric.Metric(qV);
            if (!FrameTransfer.Renormalize(gV, u0, f.U, out var u))
            {
                u = u0;
            }

            var m = FreeBody.Mass;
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
            var g1 = metric.Metric(newHost.q);
            var U1 = FrameTransfer.FourVelocity(g1, newHost.p.yzw, newHost.mass);

            switch (kind)
            {
                case VisitableBody.FrameTransportKind.Rebuild:
                    _frame = FrameTransfer.BuildFrame(g1, U1, Visiting.BasisInSystem());
                    break;

                case VisitableBody.FrameTransportKind.Carry:
                    _frame = FrameTransfer.Carry(g1, U1, _frame);
                    break;

                case VisitableBody.FrameTransportKind.ParallelTransport:
                    var g0 = metric.Metric(prevHost.q);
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
                FreeBody.PushState(OffsetFromVisiting());
                FollowingObject.transform.SetParent(FreeBody.transform);
                FollowingObject.transform.localPosition = Vector3.zero;
                var visiting = Visiting;
                Visiting = null;

                visiting.Leave(this);
                LeaveEvent.Invoke(this, visiting);
                _leaveCallback?.Invoke(this, visiting);
                _leaveCallback = null;
            }
        }
    }
}
