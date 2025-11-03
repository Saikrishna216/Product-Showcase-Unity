using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using DG.Tweening;

public class InputManager : MonoBehaviour
{
    [SerializeField] private Camera arCam;
    [SerializeField] private ARRaycastManager _raycastManager;
    [SerializeField] private GameObject crosshair;
    [SerializeField] private LayerMask interactableLayer = ~0;

    private List<ARRaycastHit> _hits = new List<ARRaycastHit>();
    private Pose pose;

    // ✅ Keep track of all furniture and currently selected one
    private List<GameObject> spawnedFurniture = new List<GameObject>();
    private GameObject selectedFurniture;

    void Update()
    {
#if UNITY_EDITOR
        return;
#endif
        CrosshairCalculation();

        if (Input.touchCount == 0) return;
        Touch touch = Input.GetTouch(0);

        if (touch.phase != TouchPhase.Began) return;
        if (IsPointerOverUI(touch)) return;

        Ray ray = arCam.ScreenPointToRay(touch.position);

        // 1️⃣ Check if user tapped on existing furniture
        if (Physics.Raycast(ray, out RaycastHit hitInfo, Mathf.Infinity, interactableLayer))
        {
            var fi = hitInfo.transform.GetComponent<FurnitureInteraction>();
            if (fi != null)
            {
                // Deselect old one
                if (selectedFurniture != null && selectedFurniture != fi.gameObject)
                {
                    var prev = selectedFurniture.GetComponent<FurnitureInteraction>();
                    if (prev != null) prev.SetSelected(false);
                }

                // Select new one
                selectedFurniture = fi.gameObject;
                fi.SetSelected(true);
                return;
            }
        }

        // 2️⃣ Otherwise, place a new furniture on plane
        if (_raycastManager.Raycast(touch.position, _hits, TrackableType.PlaneWithinPolygon))
        {
            pose = _hits[0].pose;
            GameObject prefab = DataHandler.Instance.GetFurniture();
            if (prefab == null) return;

            Vector3 originalScale = prefab.transform.localScale;
            GameObject placed = Instantiate(prefab, pose.position, pose.rotation);

            if (placed.GetComponent<FurnitureInteraction>() == null)
                placed.AddComponent<FurnitureInteraction>();

            placed.transform.localScale = Vector3.zero;
            placed.transform.DOScale(originalScale, 0.5f).SetEase(Ease.OutBack);

            spawnedFurniture.Add(placed);

            // Select this new one
            if (selectedFurniture != null)
            {
                var prev = selectedFurniture.GetComponent<FurnitureInteraction>();
                if (prev != null) prev.SetSelected(false);
            }

            selectedFurniture = placed;
            placed.GetComponent<FurnitureInteraction>().SetSelected(true);
        }
    }

    bool IsPointerOverUI(Touch touch)
    {
        PointerEventData eventData = new PointerEventData(EventSystem.current);
        eventData.position = touch.position;
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);
        return results.Count > 0;
    }

    void CrosshairCalculation()
    {
        Vector3 origin = arCam.ViewportToScreenPoint(new Vector3(0.5f, 0.5f, 0));
        Ray ray = arCam.ScreenPointToRay(origin);

        if (_raycastManager.Raycast(ray, _hits, TrackableType.PlaneWithinPolygon))
        {
            pose = _hits[0].pose;
            if (crosshair != null)
            {
                crosshair.transform.position = pose.position;
                crosshair.transform.eulerAngles = new Vector3(90, 0, 0);
            }
        }
    }

    // ✅ Function to remove the currently selected furniture
    public void DeleteSelected()
    {
        if (selectedFurniture != null)
        {
            spawnedFurniture.Remove(selectedFurniture);
            Destroy(selectedFurniture);
            selectedFurniture = null;
        }
    }

    // ✅ Optional: function to remove ALL furnitures
    public void ClearAll()
    {
        foreach (var obj in spawnedFurniture)
        {
            Destroy(obj);
        }
        spawnedFurniture.Clear();
        selectedFurniture = null;
    }
}
