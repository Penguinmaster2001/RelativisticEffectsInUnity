
using Unity.Mathematics;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Rigidbody whose authoritative state is the proper velocity u = p / (m c) in double precision.
    /// PhysX holds a derived, speed-capped copy w c. Changes PhysX makes to that copy (contacts, joints)
    /// are read back as impulses on u, so relativistic momentum m c u is exchanged in equal and opposite amounts.
    /// </summary>
    [RequireComponent(typeof(Rigidbody)), DisallowMultipleComponent]
    public class RelativisticRigidbody : PhysicsRegionAware
    {
        public enum VelocityChangeKind
        {
            /// <summary>Unity semantics: add dv to the coordinate velocity in the region frame.</summary>
            LabFrame,

            /// <summary>Rocket semantics: dv is measured in the body's instantaneous rest frame.</summary>
            RestFrame,

            /// <summary>Add dv / c to the proper velocity u directly. Matches the other modes only for v &lt;&lt; c.</summary>
            ProperVelocity,
        }

        public override PhysicsRegion.ActivationKind ActivationKind => PhysicsRegion.ActivationKind.OnlyRegion;

        /// <summary>Speed of light in region units per region second.</summary>
        public double C => SpeedOfLight;

        [SerializeField]
        private double mass = 1.0;

        /// <summary>Largest gamma PhysX sees. The state u is not limited by this value.</summary>
        private double PhysXMaxGamma => FrameTransfer.MaxGamma;

        public VelocityChangeKind VelocityChangeMode = VelocityChangeKind.LabFrame;

        /// <summary>Relative velocity change below which a PhysX change is treated as round-off, not a contact.</summary>
        [SerializeField, Min(0), Tooltip("Relative velocity change below which a PhysX change is treated as round-off, not a contact.")]
        private double ContactEpsilon = 1e-6;

        private Rigidbody _rb;
        private double3 _u;
        private bool _hasU;
        private Vector3 _vSet;
        private bool _hasVSet;
        private double3 _force;
        private double3 _dU;



        public Rigidbody Rb
        {
            get
            {
                if (_rb == null)
                {
                    _rb = GetComponent<Rigidbody>();
                    _rb.useGravity = false;
                    _rb.linearDamping = 0f;
                    _rb.maxLinearVelocity = 1e16f;
                }

                return _rb;
            }
        }

        public double Mass
        {
            get => mass;
            set
            {
                mass = math.max(value, 1e-12);
                Rb.mass = (float)mass;
            }
        }

        /// <summary>Proper velocity gamma * w, in units of c. Authoritative state.</summary>
        public double3 ProperVelocity
        {
            get
            {
                EnsureU();
                return _u;
            }
            set
            {
                _u = value;
                _hasU = true;
                Push();
            }
        }

        public double Gamma => math.sqrt(1.0 + math.lengthsq(ProperVelocity));

        /// <summary>Velocity relative to the host, in units of c. |w| &lt; 1 always. Not capped by PhysXMaxGamma.</summary>
        public double3 RelativeVelocity
        {
            get => ProperVelocity / Gamma;
            set => ProperVelocity = ProperFromRelative(value);
        }

        /// <summary>Velocity relative to the host in region units per second. Not capped by PhysXMaxGamma.</summary>
        public Vector3 LinearVelocity
        {
            get => (Vector3)(float3)(RelativeVelocity * C);
            set => RelativeVelocity = (double3)(float3)value / C;
        }

        /// <summary>Spatial momentum m c u in region units.</summary>
        public double3 Momentum => Mass * C * ProperVelocity;

        /// <summary>4-velocity in the host tetrad, (gamma, u), c = 1.</summary>
        public double4 FourVelocity
        {
            get
            {
                var u = ProperVelocity;
                return new double4(math.sqrt(1.0 + math.lengthsq(u)), u);
            }
            set => ProperVelocity = value.yzw;
        }

        public Vector3 AngularVelocity { get => Rb.angularVelocity; set => Rb.angularVelocity = value; }



        private void Awake()
        {
            Rb.mass = (float)mass;
        }



        private void OnValidate()
        {
            mass = math.max(mass, 1e-12);
            if (TryGetComponent(out Rigidbody rb)) rb.mass = (float)mass;
        }



        /// <summary>Re-pushes the state to PhysX with the current speed cap.</summary>
        public void ApplySpeedLimit()
        {
            Rb.maxLinearVelocity = 1e16f;
            if (_hasU) Push();
        }



        public void AddForce(Vector3 f, ForceMode forceMode = ForceMode.Force)
            => AddForce((double3)(float3)f, forceMode);



        public void AddForce(double3 f, ForceMode forceMode = ForceMode.Force)
        {
            switch (forceMode)
            {
                case ForceMode.Force:
                    _force += f;                                    // lab force: dp/dt = F
                    break;
                case ForceMode.Acceleration:
                    _force += f * Mass;
                    break;
                case ForceMode.Impulse:
                    _dU += f / (Mass * C);                          // dp = J
                    break;
                case ForceMode.VelocityChange:
                    ApplyVelocityChange(f / C);
                    break;
            }
        }



        public void AddRelativeTorque(Vector3 torque, ForceMode forceMode = ForceMode.Force)
            => Rb.AddRelativeTorque(torque, forceMode);



        public void PreStep(double dt)
        {
            AbsorbExternalChange();
            EnsureU();
            _u += _force * dt / (Mass * C) + _dU;
            _force = double3.zero;
            _dU = double3.zero;
            Push();
        }



        public void PostStep()
        {
            AbsorbExternalChange();
            Push();
        }



        private void ApplyVelocityChange(double3 dw)
        {
            EnsureU();
            switch (VelocityChangeMode)
            {
                case VelocityChangeKind.LabFrame:
                    _u = FrameTransfer.LabVelocityChange(_u, dw);
                    break;
                case VelocityChangeKind.RestFrame:
                    var l2 = math.lengthsq(dw);
                    const double max2 = 1.0 - 1e-12;
                    if (l2 > max2) dw *= math.sqrt(max2 / l2);
                    _u = FrameTransfer.BoostProper(_u, dw);
                    break;
                case VelocityChangeKind.ProperVelocity:
                    _u += dw;
                    break;
            }
            Push();
        }



        private void EnsureU()
        {
            if (_hasU) return;
            _u = ProperFromRelative((double3)(float3)Rb.linearVelocity / C);
            _hasU = true;
        }



        /// <summary>Writes the capped coordinate velocity to PhysX and records the written value.</summary>
        private void Push()
        {
            var w = _u / math.sqrt(1.0 + math.lengthsq(_u));
            var cap = math.sqrt(1.0 - 1.0 / (PhysXMaxGamma * PhysXMaxGamma));
            var l = math.length(w);
            if (l > cap) w *= cap / l;

            var v = (Vector3)(float3)(w * C);
            if (!Rb.isKinematic) Rb.linearVelocity = v;
            _vSet = v;
            _hasVSet = true;
        }



        /// <summary>
        /// Any difference between PhysX's velocity and the value written in Push came from PhysX
        /// (contact, joint, or a direct write to Rb.linearVelocity). PhysX applied impulse J = m dv,
        /// so the same J is applied to the relativistic momentum: du = dv / c.
        /// </summary>
        private void AbsorbExternalChange()
        {
            if (!_hasVSet || Rb.isKinematic) return;

            var dv = (double3)(float3)(Rb.linearVelocity - _vSet);
            var tol = ContactEpsilon * math.max(math.length((double3)(float3)_vSet), 1e-6 * C);
            if (math.lengthsq(dv) <= tol * tol) return;

            EnsureU();
            _u += dv / C;
        }



        private static double3 ProperFromRelative(double3 w)
        {
            const double max2 = 1.0 - 1e-12;
            var l2 = math.lengthsq(w);
            if (l2 > max2) w *= math.sqrt(max2 / l2);
            return w / math.sqrt(1.0 - math.lengthsq(w));
        }
    }
}
