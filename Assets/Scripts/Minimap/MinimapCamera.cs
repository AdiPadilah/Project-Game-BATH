using UnityEngine;

namespace BornAfterTheEnd.Minimap
{
    /// <summary>
    /// Top-down orthographic camera that follows Aether from above for the minimap.
    /// Locks rotation so north is always up and ensures Main Camera ignores the Minimap layer.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MinimapCamera : MonoBehaviour
    {
        public const string MinimapLayerName = "Minimap";

        [Header("Follow Target")]
        [Tooltip("Leave empty to auto-find Aether by name 'Player_Aether' or tag 'Player'.")]
        [SerializeField] private Transform target;
        [SerializeField] private float cameraHeightZ = -10f;
        [SerializeField] private float followSmoothTime = 0f;

        [Header("Orthographic Zoom")]
        [SerializeField] private float zoom = 7.5f;
        [SerializeField] private float minZoom = 4.5f;
        [SerializeField] private float maxZoom = 18f;

        [Header("Optional Bounds")]
        [SerializeField] private bool clampToBounds = false;
        [SerializeField] private Vector2 minBounds = new Vector2(-51f, -12f);
        [SerializeField] private Vector2 maxBounds = new Vector2(35f, 12f);

        private Camera minimapCam;
        private RenderTexture fallbackRT;
        private Vector3 velocity;

        public Camera CameraComponent => minimapCam != null ? minimapCam : (minimapCam = GetComponent<Camera>());
        public float Zoom => zoom;

        private void Awake()
        {
            minimapCam = GetComponent<Camera>();
            ConfigureCameraSettings();
            FindTargetIfNeeded();
            ExcludeMinimapLayerFromMainCamera();
        }

        private void OnEnable()
        {
            if (minimapCam == null) minimapCam = GetComponent<Camera>();
            ConfigureCameraSettings();
            FindTargetIfNeeded();
            ExcludeMinimapLayerFromMainCamera();
        }

        private void OnDestroy()
        {
            if (fallbackRT != null)
            {
                fallbackRT.Release();
                Destroy(fallbackRT);
                fallbackRT = null;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
                FindTargetIfNeeded();

            if (minimapCam != null)
                minimapCam.orthographicSize = Mathf.Clamp(zoom, minZoom, maxZoom);

            // Never rotate the minimap camera so directions stay consistent
            transform.rotation = Quaternion.identity;

            if (target == null) return;

            Vector3 desired = new Vector3(target.position.x, target.position.y, cameraHeightZ);
            if (clampToBounds && minimapCam != null)
            {
                float halfH = minimapCam.orthographicSize;
                float halfW = halfH * minimapCam.aspect;
                float minX = minBounds.x + halfW;
                float maxX = maxBounds.x - halfW;
                float minY = minBounds.y + halfH;
                float maxY = maxBounds.y - halfH;
                desired.x = minX <= maxX ? Mathf.Clamp(desired.x, minX, maxX) : (minBounds.x + maxBounds.x) * 0.5f;
                desired.y = minY <= maxY ? Mathf.Clamp(desired.y, minY, maxY) : (minBounds.y + maxBounds.y) * 0.5f;
            }

            if (followSmoothTime > 0.001f)
            {
                Vector3 next = Vector3.SmoothDamp(transform.position, desired, ref velocity, followSmoothTime);
                next.z = cameraHeightZ;
                transform.position = next;
            }
            else
            {
                transform.position = desired;
            }
        }

        /// <summary>Sets the target Transform to follow (e.g. Player_Aether).</summary>
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        /// <summary>Sets the orthographic zoom size within [minZoom, maxZoom].</summary>
        public void SetZoom(float newZoom)
        {
            zoom = Mathf.Clamp(newZoom, minZoom, maxZoom);
            if (minimapCam != null)
                minimapCam.orthographicSize = zoom;
        }

        /// <summary>Adjusts the orthographic zoom by a delta amount.</summary>
        public void AdjustZoom(float delta)
        {
            SetZoom(zoom + delta);
        }

        private void ConfigureCameraSettings()
        {
            if (minimapCam == null) return;

            minimapCam.orthographic = true;
            minimapCam.orthographicSize = Mathf.Clamp(zoom, minZoom, maxZoom);
            minimapCam.clearFlags = CameraClearFlags.SolidColor;
            minimapCam.backgroundColor = new Color(0.043f, 0.024f, 0.082f, 1f);
            minimapCam.allowMSAA = false;

            // Render everything except UI (layer 5), and ensure Minimap layer is included
            int mask = ~(1 << 5);
            int mmLayer = LayerMask.NameToLayer(MinimapLayerName);
            if (mmLayer >= 0)
                mask |= (1 << mmLayer);
            minimapCam.cullingMask = mask;

            // Guarantee a sharp Point-filtered 256x256 RenderTexture if none is assigned in Inspector
            if (minimapCam.targetTexture == null)
            {
                fallbackRT = new RenderTexture(256, 256, 0, RenderTextureFormat.ARGB32)
                {
                    name = "MinimapRuntimeRT",
                    filterMode = FilterMode.Point,
                    useMipMap = false,
                    autoGenerateMips = false,
                    wrapMode = TextureWrapMode.Clamp
                };
                fallbackRT.Create();
                minimapCam.targetTexture = fallbackRT;
            }
            else
            {
                minimapCam.targetTexture.filterMode = FilterMode.Point;
            }
        }

        private void FindTargetIfNeeded()
        {
            if (target != null) return;

            GameObject named = GameObject.Find("Player_Aether");
            if (named != null)
            {
                target = named.transform;
                return;
            }

            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null)
                target = tagged.transform;
        }

        /// <summary>Makes sure the main gameplay camera never draws minimap-only icons or fog.</summary>
        public static void ExcludeMinimapLayerFromMainCamera()
        {
            int mmLayer = LayerMask.NameToLayer(MinimapLayerName);
            if (mmLayer < 0) return;

            Camera mainCam = Camera.main;
            if (mainCam != null)
                mainCam.cullingMask &= ~(1 << mmLayer);

            foreach (Camera cam in Camera.allCameras)
            {
                if (cam == null) continue;
                if (cam.GetComponent<MinimapCamera>() != null) continue;
                if (cam.gameObject.name == "FullMapCamera") continue;
                cam.cullingMask &= ~(1 << mmLayer);
            }
        }
    }
}
