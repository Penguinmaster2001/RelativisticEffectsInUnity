using Unity.Mathematics;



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
        var r0 = math.max(parms.RadiusR0, 2.0 * M);

        var theta0 = 0.5 * math.PI - parms.InclinationRad;
        var sinTheta = math.sin(theta0);
        var cosTheta = math.cos(theta0);
        var sinPhi = math.sin(parms.AzimuthRad);
        var cosPhi = math.cos(parms.AzimuthRad);

        var sqrtR2A2 = math.sqrt(math.max(0.0, r0 * r0 + a * a));

        var pos3 = new double3(
            sqrtR2A2 * sinTheta * cosPhi,
            sqrtR2A2 * sinTheta * sinPhi,
            r0 * cosTheta
        );
        var q0 = new double4(parms.StartTimeT, pos3.x, pos3.y, pos3.z);

        // Tangential speed scale using a conservative bound reference speed
        var safeDenom = math.max(r0 - 2.0 * M, 0.5 * M);
        var vMag = parms.SpeedScale * math.sqrt(M / safeDenom);

        // Build an orthonormal basis (rHat, u1, u2) so inclination never leaks radial velocity
        var rLen = math.length(pos3);
        var rHat = rLen > 1e-9 ? pos3 / rLen : new double3(1.0, 0.0, 0.0);

        var refAxis = math.abs(math.dot(rHat, new double3(0.0, 0.0, 1.0))) > 0.95
            ? new double3(1.0, 0.0, 0.0)
            : new double3(0.0, 0.0, 1.0);

        var u1 = math.normalize(math.cross(refAxis, rHat));
        var u2 = math.cross(rHat, u1);

        var cosInc = math.cos(parms.InclinationRad);
        var sinInc = math.sin(parms.InclinationRad);
        var tangentHat = math.normalize(cosInc * u1 + sinInc * u2);

        var vel3 = vMag * tangentHat + parms.RadialSpeedOffset * rHat;

        var g = metric.Metric(q0);
        var v4 = new double4(1.0, vel3.x, vel3.y, vel3.z);

        // A = g_uv * (1, v^i) * (1, v^j) < 0 for a timelike worldline
        var gv = math.mul(g, v4);
        var A = math.dot(v4, gv);

        if (A >= -1e-9)
        {
            reason = $"Requested velocity is too fast for a timelike state at this radius (A = {A:G4}).";
            return false;
        }

        var ut = 1.0 / math.sqrt(-A);
        var uContra = ut * v4;
        var p0 = m * math.mul(g, uContra);

        // Specific energy E = -u_t = -p_t / m; require E < 1 for bound orbits
        var specificEnergy = -p0.x / m;
        if (specificEnergy >= 1.0)
        {
            reason = $"Orbit has specific energy E = {specificEnergy:F4} >= 1 (unbound/escaping).";
            return false;
        }

        state = new PhaseState
        {
            q = q0,
            p = p0,
            t = parms.StartTimeT,
            tau = 0.0,
            mass = m
        };

        return true;
    }
}
