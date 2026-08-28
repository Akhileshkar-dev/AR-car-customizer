using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class HidePlaneAfterPlacement : MonoBehaviour
{
    private ARPlaneManager planeManager;

    void Awake()
    {
        planeManager = GetComponent<ARPlaneManager>();
    }

    public void HidePlanes()
    {
        foreach (ARPlane plane in planeManager.trackables)
        {
            ARPlaneMeshVisualizer visualizer =
                plane.GetComponent<ARPlaneMeshVisualizer>();

            if (visualizer != null)
            {
                visualizer.enabled = false;
            }
        }
    }
}