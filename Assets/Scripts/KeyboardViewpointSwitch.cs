using UnityEngine;

namespace StreetVR
{
    /// <summary>
    /// Editor / desktop test helper: press 1-3 to jump to a viewpoint, arrows to step.
    /// </summary>
    public class KeyboardViewpointSwitch : MonoBehaviour
    {
        public ViewpointManager manager;

        private void Update()
        {
            if (manager == null)
                return;

            if (Input.GetKeyDown(KeyCode.Alpha1)) manager.GoTo(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) manager.GoTo(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) manager.GoTo(2);
            if (Input.GetKeyDown(KeyCode.RightArrow)) manager.Next();
            if (Input.GetKeyDown(KeyCode.LeftArrow)) manager.Previous();
        }
    }
}
