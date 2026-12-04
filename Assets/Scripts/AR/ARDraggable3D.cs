using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using ARKimia.Data;
using ARKimia.Gameplay;

[RequireComponent(typeof(Collider))]
public class ARDraggable3D : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Kamera AR")]
    [SerializeField] private Camera arCamera;

    [Header("Bidang gerak")]
    [SerializeField] private bool moveParallelToScreen = true;

    [Header("Saat dilepas di atas panel kanan")]
    [SerializeField] private bool destroyOnDrop = true;
    public UnityEvent<GameObject> onDroppedOnPanel;

    private Plane dragPlane;
    private Vector3 grabOffset;
    private Vector3 initialLocalPosition;
    private bool hasInitialLocalPosition;
    private bool isMarkerOwned;
    private bool wasOverZone;

    // Identitas elemen untuk objek virtual
    private ElementSO elementData;

    public bool IsDragging { get; private set; }
    public bool HasDragOffset { get; private set; }
    public Vector3 DragWorldPosition { get; private set; }

    private Camera Cam => arCamera != null
        ? arCamera
        : (Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>());

    private void Awake()
    {
        CacheOwnershipAndOrigin();
    }

    private void OnDisable()
    {
        IsDragging = false;
    }

    private void CacheOwnershipAndOrigin()
    {
        if (!hasInitialLocalPosition)
        {
            initialLocalPosition = transform.localPosition;
            hasInitialLocalPosition = true;
        }

        isMarkerOwned =
            GetComponentInParent<ARKimia.Tracking.ElementTargetHandler>() != null;
    }

    public void SetElementData(ElementSO element)
    {
        elementData = element;
    }

    public void CaptureInitialLocalPosition()
    {
        initialLocalPosition = transform.localPosition;
        hasInitialLocalPosition = true;
        isMarkerOwned = GetComponentInParent<ARKimia.Tracking.ElementTargetHandler>() != null;
    }

    public void ResetToInitialLocalPosition()
    {
        HasDragOffset = false;
        IsDragging = false;
        if (!hasInitialLocalPosition)
            return;

        transform.localPosition = initialLocalPosition;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        CacheOwnershipAndOrigin();

        Camera cam = Cam;
        if (cam == null) return;

        Vector3 normal = moveParallelToScreen
            ? -cam.transform.forward
            : Vector3.up;

        dragPlane = new Plane(normal, transform.position);

        Ray ray = cam.ScreenPointToRay(eventData.position);

        if (dragPlane.Raycast(ray, out float enter))
            grabOffset = transform.position - ray.GetPoint(enter);
        else
            grabOffset = Vector3.zero;

        IsDragging = true;
        DragWorldPosition = transform.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        Camera cam = Cam;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(eventData.position);

        if (dragPlane.Raycast(ray, out float enter))
        {
            Vector3 nextPos = ray.GetPoint(enter) + grabOffset;
            DragWorldPosition = nextPos;
            transform.position = nextPos;
        }

        if (ARDropZone.Instance != null)
        {
            bool over = ARDropZone.Instance.Contains(eventData.position);
            ARDropZone.Instance.SetHighlight(over);

            if (over && !wasOverZone && AudioManager.Instance != null)
                AudioManager.Instance.PlayDrop();

            wasOverZone = over;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        IsDragging = false;

        if (ARDropZone.Instance != null)
            ARDropZone.Instance.EndObjectDrag();
        
        var zone = ARDropZone.Instance;
        if (zone == null)
        {
            HasDragOffset = true;
            return;
        }

        zone.SetHighlight(false);

        if (!zone.Contains(eventData.position))
        {
            HasDragOffset = true;
            return;
        }

        onDroppedOnPanel?.Invoke(gameObject);

        // Suara saat objek AR dimasukkan ke panel kanan
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayDrop();

        if (isMarkerOwned)
        {
            var handler = GetComponentInParent<ARKimia.Tracking.ElementTargetHandler>();

            ResetToInitialLocalPosition();

            if (handler != null && ElementCombinationManager.Instance != null)
                ElementCombinationManager.Instance.RemovePhysicalElementFromCart(handler.ElementData);

            return;
        }

        var mgr = ElementCombinationManager.Instance;
        if (mgr != null && mgr.ActiveCompoundVisual == gameObject)
        {
            mgr.ClearActiveCompoundVisual();   // senyawa dari kartu: dibersihkan dengan rapi
            return;
        }

        DropVisualSpawner spawner = FindAnyObjectByType<DropVisualSpawner>();
        if (spawner != null && spawner.RemoveSpawnedVisual(gameObject, out ElementSO droppedElement))
        {
            if (ElementCombinationManager.Instance != null)
            {
                ElementCombinationManager.Instance.RemoveOneManualQuantity(droppedElement);
            }
            return;
        }

        if (destroyOnDrop)
        {
            if (ElementCombinationManager.Instance != null && elementData != null)
            {
                ElementCombinationManager.Instance.RemoveOneManualQuantity(elementData);
            }
            Destroy(gameObject);
        }
    }
}