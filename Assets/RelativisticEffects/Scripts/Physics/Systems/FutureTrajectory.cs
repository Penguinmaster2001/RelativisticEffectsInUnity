
using System.Linq;
using UnityEngine;



namespace RelativisticEffectsInUnity
{
    [RequireComponent(typeof(LineRenderer))]
    public class FutureTrajectory : MonoBehaviour
    {
        public int Steps = 1000;
        public double Dt = 5.0;
        public int UpdateInterval = 10;
        public int NextUpdate = 0;

        public PhaseState[] Trajectory;
        private LineRenderer _lineRenderer;



        public void Start()
        {
            _lineRenderer = GetComponent<LineRenderer>();
        }



        public void UpdateLine()
        {
            var positions = Trajectory.Select(t => t.Position3).ToArray();
            _lineRenderer.positionCount = positions.Length;
            _lineRenderer.SetPositions(positions);
        }
    }
}
