
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    public class CentralBody : MonoBehaviour
    {
        public double Mass;
        public double Spin;



        public Kerr Metric => new(Mass, Spin);
    }
}
