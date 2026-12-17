
using System.Linq;
using UnityEngine;



public class FutureTrajectory : MonoBehaviour
{
    public int Steps = 100;
    public double Dt = 5.0;
    public int UpdateInterval = 10;
    public int NextUpdate = 0;



    public PhaseState[] Trajectory;
    public LineRenderer Line;



    public void UpdateLine()
    {
        var positions = Trajectory.Select(t => new Vector3((float)t.q[1], (float)t.q[2], (float)t.q[3])).ToArray();
        Line.SetPositions(positions);
    }
}
