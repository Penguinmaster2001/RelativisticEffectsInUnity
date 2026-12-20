
using Unity.Mathematics;
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    [RequireComponent(typeof(VisitorPhysics))]
    public class PlayerThrustController : PhysicsRegionAware
    {
        public RelativisticObject Body;
        public Transform ReferenceFrame;
        private VisitorPhysics _visitorPhysics;

        public double ThrustMagnitude = 0.05;
        public double VerticalThrustMagnitude = 0.03;
        public bool ScaleByBodyMass = true;

        public float TurnSpeed;
        public override PhysicsRegion.ActivationKind ActivationKind => PhysicsRegion.ActivationKind.Both;



        private void Start()
        {
            _visitorPhysics = GetComponent<VisitorPhysics>();
        }



        protected override void RegionInstanceFixedUpdate()
        {
            var yaw = Input.GetAxisRaw("Yaw");
            var pitch = Input.GetAxisRaw("Pitch");

            if (_visitorPhysics.Rigidbody != null)
            {
                _visitorPhysics.Rigidbody.AddRelativeTorque(TurnSpeed * new Vector3(pitch, yaw, 0.0f), ForceMode.Acceleration);
                _visitorPhysics.Rigidbody.AddForce(GetExternalForce4(false).SpaceF());
            }
        }



        protected override void WorldInstanceFixedUpdate()
        {
            var yaw = Input.GetAxisRaw("Yaw");
            var pitch = Input.GetAxisRaw("Pitch");

            ReferenceFrame.transform.Rotate(180.0f * Time.fixedDeltaTime * new Vector3(pitch, yaw, 0.0f), Space.Self);

            Body.ExternalForce = GetExternalForce4();
        }



        public double4 GetExternalForce4(bool? scaleByBodyMass = null)
        {
            var massScale = 1.0;
            if (scaleByBodyMass ?? ScaleByBodyMass)
            {
                if (Body == null) return double4.zero;
                massScale = Body.Mass > 1e-12 ? Body.Mass : 1.0;
            }

            var basis = ReferenceFrame != null
                ? ReferenceFrame
                : (Camera.main != null ? Camera.main.transform : transform);

            var forward = Input.GetAxisRaw("Vertical");
            var right = Input.GetAxisRaw("Horizontal");

            var up = 0f;
            if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Space)) up += 1f;
            if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftControl)) up -= 1f;

            var worldDir =
                basis.forward * forward +
                basis.right * right +
                basis.up * up;

            if (worldDir.sqrMagnitude < 1e-6f) return double4.zero;

            worldDir.Normalize();

            var mag = (Mathf.Abs(forward) > 0.01f || Mathf.Abs(right) > 0.01f)
                ? ThrustMagnitude
                : VerticalThrustMagnitude;


            var force3 = new double3(worldDir.x, worldDir.y, worldDir.z) * (mag * massScale);
            return new(0.0, force3.x, force3.y, force3.z);
        }
    }
}
