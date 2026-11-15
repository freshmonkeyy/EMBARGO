
using System;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(PolygonCollider2D))]
public class DraggableItemCargo : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler
{
    [Header("Drag Settings")]
    public bool canBeDragged = true;
    public int pixelsPerUnit = 16;

    [Header("Existing Systems")]
    public ViewSwitcher viewSwitcher;
    public bool lockDuringInspection = true;

    [Header("Main Border - Polygon")]
    public PolygonCollider2D mainBorder;

    [Header("Optional Blocking Walls")]
    public Collider2D[] blockingWalls;

    [Header("Collision Settings")]
    public float collisionSkin = 0.01f;
    public bool debugCollision = true;

    [Header("Camera")]
    public Camera worldCamera;

    public event Action<DraggableItemCargo> DragReleased;

    private PolygonCollider2D cargoCollider;

    private bool isDragging;
    private bool collisionLogged;
    private Vector3 dragOffset;

    private Vector2[][] cargoPointOffsets;
    private Vector2[][] borderWorldPaths;

    private readonly RaycastHit2D[] hits =
        new RaycastHit2D[128];

    private void Awake()
    {
        cargoCollider = GetComponent<PolygonCollider2D>();

        if (worldCamera == null)
            worldCamera = Camera.main;
    }

    private bool CanDrag()
    {
        if (!canBeDragged)
            return false;

        if (viewSwitcher != null)
        {
            if (viewSwitcher.IsMoving ||
                !viewSwitcher.IsCargo)
                return false;
        }

        if (lockDuringInspection &&
            InspectController.Instance != null &&
            InspectController.Instance.IsActive)
            return false;

        return true;
    }

    // =====================================
    // DRAG
    // =====================================

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
            return;

        if (!CanDrag())
            return;

        if (worldCamera == null)
            worldCamera = Camera.main;

        if (worldCamera == null)
            return;

        isDragging = true;
        collisionLogged = false;

        dragOffset =
            transform.position -
            MouseWorld(eventData.position);

        dragOffset.z = 0f;

        Physics2D.SyncTransforms();
        CachePolygonGeometry();

        if (mainBorder != null &&
            !IsFullyInsideMainBorder(transform.position))
        {
            Debug.LogWarning(
                "Cargo starts outside Main Border. " +
                "Check the PolygonCollider2D shapes.",
                this
            );
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || !CanDrag())
            return;

        Vector3 target =
            MouseWorld(eventData.position) + dragOffset;

        target.z = transform.position.z;

        int ppu = Mathf.Max(1, pixelsPerUnit);

        target.x = Mathf.Round(target.x * ppu) / ppu;
        target.y = Mathf.Round(target.y * ppu) / ppu;

        // Respect polygon boundary and optional walls.
        target = MoveWithCollision(target);

        transform.position = target;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        isDragging = false;

        DragReleased?.Invoke(this);
    }

    // =====================================
    // MOVEMENT AND WALL COLLISION
    // =====================================

    private Vector3 MoveWithCollision(Vector3 target)
    {
        Vector3 current = transform.position;

        // X axis first.
        Vector2 horizontal = new Vector2(
            target.x - current.x,
            0f
        );

        current = MoveAxis(current, horizontal);

        // Then Y axis.
        Vector2 vertical = new Vector2(
            0f,
            target.y - current.y
        );

        current = MoveAxis(current, vertical);

        return current;
    }

    private Vector3 MoveAxis(
        Vector3 current,
        Vector2 movement)
    {
        float distance = movement.magnitude;

        if (distance < 0.0001f)
            return current;

        transform.position = current;

        Vector2 direction = movement.normalized;
        float allowedDistance = distance;

        if (blockingWalls != null &&
            blockingWalls.Length > 0)
        {
            Physics2D.SyncTransforms();

            ContactFilter2D filter =
                new ContactFilter2D();

            filter.useLayerMask = false;

            // Also detect trigger colliders.
            filter.useTriggers = true;

            int hitCount = cargoCollider.Cast(
                direction,
                filter,
                hits,
                distance
            );

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D other = hits[i].collider;

                if (!IsBlockingWall(other))
                    continue;

                float safeDistance = Mathf.Max(
                    0f,
                    hits[i].distance -
                    Mathf.Max(0f, collisionSkin)
                );

                allowedDistance = Mathf.Min(
                    allowedDistance,
                    safeDistance
                );

                if (debugCollision && !collisionLogged)
                {
                    Debug.Log(
                        "Cargo blocked by: " + other.name,
                        this
                    );

                    collisionLogged = true;
                }
            }
        }

        Vector3 result = current +
            (Vector3)(direction * allowedDistance);

        result.z = current.z;

        // Actual polygon containment, not Bounds.
        result = ClampToMainBorder(current, result);

        transform.position = result;

        return result;
    }

    private bool IsBlockingWall(Collider2D candidate)
    {
        if (candidate == null ||
            blockingWalls == null)
            return false;

        foreach (Collider2D wall in blockingWalls)
        {
            if (wall != null && wall == candidate)
                return true;
        }

        return false;
    }

    // =====================================
    // POLYGON MAIN BORDER
    // =====================================


    private Vector3 ClampToMainBorder(
        Vector3 start,
        Vector3 target)
    {
        if (mainBorder == null)
            return target;

        float distance = Vector2.Distance(start, target);

        if (distance < 0.0001f)
            return start;

        // Check movement every half pixel.
        int steps = Mathf.Max(
            1,
            Mathf.CeilToInt(
                distance * Mathf.Max(1, pixelsPerUnit) * 2f
            )
        );

        bool startInside = IsFullyInsideMainBorder(start);

        // FIX 1:
        // If Cargo Box is slightly outside the border,
        // allow it to move BACK inside instead of freezing.
        if (!startInside)
        {
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;

                Vector3 candidate = Vector3.Lerp(
                    start,
                    target,
                    t
                );

                if (IsFullyInsideMainBorder(candidate))
                {
                    return candidate;
                }
            }

            return start;
        }

        // FIX 2:
        // Keep the last SAFE position instead of moving
        // exactly onto the polygon boundary.
        Vector3 lastSafePosition = start;

        for (int i = 1; i <= steps; i++)
        {
            float t = (float)i / steps;

            Vector3 candidate = Vector3.Lerp(
                start,
                target,
                t
            );

            if (!IsFullyInsideMainBorder(candidate))
            {
                return lastSafePosition;
            }

            lastSafePosition = candidate;
        }

        return target;
    }


    private bool IsFullyInsideMainBorder(
        Vector3 candidatePosition)
    {
        if (mainBorder == null)
            return true;

        if (cargoPointOffsets == null ||
            borderWorldPaths == null)
            return false;

        Vector2 center = candidatePosition;

        foreach (Vector2[] cargoPath in cargoPointOffsets)
        {
            for (int i = 0; i < cargoPath.Length; i++)
            {
                Vector2 a =
                    center + cargoPath[i];

                Vector2 b =
                    center +
                    cargoPath[(i + 1) % cargoPath.Length];

                // Every cargo vertex must be inside.
                if (!mainBorder.OverlapPoint(a))
                    return false;

                // Also check the edge midpoint.
                if (!mainBorder.OverlapPoint((a + b) * 0.5f))
                    return false;

                // Detect an edge crossing a concave
                // polygon boundary.
                foreach (Vector2[] borderPath in borderWorldPaths)
                {
                    for (int j = 0; j < borderPath.Length; j++)
                    {
                        Vector2 c = borderPath[j];
                        Vector2 d =
                            borderPath[(j + 1) % borderPath.Length];

                        if (SegmentsCross(a, b, c, d))
                            return false;
                    }
                }
            }
        }

        return true;
    }

    private static bool SegmentsCross(
        Vector2 a,
        Vector2 b,
        Vector2 c,
        Vector2 d)
    {
        float abC = Cross(b - a, c - a);
        float abD = Cross(b - a, d - a);
        float cdA = Cross(d - c, a - c);
        float cdB = Cross(d - c, b - c);

        const float epsilon = 0.000001f;

        return (
            (abC > epsilon && abD < -epsilon ||
             abC < -epsilon && abD > epsilon) &&
            (cdA > epsilon && cdB < -epsilon ||
             cdA < -epsilon && cdB > epsilon)
        );
    }

    private static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    // =====================================
    // CACHE POLYGON SHAPES
    // =====================================

    private void CachePolygonGeometry()
    {
        cargoPointOffsets =
            GetWorldPaths(cargoCollider, true);

        borderWorldPaths = mainBorder != null
            ? GetWorldPaths(mainBorder, false)
            : null;
    }

    private Vector2[][] GetWorldPaths(
        PolygonCollider2D collider,
        bool relativeToCargo)
    {
        Vector2[][] paths =
            new Vector2[collider.pathCount][];

        for (int p = 0; p < collider.pathCount; p++)
        {
            Vector2[] localPoints = collider.GetPath(p);
            paths[p] = new Vector2[localPoints.Length];

            for (int i = 0; i < localPoints.Length; i++)
            {
                Vector2 localPoint =
                    localPoints[i] + collider.offset;

                Vector2 worldPoint =
                    collider.transform.TransformPoint(localPoint);

                if (relativeToCargo)
                    worldPoint -= (Vector2)transform.position;

                paths[p][i] = worldPoint;
            }
        }

        return paths;
    }

    // =====================================
    // MOUSE POSITION
    // =====================================

    private Vector3 MouseWorld(Vector2 screenPosition)
    {
        if (worldCamera == null)
            worldCamera = Camera.main;

        if (worldCamera == null)
            return transform.position;

        float distance = Mathf.Abs(
            transform.position.z -
            worldCamera.transform.position.z
        );

        Vector3 screenPoint = new Vector3(
            screenPosition.x,
            screenPosition.y,
            distance
        );

        Vector3 world =
            worldCamera.ScreenToWorldPoint(screenPoint);

        world.z = transform.position.z;

        return world;
    }

    private void OnDisable()
    {
        isDragging = false;
    }
}
