using UnityEngine;
using UnityEngine.UI;

namespace BornAfterTheEnd.Minimap
{
    /// <summary>
    /// Toggles a wide full-screen world map overlay when pressing the M key.
    /// Uses a second wider orthographic camera that stays disabled while closed.
    /// </summary>
    public class FullMapController : MonoBehaviour
    {
        [Header("Full Map References")]
        [SerializeField] private GameObject fullMapPanel;
        [SerializeField] private RawImage fullMapRawImage;
        [SerializeField] private Camera fullMapCamera;
        [SerializeField] private MinimapUI miniMapUI;

        [Header("Wide Camera View")]
        [SerializeField] private KeyCode toggleKey = KeyCode.M;
        [SerializeField] private Vector2 mapCenter = Vector2.zero;
        [SerializeField] private float fullMapOrthoSize = 13.5f;
        [SerializeField] private bool hideSmallMinimapWhenOpen = true;

        private bool isOpen;
        private RenderTexture fallbackRT;

        public bool IsOpen => isOpen;

        private void Awake()
        {
            ConfigureFullMapCamera();
            SetMapOpen(false);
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

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey))
            {
                SetMapOpen(!isOpen);
            }
            else if (isOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                SetMapOpen(false);
            }
        }

        public void Configure(
            GameObject panel,
            RawImage rawImage,
            Camera cam,
            MinimapUI smallMinimap,
            Vector2 center,
            float orthoSize)
        {
            fullMapPanel = panel;
            fullMapRawImage = rawImage;
            fullMapCamera = cam;
            miniMapUI = smallMinimap;
            mapCenter = center;
            fullMapOrthoSize = Mathf.Max(5f, orthoSize);
            ConfigureFullMapCamera();
        }

        public void SetMapOpen(bool open)
        {
            isOpen = open;
            if (fullMapPanel != null)
            {
                if (open)
                    fullMapPanel.transform.SetAsLastSibling();
                fullMapPanel.SetActive(open);
            }

            if (fullMapCamera != null)
                fullMapCamera.enabled = open;

            if (hideSmallMinimapWhenOpen && miniMapUI != null)
                miniMapUI.gameObject.SetActive(!open);
        }

        private void ConfigureFullMapCamera()
        {
            if (fullMapCamera == null) return;

            fullMapCamera.orthographic = true;
            fullMapCamera.orthographicSize = fullMapOrthoSize;
            fullMapCamera.transform.position = new Vector3(mapCenter.x, mapCenter.y, -10f);
            fullMapCamera.transform.rotation = Quaternion.identity;
            fullMapCamera.clearFlags = CameraClearFlags.SolidColor;
            fullMapCamera.backgroundColor = new Color(0.03f, 0.02f, 0.06f, 1f);
            fullMapCamera.allowMSAA = false;

            int mask = ~(1 << 5);
            int mmLayer = LayerMask.NameToLayer(MinimapCamera.MinimapLayerName);
            if (mmLayer >= 0)
                mask |= (1 << mmLayer);
            fullMapCamera.cullingMask = mask;

            if (fullMapCamera.targetTexture == null)
            {
                fallbackRT = new RenderTexture(512, 256, 0, RenderTextureFormat.ARGB32)
                {
                    name = "FullMapRuntimeRT",
                    filterMode = FilterMode.Point,
                    useMipMap = false,
                    autoGenerateMips = false,
                    wrapMode = TextureWrapMode.Clamp
                };
                fallbackRT.Create();
                fullMapCamera.targetTexture = fallbackRT;
            }
            else
            {
                fullMapCamera.targetTexture.filterMode = FilterMode.Point;
            }

            if (fullMapRawImage != null)
                fullMapRawImage.texture = fullMapCamera.targetTexture;
        }
    }
}
