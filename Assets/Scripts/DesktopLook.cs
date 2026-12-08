using UnityEngine;
using UnityEngine.XR;

namespace StreetVR
{
    /// <summary>
    /// Mouse-drag fallback for looking around when no XR device/runtime is active.
    /// Disables itself automatically when a headset is present.
    /// </summary>
    public class DesktopLook : MonoBehaviour
    {
        public float sensitivity = 2.0f;
        public float minPitch = -80f;
        public float maxPitch = 80f;

        private float yaw;
        private float pitch;
        private bool initialized;

        private void Update()
        {
            if (XRSettings.isDeviceActive)
                return;

            if (!initialized)
            {
                Vector3 euler = transform.localEulerAngles;
                yaw = euler.y;
                pitch = euler.x;
                initialized = true;
            }

            if (Input.GetMouseButton(0))
            {
                yaw += Input.GetAxis("Mouse X") * sensitivity;
                pitch -= Input.GetAxis("Mouse Y") * sensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
                transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
            }
        }
    }
}
