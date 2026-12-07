using UnityEngine;
using UnityEngine.UI;

namespace BornAfterTheEnd.Minimap
{
    public enum MinimapMaskShape
    {
        Square,
        Circle
    }

    /// <summary>
    /// Displays the MinimapCamera Render Texture inside a top-right RawImage with
    /// a decorative border and Square/Circle mask, avoiding HUD overlap.
    /// </summary>
    public class MinimapUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private RawImage minimapRawImage;
        [SerializeField] private Image maskImage;
        [SerializeField] private Image frameImage;
        [SerializeField] private MinimapCamera minimapCamera;

        [Header("Appearance")]
        [SerializeField] private MinimapMaskShape maskShape = MinimapMaskShape.Square;
        [SerializeField] private Sprite squareMaskSprite;
        [SerializeField] private Sprite squareFrameSprite;
        [SerializeField] private Sprite circleMaskSprite;
        [SerializeField] private Sprite circleFrameSprite;

        [Header("Optional Zoom Controls")]
        [SerializeField] private Button zoomInButton;
        [SerializeField] private Button zoomOutButton;
        [SerializeField] private float zoomStep = 1.5f;

        private void Awake()
        {
            HideLegacyStaticMinimap();
            BindRenderTexture();
            ApplyMaskShape();
            BindZoomButtons();
        }

        private void Start()
        {
            BindRenderTexture();
        }

        private void OnValidate()
        {
            ApplyMaskShape();
        }

        public void Configure(
            RawImage rawImage,
            Image maskImg,
            Image frameImg,
            MinimapCamera cam,
            Sprite sqMask,
            Sprite sqFrame,
            Sprite cirMask,
            Sprite cirFrame)
        {
            minimapRawImage = rawImage;
            maskImage = maskImg;
            frameImage = frameImg;
            minimapCamera = cam;
            squareMaskSprite = sqMask;
            squareFrameSprite = sqFrame;
            circleMaskSprite = cirMask;
            circleFrameSprite = cirFrame;
            BindRenderTexture();
            ApplyMaskShape();
        }

        /// <summary>Assigns optional zoom +/- UI buttons from editor setup.</summary>
        public void SetZoomButtons(Button zoomIn, Button zoomOut)
        {
            zoomInButton = zoomIn;
            zoomOutButton = zoomOut;
            BindZoomButtons();
        }

        private void BindZoomButtons()
        {
            if (!Application.isPlaying) return;

            if (zoomInButton != null)
            {
                zoomInButton.onClick.RemoveListener(HandleZoomInClicked);
                zoomInButton.onClick.AddListener(HandleZoomInClicked);
            }
            if (zoomOutButton != null)
            {
                zoomOutButton.onClick.RemoveListener(HandleZoomOutClicked);
                zoomOutButton.onClick.AddListener(HandleZoomOutClicked);
            }
        }

        private void HandleZoomInClicked()
        {
            if (minimapCamera != null)
                minimapCamera.AdjustZoom(-zoomStep);
        }

        private void HandleZoomOutClicked()
        {
            if (minimapCamera != null)
                minimapCamera.AdjustZoom(zoomStep);
        }

        /// <summary>Switches between Square and Circle minimap frames/masks.</summary>
        public void SetMaskShape(MinimapMaskShape shape)
        {
            maskShape = shape;
            ApplyMaskShape();
        }

        public void BindRenderTexture()
        {
            if (minimapCamera == null)
                minimapCamera = FindObjectOfType<MinimapCamera>();

            if (minimapCamera != null && minimapCamera.CameraComponent != null && minimapRawImage != null)
            {
                Texture rt = minimapCamera.CameraComponent.targetTexture;
                if (rt != null)
                {
                    rt.filterMode = FilterMode.Point;
                    minimapRawImage.texture = rt;
                }
            }
        }

        private void ApplyMaskShape()
        {
            bool circle = maskShape == MinimapMaskShape.Circle;
            if (maskImage != null)
            {
                Sprite targetMask = circle ? circleMaskSprite : squareMaskSprite;
                if (targetMask != null) maskImage.sprite = targetMask;
            }
            if (frameImage != null)
            {
                Sprite targetFrame = circle ? circleFrameSprite : squareFrameSprite;
                if (targetFrame != null) frameImage.sprite = targetFrame;
            }
        }

        private static void HideLegacyStaticMinimap()
        {
            // Keep existing static TopRight_Minimap inactive so the new live minimap never overlaps it
            GameObject legacy = GameObject.Find("TopRight_Minimap");
            if (legacy != null)
                legacy.SetActive(false);
        }
    }
}
