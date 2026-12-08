using System.Collections.Generic;
using UnityEngine;

namespace StreetVR
{
    /// <summary>
    /// Switches between 3DoF panorama viewpoints and moves the XR Origin to the matching anchor.
    /// </summary>
    public class ViewpointManager : MonoBehaviour
    {
        [System.Serializable]
        public class Viewpoint
        {
            public string id;
            public GameObject panoramaRoot;
            public Transform anchor;
        }

        public List<Viewpoint> viewpoints = new List<Viewpoint>();
        public Transform xrOrigin;

        public int CurrentIndex { get; private set; } = -1;

        private void Start()
        {
            if (viewpoints.Count > 0)
                GoTo(0);
        }

        public void GoTo(int index)
        {
            if (index < 0 || index >= viewpoints.Count)
                return;

            for (int i = 0; i < viewpoints.Count; i++)
            {
                if (viewpoints[i].panoramaRoot != null)
                    viewpoints[i].panoramaRoot.SetActive(i == index);
            }

            CurrentIndex = index;

            if (xrOrigin != null && viewpoints[index].anchor != null)
            {
                Vector3 p = viewpoints[index].anchor.position;
                xrOrigin.position = new Vector3(p.x, xrOrigin.position.y, p.z);
            }
        }

        public void Next()
        {
            if (viewpoints.Count == 0) return;
            GoTo((CurrentIndex + 1) % viewpoints.Count);
        }

        public void Previous()
        {
            if (viewpoints.Count == 0) return;
            GoTo((CurrentIndex - 1 + viewpoints.Count) % viewpoints.Count);
        }
    }
}
