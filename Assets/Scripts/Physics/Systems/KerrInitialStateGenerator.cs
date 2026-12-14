
using UnityEngine;



public static class KerrInitialStateGenerator
{
    public struct OrbitInitParams
    {
        public float BodyMass;          // m
        public float RadiusR0;          // Boyer-Lindquist / ellipsoidal radius r0 (e.g. 10f * M)
        public float InclinationRad;    // angle relative to equatorial plane (0 = prograde equatorial)
        public float AzimuthRad;        // starting azimuthal angle phi0
        public float SpeedScale;        // eccentricity-like around ~1.0f (e.g. 0.85f .. 1.10f)
        public float RadialSpeedOffset; // radial velocity
        public float StartTimeT;        // initial coordinate time t0



        public override readonly string ToString()
            => $"OrbitInitParams(BodyMass: {BodyMass}, RadiusR0: {RadiusR0}, InclinationRad: {InclinationRad}, AzimuthRad: {AzimuthRad}, SpeedScale: {SpeedScale}, RadialSpeedOffset: {RadialSpeedOffset}, StartTimeT: {StartTimeT})";
    }

    

    /// <summary>
    /// Generates a mass-shell PhaseState for a bound, inclined orbit in Kerr-Schild coordinates.
    /// Returns false if the requested speed is superluminal (A >= 0) or unbound (-u_t >= 1).
    /// </summary>
    public static bool TryCreateBoundInclinedState(
        in Kerr metric,
        in OrbitInitParams parms,
        out PhaseState state,
        out string reason)
    {
        state = default;
        reason = string.Empty;
        bool success = true;

        var M = Mathf.Max(metric.Mass, 1e-6f);
        var a = metric.Spin;
        var m = Mathf.Max(parms.BodyMass, 1e-6f);
        var r0 = Mathf.Max(parms.RadiusR0, 1.01f * M);

        // Polar angle theta = pi/2 - inclination so inclination = 0 lies in the xy plane
        var theta0 = 0.5f * Mathf.PI - parms.InclinationRad;
        var sinTheta = Mathf.Sin(theta0);
        var cosTheta = Mathf.Cos(theta0);
        var sinPhi = Mathf.Sin(parms.AzimuthRad);
        var cosPhi = Mathf.Cos(parms.AzimuthRad);

        var r2PlusA2 = r0 * r0 + a * a;
        var sqrtR2A2 = Mathf.Sqrt(Mathf.Max(0.0f, r2PlusA2));

        // 1. Position in Kerr-Schild Cartesian coordinates
        var pos3 = new Vector3(
            sqrtR2A2 * sinTheta * cosPhi,
            sqrtR2A2 * sinTheta * sinPhi,
            r0 * cosTheta
        );
        var q0 = new Vector4(parms.StartTimeT, pos3.x, pos3.y, pos3.z);

        // 2. Tangential speed scale & inclined unit tangent direction
        var safeDenom = Mathf.Max(r0 - M, 0.1f * M);
        var vMag = parms.SpeedScale * Mathf.Sqrt(M / safeDenom);

        var rHat = pos3.magnitude > 1e-6f ? pos3.normalized : new Vector3(1.0f, 0.0f, 0.0f);
        var ePhi = new Vector3(-sinPhi, cosPhi, 0.0f);

        var cosInc = Mathf.Cos(parms.InclinationRad);
        var sinInc = Mathf.Sin(parms.InclinationRad);
        var crossTilt = Vector3.Cross(rHat, ePhi);
        var tangentRaw = cosInc * ePhi + sinInc * crossTilt;

        if (tangentRaw.sqrMagnitude < 1e-8f)
            tangentRaw = ePhi;

        var tangentHat = tangentRaw.normalized;
        var vel3 = vMag * tangentHat + parms.RadialSpeedOffset * rHat;

        // 3. Evaluate g_uv(q0) and solve g_uv * u^u * u^v = -1 for u^t
        // With u^u = u^t * (1, vx, vy, vz): A * (u^t)^2 = -1
        var g = metric.Metric(q0);

        var vx = vel3.x;
        var vy = vel3.y;
        var vz = vel3.z;

        var A =
            g.m00
            + 2.0f * (g.m01 * vx + g.m02 * vy + g.m03 * vz)
            + g.m11 * vx * vx + g.m22 * vy * vy + g.m33 * vz * vz
            + 2.0f * (g.m12 * vx * vy + g.m13 * vx * vz + g.m23 * vy * vz);

        if (A >= -1e-6f)
        {
            reason = "Requested velocity is too fast for a timelike state at this radius (A >= 0).";
            success =  false;
        }

        var ut = 1.0f / Mathf.Sqrt(-A);
        var uContra = new Vector4(ut, ut * vx, ut * vy, ut * vz);

        // 4. Lower index to get covariant momentum p_u = m * g_uv * u^v
        var p0 = m * (g * uContra);
        // var p0 = g * uContra;

        // Specific energy E = -u_t = -p_t / m; bound orbits in flat asymptotics have E < 1
        var specificEnergy = -p0.x / m;
        // var specificEnergy = -p0.x;
        if (specificEnergy >= 1.0f)
        {
            reason = $"Orbit has specific energy E = {specificEnergy:F3} >= 1 (unbound/escaping). Lower SpeedScale or increase RadiusR0.";
            success =  false;
        }

        state = new PhaseState
        {
            q = q0,
            p = p0,
            t = parms.StartTimeT,
            tau = 0.0f,
            mass = m
        };

        return success;
    }
}
