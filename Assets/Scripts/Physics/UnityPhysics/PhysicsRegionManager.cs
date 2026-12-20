
using UnityEngine;

namespace RelativisticEffectsInUnity
{
    /// <summary>
    /// Changes the <see cref="Physics.simulationMode"/> for the world scene.
    /// Highly recommended to set to <see cref="SimulationMode.Script"/> for physics to be performant and work properly.
    /// </summary>
    public class PhysicsRegionManager : MonoBehaviour
    {
        public SimulationMode SimulationMode = SimulationMode.Script;



        private void Start()
        {
            Physics.simulationMode = SimulationMode;
        }
    }
}
