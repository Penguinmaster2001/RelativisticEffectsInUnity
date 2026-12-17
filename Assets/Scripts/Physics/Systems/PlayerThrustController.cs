
using Unity.Mathematics;
using UnityEngine;



public class PlayerThrustController : MonoBehaviour
{
    [Header("References")]
    public RelativisticBody Body;
    public Transform ReferenceFrame;

    [Header("Thrust Tuning")]
    public double ThrustMagnitude = 0.05;
    public double VerticalThrustMagnitude = 0.03;
    public bool ScaleByBodyMass = true;



    private void FixedUpdate()
    {
        var yaw = Input.GetAxisRaw("Yaw");
        var pitch = Input.GetAxisRaw("Pitch");

        Body.transform.Rotate(180.0f * Time.fixedDeltaTime * new Vector3(pitch, yaw, 0.0f), Space.Self);
    }



    public double4 GetExternalForce4()
    {
        if (Body == null) return double4.zero;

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

        var massScale = 1.0;
        if (ScaleByBodyMass)
        {
            double m = Body.Trajectory.Current.mass;
            massScale = m > 1e-12 ? m : 1.0;
        }

        var force3 = new double3(worldDir.x, worldDir.y, worldDir.z) * (mag * massScale);
        return new(0.0, force3.x, force3.y, force3.z);
    }
}
