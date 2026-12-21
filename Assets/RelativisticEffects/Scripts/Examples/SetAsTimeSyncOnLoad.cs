
using RelativisticEffectsInUnity;
using UnityEngine;




[RequireComponent(typeof(RelativisticObject))]
public class SetAsTimeSyncOnLoad : MonoBehaviour
{
    private void Start()
    {
        GetComponent<RelativisticObject>().SetAsTimeSync();
    }
}
