
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Changes the <see cref="Physics.simulationMode"/> globally.
    /// Highly recommended to set to <see cref="SimulationMode.Script"/> for physics to be performant and work properly.
    /// </summary>
    public class PhysicsRegionManager : MonoBehaviour
    {
        public SimulationMode Mode = SimulationMode.Script;



        private void Start()
        {
            Physics.simulationMode = Mode;
        }
    }
}
