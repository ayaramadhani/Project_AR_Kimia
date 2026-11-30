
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

    // Identitas elemen untuk objek virtual
    private ElementSO elementData;

    private Camera Cam => arCamera != null
        ? arCamera
        : (Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>());

    private void Awake()
    {
        CacheOwnershipAndOrigin();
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

    public void ResetToInitialLocalPosition()
    {
        if (hasInitialLocalPosition)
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
    }

    public void OnDrag(PointerEventData eventData)
    {
        Camera cam = Cam;
        if (cam == null) return;

        Ray ray = cam.ScreenPointToRay(eventData.position);

        if (dragPlane.Raycast(ray, out float enter))
            transform.position = ray.GetPoint(enter) + grabOffset;

        if (ARDropZone.Instance != null)
        {
            ARDropZone.Instance.SetHighlight(
                ARDropZone.Instance.Contains(eventData.position)
            );
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        var zone = ARDropZone.Instance;
        if (zone == null) return;

        zone.SetHighlight(false);

        if (!zone.Contains(eventData.position))
            return;

        onDroppedOnPanel?.Invoke(gameObject);

        // Model dari marker hanya dikembalikan ke posisi awal.
        if (isMarkerOwned)
        {
            ResetToInitialLocalPosition();
            return;
        }

        // Model virtual harus dihapus dan kuantitasnya dikurangi.
        DropVisualSpawner spawner = FindAnyObjectByType<DropVisualSpawner>();

        if (spawner != null &&
            spawner.RemoveSpawnedVisual(gameObject, out ElementSO element))
        {
            if (ElementCombinationManager.Instance != null)
            {
                ElementCombinationManager.Instance.RemoveOneManualQuantity(element);
            }

            return;
        }

        if (destroyOnDrop)
            Destroy(gameObject);
    }
}
