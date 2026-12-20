
using Unity.Mathematics;
using UnityEngine;



[RequireComponent(typeof(Rigidbody))]
public class RelativisticRigidbody : PhysicsRegionAware
{
    public override PhysicsRegion.ActivationKind ActivationKind => PhysicsRegion.ActivationKind.OnlyRegion;
    public double C => SpeedOfLight;
    public double Gamma => 1.0 / math.sqrt(1.0 - math.lengthsq(RelativeVelocity));

    private Rigidbody _rb;
    public Rigidbody Rb
    {
        get
        {
            if (_rb == null)
            {
                _rb  = GetComponent<Rigidbody>();
                _rb.useGravity = false;
            }
            
            return _rb;
        }
    }
    private double3 _force;
    private double3 _dU;                       // direct change in u = p/m, in units of c



    [SerializeField]
    private double mass = 1.0;
    public double Mass
    {
        get => mass;
        set
        {
            mass = value;
            Rb.mass = (float)mass;
        }
    }

    /// <summary>
    /// Velocity relative to the host, in units of c. |w| &lt; 1 always.
    /// </summary>
    public double3 RelativeVelocity
    {
        get => FrameTransfer.ClampRelative((double3)(float3)Rb.linearVelocity / C);
        set => Rb.linearVelocity = (float3)(FrameTransfer.ClampRelative(value) * C);
    }

    /// <summary>
    /// Velocity relative to the host in Unity units/s (what the rigidbody holds).
    /// </summary>
    public Vector3 LinearVelocity
    {
        get => (float3)(RelativeVelocity * C);
        set => RelativeVelocity = (double3)(float3)value / C;
    }

    /// <summary>
    /// Proper velocity gamma*w, p/m in units of c.
    /// </summary>
    public double3 ProperVelocity => Gamma * RelativeVelocity;

    /// <summary>
    /// 4-velocity in the host's orthonormal tetrad, (gamma, gamma*w), c = 1.
    /// </summary>
    public double4 FourVelocity
    {
        get { var w = RelativeVelocity; var g = 1.0 / math.sqrt(1.0 - math.lengthsq(w)); return new double4(g, g * w); }
        set
        {
            var w = value.x > 1e-12 ? value.yzw / value.x : double3.zero;   // u.x = gamma > 0
            RelativeVelocity = w;
        }
    }

    public Vector3 AngularVelocity { get => Rb.angularVelocity; set => Rb.angularVelocity = value; }



    public void ApplySpeedLimit() =>
        Rb.maxLinearVelocity = (float)(C * math.sqrt(1.0 - 1.0 / (FrameTransfer.MaxGamma * FrameTransfer.MaxGamma)));



    public void AddForce(Vector3 f, ForceMode forceMode = ForceMode.Force)
    {
        switch (forceMode)
        {
            case ForceMode.Force:
                _force += (float3)f;
                break;
            case ForceMode.Acceleration:
                _force += (double3)(float3)f * Mass;
                break;
            case ForceMode.Impulse:
                _dU += (double3)(float3)f / Mass / C;
                break;
            case ForceMode.VelocityChange:
                var dv = (double3)(float3)f;
                _dU += dv / C;
                break;
        }
    }



    public void AddRelativeTorque(Vector3 torque, ForceMode forceMode = ForceMode.Force)
        => Rb.AddRelativeTorque(torque, forceMode);



    public void PreStep(double dt)
    {
        var w = RelativeVelocity;
        var u = Gamma * w + _force / Mass * dt / C + _dU;
        _force = double3.zero;
        _dU = double3.zero;
        RelativeVelocity = u / math.sqrt(1.0 + math.lengthsq(u));
    }



    public void PostStep() => RelativeVelocity = RelativeVelocity;
}