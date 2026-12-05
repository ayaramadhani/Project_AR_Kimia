using UnityEngine;
using UnityEngine.UI;

public class ARDropZone : MonoBehaviour
{
    public static ARDropZone Instance { get; private set; }

    [Header("Area drop (RectTransform panel kanan)")]
    [SerializeField] private RectTransform zoneRect;

    [Header("Opsional: objek highlight saat objek 3D di atas panel")]
    [SerializeField] private GameObject highlight;

    [Header("Animasi warna panel")]
    [Tooltip("Image background panel kanan (ElementSidebar). Kosongkan untuk mencoba Image di objek ini.")]
    [SerializeField] private Graphic panelGraphic;
    [Tooltip("Hitam = panel menggelap, putih = panel menerang.")]
    [SerializeField] private Color highlightColor = Color.black;
    [Range(0f, 1f)]
    [SerializeField] private float highlightStrength = 0.35f;
    [SerializeField] private float tintSpeed = 14f;

    [Header("Jarak canvas saat drag (agar objek 3D tampil di atas panel)")]
    [SerializeField] private float dragPlaneDistance = 1f;
    [SerializeField] private float idlePlaneDistance = 0.1f;

    private Canvas zoneCanvas;
    private Color baseColor = Color.white;
    private bool highlighted;

    private void Awake()
    {
        Instance = this;
        if (zoneRect == null) zoneRect = transform as RectTransform;
        zoneCanvas = zoneRect.GetComponentInParent<Canvas>();
        if (zoneCanvas != null) zoneCanvas = zoneCanvas.rootCanvas;

        if (panelGraphic == null) panelGraphic = GetComponent<Graphic>();
        if (panelGraphic != null) baseColor = panelGraphic.color;

        if (highlight != null) highlight.SetActive(false);
    }

    private void Start()
    {
        ApplyPlaneDistance(false);
    }

    private void OnDisable()
    {
        highlighted = false;
        if (panelGraphic != null) panelGraphic.color = baseColor;
    }

    private void Update()
    {
        if (panelGraphic == null) return;

        Color target = baseColor;
        if (highlighted)
        {
            target = Color.Lerp(baseColor, highlightColor, highlightStrength);
            target.a = baseColor.a;
        }

        float k = 1f - Mathf.Exp(-tintSpeed * Time.unscaledDeltaTime);
        panelGraphic.color = Color.Lerp(panelGraphic.color, target, k);
    }

    public bool Contains(Vector2 screenPos)
    {
        Camera cam = null;
        if (zoneCanvas != null && zoneCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            cam = zoneCanvas.worldCamera;

        return RectTransformUtility.RectangleContainsScreenPoint(zoneRect, screenPos, cam);
    }

    public void SetHighlight(bool on)
    {
        highlighted = on;
        if (highlight != null) highlight.SetActive(on);
    }

    // Dipanggil saat objek 3D mulai / selesai di-drag
    public void BeginObjectDrag() { ApplyPlaneDistance(true); }

    public void EndObjectDrag()
    {
        ApplyPlaneDistance(false);
        SetHighlight(false);
    }

    private void ApplyPlaneDistance(bool dragging)
    {
        if (zoneCanvas == null || zoneCanvas.renderMode != RenderMode.ScreenSpaceCamera)
            return;

        float idle = idlePlaneDistance;
        if (zoneCanvas.worldCamera != null)
            idle = Mathf.Max(idle, zoneCanvas.worldCamera.nearClipPlane * 2f);

        zoneCanvas.planeDistance = dragging ? dragPlaneDistance : idle;
    }
}