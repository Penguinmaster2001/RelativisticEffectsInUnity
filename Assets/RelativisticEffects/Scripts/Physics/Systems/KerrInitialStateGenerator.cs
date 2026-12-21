using Unity.Mathematics;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Helper class for creating stable orbits in Kerr spacetime.
    /// </summary>
    public static class KerrInitialStateGenerator
    {
        public struct OrbitInitParams
        {
            public double BodyMass;
            public double RadiusR0;
            public double InclinationRad;
            public double AzimuthRad;
            public double LatitudeRad;
            public bool MovingSouth;
            public double SpeedScale;
            public double RadialSpeedOffset;
            public double StartTimeT;

            public override readonly string ToString()
                => $"OrbitInitParams(BodyMass: {BodyMass}, RadiusR0: {RadiusR0}, InclinationRad: {InclinationRad}, LatitudeRad: {LatitudeRad}, AzimuthRad: {AzimuthRad}, SpeedScale: {SpeedScale}, RadialSpeedOffset: {RadialSpeedOffset}, StartTimeT: {StartTimeT})";
        }



        public static bool TryCreateBoundInclinedState(
            in Kerr metric, in OrbitInitParams parms, out PhaseState state, out string reason)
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

            // Start position: latitude lat above the equatorial plane, longitude AzimuthRad.
            // Oblate spheroidal -> Kerr-Schild Cartesian (reduces to a sphere for a = 0).
            var lat = parms.LatitudeRad;
            var cosLat = math.cos(lat);
            var cosI = math.cos(parms.InclinationRad);
            if (cosLat < 1e-6 || math.abs(cosI) > cosLat + 1e-12)
            {
                reason = "Need |cos(inclination)| <= cos(latitude), i.e. |latitude| <= inclination (or pi - inclination).";
                return false;
            }

            var theta = 0.5 * math.PI - lat;
            var R = math.sqrt(r0 * r0 + a * a);
            var cosPhi = math.cos(parms.AzimuthRad);
            var sinPhi = math.sin(parms.AzimuthRad);
            var pos = new double3(R * math.sin(theta) * cosPhi, R * math.sin(theta) * sinPhi, r0 * math.cos(theta));

            // Local frame: east is prograde, north points toward +z along the sphere.
            var zHat = new double3(0.0, 0.0, 1.0);
            var rHat = math.normalize(pos);
            var east = new double3(-sinPhi, cosPhi, 0.0);
            var north = math.normalize(zHat - math.dot(zHat, rHat) * rHat);

            // Direction angle psi from east so the orbital plane has the requested inclination:
            // cos(i) = cos(psi) * cos(lat).
            var psi = math.acos(math.clamp(cosI / cosLat, -1.0, 1.0));
            var northSign = parms.MovingSouth ? -1.0 : 1.0;
            var tangent = math.cos(psi) * east + northSign * math.sin(psi) * north;

            // Circular-orbit angular velocity (exact for a = 0; an approximation for a != 0 off the equator).
            var omega = math.sqrt(M) / (r0 * math.sqrt(r0) + a * math.sqrt(M));
            var vel = parms.SpeedScale * omega * math.length(pos) * tangent + parms.RadialSpeedOffset * rHat;

            var q0 = new double4(parms.StartTimeT, pos);
            var g = metric.Covariant(q0);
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



        public static double3 Position(in Kerr metric, double r0, double latRad, double azRad)
        {
            var R = math.sqrt(r0 * r0 + metric.Spin * metric.Spin);
            var theta = 0.5 * math.PI - latRad;
            return new double3(R * math.sin(theta) * math.cos(azRad),
                               R * math.sin(theta) * math.sin(azRad),
                               r0 * math.cos(theta));
        }
    }
}
