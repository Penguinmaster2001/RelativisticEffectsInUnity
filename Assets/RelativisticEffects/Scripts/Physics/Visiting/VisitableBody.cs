
using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;

namespace RelativisticEffectsInUnity
{
    [RequireComponent(typeof(RelativisticObject))]
    public class VisitableBody : MonoBehaviour
    {
        public enum FrameTransportKind
        {
            /// <summary>Rebuild the frame from Basis every step. Axes stay aligned with the coordinate axes.</summary>
            Rebuild,

            /// <summary>Re-orthonormalize the previous frame against the new host 4-velocity. Removes boosts only.</summary>
            Carry,

            /// <summary>Fermi-Walker transport along the host worldline. Axes stay fixed relative to gyroscopes.</summary>
            ParallelTransport,
        }

        

        /// <summary>Radius in system coordinate units.</summary>
        public float VisitRadius;
        public float VisitLeaveBuffer;

        /// <summary>Speed of light in region units (Unity world units) per region second.</summary>
        public double SpeedOfLight = 1000.0;

        /// <summary>Optional. Region axes are this transform's axes. If null, region axes are the Unity world axes.</summary>
        public Transform Basis;

        public FrameTransportKind FrameTransport = FrameTransportKind.ParallelTransport;

        public RelativisticObject Body { get; private set; }
        public PhysicsRegion Physics;
        public List<VisitingBody> Visitors = new();

        public UnityEvent<VisitingBody, VisitableBody> VisitEvent;
        public UnityEvent<VisitingBody, VisitableBody> LeaveEvent;



        // ---------------------------------------------------------------- unit mapping

        /// <summary>
        /// S_x: system coordinate length per region unit. Region instances live in Unity world space, and
        /// system coordinates are the system transform's local space, so S_x = 1 / (system scale).
        /// Assumes uniform scale on the system transform.
        /// </summary>
        public double SysLengthPerUnit
        {
            get
            {
                var sys = Body != null ? Body.CurrentSystem : null;
                if (sys == null) return 1.0;
                return 1.0 / sys.transform.lossyScale.x;
            }
        }

        /// <summary>S_t: system time per region second. Fixed by c = 1 in the system: S_t = c_R * S_x.</summary>
        public double SysTimePerSecond => SpeedOfLight * SysLengthPerUnit;

        /// <summary>Region seconds per real second when the clock is tied to this host.</summary>
        public double RegionSecondsPerRealSecond(SimulationClockDriver driver)
            => driver.BaseTimeScale * driver.TimeWarp / SysTimePerSecond;



        // ---------------------------------------------------------------- region-local coordinates

        private Quaternion BasisRotation => Basis != null ? Basis.rotation : Quaternion.identity;

        /// <summary>World position of the region-local origin, in the region scene.</summary>
        public Vector3 RegionOrigin =>
            Physics != null && Physics.RegionRootInstance != null
                ? Physics.RegionRootInstance.transform.position
                : transform.position;

        /// <summary>Basis axes as columns, in Unity world components. Identity when Basis is null.</summary>
        private double3x3 BasisMatrix =>
            Basis != null ? (double3x3)new float3x3((quaternion)Basis.rotation) : double3x3.identity;

        /// <summary>Unity world vector to basis components.</summary>
        public double3 WorldToBasis(double3 v) => math.mul(math.transpose(BasisMatrix), v);

        /// <summary>Basis components to Unity world vector.</summary>
        public double3 BasisToWorld(double3 v) => math.mul(BasisMatrix, v);

        public double3 RegionLocalPosition(Vector3 worldPosition)
            => WorldToBasis((double3)(float3)(worldPosition - RegionOrigin));

        public Vector3 RegionWorldPosition(double3 local) => RegionOrigin + (Vector3)(float3)BasisToWorld(local);

        /// <summary>Region axes in system coordinate components. Column i = axis i.</summary>
        public double3x3 BasisInSystem()
        {
            var sys = Body != null ? Body.CurrentSystem : null;
            var r = BasisRotation;
            double3 Axis(Vector3 a)
            {
                var w = r * a;
                return sys != null ? (double3)(float3)sys.transform.InverseTransformDirection(w) : (double3)(float3)w;
            }
            return new double3x3(Axis(Vector3.right), Axis(Vector3.up), Axis(Vector3.forward));
        }



        private void Start()
        {
            Body = GetComponent<RelativisticObject>();
            VisitEvent ??= new();
            LeaveEvent ??= new();

            if (!TryGetComponent(out Physics) || !Physics.TryInitialize())
            {
                Physics = null;
            }
        }



        /// <summary>
        /// Called once per system substep, after the system integrator.
        /// Transports visitor frames from prevHost to newHost, then advances the region by the host proper time.
        /// </summary>
        public void AdvanceRegion(double dtCoord, in PhaseState prevHost, in PhaseState newHost, IMetric metric)
        {
            foreach (var visitor in Visitors)
            {
                visitor.TransportFrame(metric, prevHost, newHost, dtCoord, FrameTransport);
            }

            if (Physics != null)
            {
                var dTau = 0.5 * (prevHost.dtaudt + newHost.dtaudt) * dtCoord;
                // Time can flow backward, but Unity does not support this.
                Physics.Simulate(Math.Abs(dTau / SysTimePerSecond));
            }
        }



        public bool WithinEnterRadius(VisitingBody body)
            => math.distance(body.OffsetFromVisiting().q.Space(), Body.CurrentState.q.Space()) < VisitRadius - VisitLeaveBuffer;



        public bool OutsideLeaveRadius(VisitingBody body)
            => math.distance(body.OffsetFromVisiting().q.Space(), Body.CurrentState.q.Space()) > VisitRadius + VisitLeaveBuffer;



        public void Visit(VisitingBody body)
        {
            if (Physics != null && body.VisitorPhysics != null)
            {
                Physics.Add(body.VisitorPhysics);
            }
            Visitors.Add(body);
            VisitEvent.Invoke(body, this);
        }



        public void Leave(VisitingBody body)
        {
            LeaveEvent.Invoke(body, this);
            Visitors.Remove(body);
            if (Physics != null && body.VisitorPhysics != null)
            {
                Physics.Remove(body.VisitorPhysics);
            }
        }



        private void OnDrawGizmos()
        {
            Gizmos.color = Color.azure;
            Gizmos.DrawWireSphere(transform.position, VisitRadius);
        }
    }
}
