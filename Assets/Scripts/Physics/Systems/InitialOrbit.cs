
using Unity.Mathematics;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    [RequireComponent(typeof(RelativisticObject))]
    public class InitialOrbit : MonoBehaviour
    {
        public double SpeedScale = 1.0;
        public double RadialSpeedOffset = 0.0;
        public double DesiredInclinationRad = 0.0;
        public bool MovingSouth = false;
        public double Mass = 0.1;



        public PhaseState InitialState()
        {
            var body = GetComponent<RelativisticObject>();
            var kerr = body.CurrentSystem.Metric;
            var p = body.transform.position.ToDouble3();
            var a = kerr.Spin;

            var w = math.lengthsq(p) - a * a;
            var r = math.sqrt(0.5 * (w + math.sqrt(w * w + 4.0 * a * a * p.z * p.z)));

            var azimuth = math.atan2(p.y, p.x);
            var lat = math.asin(math.clamp(p.z / r, -1.0, 1.0));
            var inc = math.max(DesiredInclinationRad, math.abs(lat));
            var orbitParams = new KerrInitialStateGenerator.OrbitInitParams()
            {
                BodyMass = Mass,
                RadiusR0 = r,
                AzimuthRad = azimuth,
                LatitudeRad = lat,
                InclinationRad = inc,
                MovingSouth = MovingSouth,
                SpeedScale = SpeedScale,
                RadialSpeedOffset = RadialSpeedOffset,
                StartTimeT = 0.0,
            };

            if (KerrInitialStateGenerator.TryCreateBoundInclinedState(kerr, orbitParams, out var state, out var reason))
            {
                return state;
            }

            Debug.LogError(reason);

            return body.CurrentState;
        }
    }
}
