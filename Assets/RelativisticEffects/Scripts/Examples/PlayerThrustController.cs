
using Unity.Mathematics;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Class that demonstrates how to control an object in both a <see cref="RelativisticSystem"/> and
    /// a <see cref="PhysicsRegion"/>, and how to use <see cref="PhysicsRegionAware"/> methods.
    /// </summary>
    [RequireComponent(typeof(VisitorPhysics))]
    public class PlayerThrustController : PhysicsRegionAware
    {
        public RelativisticObject PlayerObject;
        public Transform ReferenceFrame;
        private VisitorPhysics _visitorPhysics;

        [Tooltip("Strength of force.")]
        public double ThrustMagnitude = 0.05;

        [Tooltip("If true the thrust will act like a force, if false it will act like an acceleration.")]
        public bool ScaleByBodyMass = true;

        [Tooltip("Angular acceleration when inside a physics region.")]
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

            if (_visitorPhysics.RelativisticBody != null)
            {
                _visitorPhysics.RelativisticBody.AddRelativeTorque(TurnSpeed * new Vector3(pitch, yaw, 0.0f), ForceMode.Acceleration);
                _visitorPhysics.RelativisticBody.AddForce(GetExternalForce4(false).SpaceF());
            }
        }



        protected override void WorldInstanceFixedUpdate()
        {
            var yaw = 0.0f;
            if (Input.GetKey(KeyCode.RightArrow)) yaw += 1.0f;
            if (Input.GetKey(KeyCode.LeftArrow)) yaw -= 1.0f;
            var pitch = 0.0f;
            if (Input.GetKey(KeyCode.UpArrow)) pitch += 1.0f;
            if (Input.GetKey(KeyCode.DownArrow)) pitch -= 1.0f;

            ReferenceFrame.transform.Rotate(180.0f * Time.fixedDeltaTime * new Vector3(pitch, yaw, 0.0f), Space.Self);

            PlayerObject.ExternalForce = GetExternalForce4();
        }



        public double4 GetExternalForce4(bool? scaleByBodyMass = null)
        {
            var massScale = 1.0;
            if (scaleByBodyMass ?? ScaleByBodyMass)
            {
                if (PlayerObject == null) return double4.zero;
                massScale = PlayerObject.Mass > 1e-12 ? PlayerObject.Mass : 1.0;
            }

            var basis = ReferenceFrame != null
                ? ReferenceFrame
                : (Camera.main != null ? Camera.main.transform : transform);

            var forward = 0.0f;
            if (Input.GetKey(KeyCode.W)) forward += 1.0f;
            if (Input.GetKey(KeyCode.S)) forward -= 1.0f;
            var right = 0.0f;
            if (Input.GetKey(KeyCode.D)) right += 1.0f;
            if (Input.GetKey(KeyCode.A)) right -= 1.0f;

            var up = 0f;
            if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Space)) up += 1f;
            if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftControl)) up -= 1f;

            var worldDir =
                basis.forward * forward +
                basis.right * right +
                basis.up * up;

            if (worldDir.sqrMagnitude < 1e-6f) return double4.zero;

            worldDir.Normalize();

            var force3 = new double3(worldDir.x, worldDir.y, worldDir.z) * (ThrustMagnitude * massScale);
            return new(0.0, force3.x, force3.y, force3.z);
        }
    }
}
