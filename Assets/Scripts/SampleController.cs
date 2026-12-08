using UnityEngine;
using UnityEngine.UI;

namespace StreetVR
{
    /// <summary>
    /// Desktop sample: mouse-drag look around a curved before/after street backdrop.
    /// </summary>
    public class SampleController : MonoBehaviour
    {
        public GameObject beforeScreen;
        public GameObject afterScreen;
        public Text label;
        public Transform view;

        public float sensitivity = 2.0f;
        public float minYaw = -45f;
        public float maxYaw = 45f;
        public float minPitch = -22f;
        public float maxPitch = 22f;

        private float yaw;
        private float pitch;

        private const string Hint = "按住鼠标左键拖动视角　·　按 1 看现状　·　按 2 看改造后";

        private void Start()
        {
            ShowAfter();
        }

        private void Update()
        {
            if (Input.GetMouseButton(0))
            {
                yaw += Input.GetAxis("Mouse X") * sensitivity;
                pitch -= Input.GetAxis("Mouse Y") * sensitivity;
                yaw = Mathf.Clamp(yaw, minYaw, maxYaw);
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

                if (view != null)
                    view.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            if (Input.GetKeyDown(KeyCode.Alpha1))
                ShowBefore();
            if (Input.GetKeyDown(KeyCode.Alpha2))
                ShowAfter();
        }

        public void ShowBefore()
        {
            if (beforeScreen != null) beforeScreen.SetActive(true);
            if (afterScreen != null) afterScreen.SetActive(false);
            if (label != null) label.text = "现状\n" + Hint;
        }

        public void ShowAfter()
        {
            if (beforeScreen != null) beforeScreen.SetActive(false);
            if (afterScreen != null) afterScreen.SetActive(true);
            if (label != null) label.text = "改造后\n" + Hint;
        }
    }
}
