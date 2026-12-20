
using Unity.Mathematics;

namespace RelativisticEffectsInUnity
{
    public static class KerrInitialStateGenerator
    {
        public struct OrbitInitParams
        {
            public double BodyMass;
            public double RadiusR0;
            public double InclinationRad;
            public double AzimuthRad;
            public double SpeedScale;
            public double RadialSpeedOffset;
            public double StartTimeT;

            public override readonly string ToString()
                => $"OrbitInitParams(BodyMass: {BodyMass}, RadiusR0: {RadiusR0}, InclinationRad: {InclinationRad}, AzimuthRad: {AzimuthRad}, SpeedScale: {SpeedScale}, RadialSpeedOffset: {RadialSpeedOffset}, StartTimeT: {StartTimeT})";
        }



        public static bool TryCreateBoundInclinedState(
            in Kerr metric,
            in OrbitInitParams parms,
            out PhaseState state,
            out string reason)
        {
            state = default;
            reason = string.Empty;

            var M = math.max(metric.Mass, 1e-9);
            var a = metric.Spin;
            var m = math.max(parms.BodyMass, 1e-9);
            var r0 = parms.RadiusR0;
            var rPlus = M + math.sqrt(math.max(0.0, M * M - a * a));
            if (r0 <= rPlus)
            {
                reason = "RadiusR0 is inside the horizon.";
                return false;
            }

            // Start on the node (equator). Inclination tilts the velocity only.
            var R = math.sqrt(r0 * r0 + a * a);
            var rHat = new double3(math.cos(parms.AzimuthRad), math.sin(parms.AzimuthRad), 0.0);
            var phiHat = new double3(-rHat.y, rHat.x, 0.0);
            var zHat = new double3(0.0, 0.0, 1.0);
            var pos = R * rHat;

            // Prograde circular equatorial Kerr angular velocity dphi/dt.
            var omega = math.sqrt(M) / (r0 * math.sqrt(r0) + a * math.sqrt(M));
            var tangent = math.cos(parms.InclinationRad) * phiHat + math.sin(parms.InclinationRad) * zHat;
            var vel = parms.SpeedScale * omega * R * tangent + parms.RadialSpeedOffset * rHat;

            var q0 = new double4(parms.StartTimeT, pos);
            var g = metric.Metric(q0);
            var v4 = new double4(1.0, vel);
            var A = math.dot(v4, math.mul(g, v4));
            if (A >= -1e-9)
            {
                reason = $"Requested velocity is not timelike at this radius (A = {A:G4}).";
                return false;
            }

            var ut = 1.0 / math.sqrt(-A);
            var p0 = m * ut * math.mul(g, v4);
            var energy = -p0.x / m;
            if (energy >= 1.0)
            {
                reason = $"Specific energy E = {energy:F4} >= 1 (unbound).";
                return false;
            }

            state = new PhaseState
            {
                q = q0,
                p = p0,
                t = parms.StartTimeT,
                tau = 0.0,
                mass = m,
                dtaudt = 1.0 / ut
            };
            return true;
        }
    }
}
