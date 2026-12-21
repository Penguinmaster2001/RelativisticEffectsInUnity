
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Spin and Mass parameters for the central body in a <see cref="RelativisticSystem"/>. In geometric units.
    /// </summary>
    public class CentralBody : MonoBehaviour
    {
        [Min(0)]
        public double Mass;

        /// <summary>
        /// Keep magnitude below <see cref="Mass"/> for physically realistic system.
        /// </summary>
        public double Spin;



        private const int latitudeLines = 12;
        private const int segmentsPerLine = 64;



        public Kerr Metric => new(Mass, Spin);



        private void OnDrawGizmos()
        {
            if (Mass <= 0) return;

            DrawEventHorizon();
            DrawErgosphere();
        }



        private void DrawEventHorizon()
        {
            double a = Spin;
            if (System.Math.Abs(a) > Mass)
                return;

            double rPlus = Mass + System.Math.Sqrt(Mass * Mass - a * a);
            float equatorialRadius =
                (float)System.Math.Sqrt(rPlus * rPlus + a * a);
            float polarRadius = (float)rPlus;

            Gizmos.color = Color.cyan;

            // Latitude rings
            for (int lat = 0; lat <= latitudeLines; lat++)
            {
                float theta = Mathf.PI * lat / latitudeLines;
                DrawRing(theta, equatorialRadius, polarRadius);
            }

            // Longitude curves
            for (int lon = 0; lon < latitudeLines; lon++)
            {
                float phi = Mathf.PI * lon / latitudeLines;
                DrawMeridian(phi, equatorialRadius, polarRadius);
            }
        }



        void DrawRing(float theta, float rx, float rz)
        {
            Vector3 previous = Point(theta, 0, rx, rz);
            for (int i = 1; i <= segmentsPerLine; i++)
            {
                float phi = 2f * Mathf.PI * i / segmentsPerLine;
                Vector3 next = Point(theta, phi, rx, rz);
                Gizmos.DrawLine(transform.TransformPoint(previous),
                                transform.TransformPoint(next));
                previous = next;
            }
        }



        void DrawMeridian(float phi, float rx, float rz)
        {
            Vector3 previous = Point(0, phi, rx, rz);
            for (int i = 1; i <= segmentsPerLine / 2; i++)
            {
                float theta = Mathf.PI * i / (segmentsPerLine / 2);
                Vector3 next = Point(theta, phi, rx, rz);
                Gizmos.DrawLine(transform.TransformPoint(previous),
                                transform.TransformPoint(next));
                previous = next;
            }
        }



        static Vector3 Point(float theta, float phi, float rx, float rz)
        {
            return new Vector3(
                rx * Mathf.Sin(theta) * Mathf.Cos(phi),
                rx * Mathf.Sin(theta) * Mathf.Sin(phi),
                rz * Mathf.Cos(theta)
            );
        }



        void DrawErgosphere()
        {
            double a = Spin;
            double m = Mass;

            Gizmos.color = Color.orange;

            // Latitude rings
            for (int lat = 0; lat <= latitudeLines; lat++)
            {
                float theta = Mathf.PI * lat / latitudeLines;
                DrawErgoRing(theta, m, a);
            }

            int longitudeLines = latitudeLines * 2;
            for (int lon = 0; lon < longitudeLines; lon++)
            {
                float phi = 2f * Mathf.PI * lon / longitudeLines;
                DrawErgoMeridian(phi, m, a);
            }
        }



        Vector3 ErgospherePoint(float theta, float phi, double mass, double a)
        {
            double cosTheta = System.Math.Cos(theta);
            double r = mass + System.Math.Sqrt(
                mass * mass - a * a * cosTheta * cosTheta);

            double rho = System.Math.Sqrt(r * r + a * a) *
                         System.Math.Sin(theta);

            return new Vector3(
                (float)(rho * System.Math.Cos(phi)),
                (float)(rho * System.Math.Sin(phi)),
                (float)(r * cosTheta)
            );
        }



        void DrawErgoRing(float theta, double mass, double a)
        {
            Vector3 previous = ErgospherePoint(theta, 0f, mass, a);

            for (int i = 1; i <= segmentsPerLine; i++)
            {
                float phi = 2f * Mathf.PI * i / segmentsPerLine;
                Vector3 next = ErgospherePoint(theta, phi, mass, a);

                Gizmos.DrawLine(transform.TransformPoint(previous),
                                transform.TransformPoint(next));
                previous = next;
            }
        }



        void DrawErgoMeridian(float phi, double mass, double a)
        {
            int steps = segmentsPerLine / 2;
            Vector3 previous = ErgospherePoint(0f, phi, mass, a);

            for (int i = 1; i <= steps; i++)
            {
                float theta = Mathf.PI * i / steps;
                Vector3 next = ErgospherePoint(theta, phi, mass, a);

                Gizmos.DrawLine(transform.TransformPoint(previous),
                                transform.TransformPoint(next));
                previous = next;
            }
        }
    }
}
