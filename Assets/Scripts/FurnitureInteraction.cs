using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class FurnitureInteraction : MonoBehaviour
{
    private Camera arCam;
    private ARRaycastManager raycastManager;
    private List<ARRaycastHit> hits = new List<ARRaycastHit>();

    private bool isSelected = false;
    private bool isDragging = false;

    // tuning
    public float rotationSpeed = 1.0f;
    public float minScale = 0.2f;
    public float maxScale = 3.0f;

    private float initialPinchDistance;
    private Vector3 initialScale;

    void Start()
    {
        arCam = Camera.main;
        raycastManager = FindObjectOfType<ARRaycastManager>();
        initialScale = transform.localScale;
    }

    public void SetSelected(bool value)
    {
        isSelected = value;
        // optional: show highlight/outline when selected
        // e.g. enable an outline component or change material
    }

    void Update()
    {
        if (!isSelected) return; // only interact when selected

        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);

            if (t.phase == TouchPhase.Began)
            {
                Ray ray = arCam.ScreenPointToRay(t.position);
                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    isDragging = (hit.transform == transform);
                }
                else
                {
                    isDragging = false;
                }
            }
            else if (t.phase == TouchPhase.Moved && isDragging)
            {
                // move the object to the AR plane position under the finger
                if (raycastManager.Raycast(t.position, hits, TrackableType.PlaneWithinPolygon))
                {
                    Pose p = hits[0].pose;
                    // keep object's y offset if you want:
                    transform.position = p.position;
                }
            }
            else if (t.phase == TouchPhase.Ended)
            {
                isDragging = false;
            }
        }
        else if (Input.touchCount == 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            // --- Pinch scale ---
            float currentDist = Vector2.Distance(t0.position, t1.position);
            if (t0.phase == TouchPhase.Began || t1.phase == TouchPhase.Began)
            {
                initialPinchDistance = currentDist;
                initialScale = transform.localScale;
            }
            else
            {
                if (Mathf.Approximately(initialPinchDistance, 0)) initialPinchDistance = currentDist;
                float scaleFactor = currentDist / initialPinchDistance;
                Vector3 newScale = initialScale * scaleFactor;
                newScale.x = Mathf.Clamp(newScale.x, minScale, maxScale);
                newScale.y = Mathf.Clamp(newScale.y, minScale, maxScale);
                newScale.z = Mathf.Clamp(newScale.z, minScale, maxScale);
                transform.localScale = newScale;
            }

            // --- Two-finger rotate ---
            Vector2 prevDir = (t0.position - t0.deltaPosition) - (t1.position - t1.deltaPosition);
            Vector2 currDir = t0.position - t1.position;
            float angle = Vector2.SignedAngle(prevDir, currDir);
            transform.Rotate(0f, -angle * rotationSpeed, 0f, Space.World);
        }
    }
}
