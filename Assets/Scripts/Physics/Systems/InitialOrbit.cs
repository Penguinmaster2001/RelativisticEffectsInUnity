
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    [RequireComponent(typeof(RelativisticObject))]
    public class InitialOrbit : MonoBehaviour
    {
        public double SpeedScale = 1.0;
        public double RadialSpeedOffset = 0.0;
        public double Mass = 0.1;



        public PhaseState InitialState()
        {
            var body = GetComponent<RelativisticObject>();
            if (body.CurrentSystem.Metric is Kerr kerr)
            {
                var xyR = Mathf.Sqrt(body.transform.localPosition.x*body.transform.localPosition.x
                    + body.transform.localPosition.y*body.transform.localPosition.y);
                if (KerrInitialStateGenerator.TryCreateBoundInclinedState(
                    kerr,
                    new()
                    {
                        BodyMass = Mass,
                        RadiusR0 = body.transform.localPosition.magnitude,
                        AzimuthRad = Mathf.Atan2(body.transform.localPosition.z, xyR),
                        RadialSpeedOffset = RadialSpeedOffset,
                        SpeedScale = SpeedScale,
                    },
                    out var state,
                    out var reason))
                {
                    return state;
                }

                Debug.LogError(reason);
            }

            return body.CurrentState;
        }
    }
}
