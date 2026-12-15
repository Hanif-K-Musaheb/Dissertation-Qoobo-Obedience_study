using UnityEngine;

public class pointToMove : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform rightHandPointerPose;
    [SerializeField] private Transform leftHandPointerPose;
    [SerializeField] private Collider floorCollider;
    [SerializeField] private GhostModeController ghostModeController;

    [Header("Settings")]
    [SerializeField] private float maxRayDistance = 15f;
    [SerializeField] private bool preferRightHand = true;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    void Start()
    {
        EnsureReferences();
    }

    public bool MoveQooboToPointedFloorPosition()
    {
        EnsureReferences();

        if (floorCollider == null)
        {
            Debug.LogWarning("pointToMove: No floor collider assigned and couldn't find frisbee floor GameObject");
            return false;
        }

        if (ghostModeController == null)
        {
            Debug.LogWarning("pointToMove: GhostModeController reference is missing.");
            return false;
        }

        if (rightHandPointerPose == null && leftHandPointerPose == null)
        {
            Debug.LogWarning("pointToMove: Assign at right or left hand PointerPose transform in the Inspector.");
            return false;
        }

        // Determine which hand to use based on preference and availability
        Transform primaryPointer = preferRightHand ? rightHandPointerPose : leftHandPointerPose;
        Transform secondaryPointer = preferRightHand ? leftHandPointerPose : rightHandPointerPose;

        Vector3 targetPoint;
        string usedHand = null;

        if (TryRaycastFloor(primaryPointer, out targetPoint))
        {
            usedHand = preferRightHand ? "Right" : "Left";
        }
        else if (TryRaycastFloor(secondaryPointer, out targetPoint))
        {
            usedHand = preferRightHand ? "Left" : "Right";
        }
        else
        {
            if (showDebugLogs)
            {
                Debug.Log("pointToMove: Hand ray did not hit the floor.");
            }
            return false;
        }

        if (showDebugLogs)
        {
            Debug.Log($"pointToMove: {usedHand} hand pointed at floor position {targetPoint}. Sending Qoobo.");
        }

        ghostModeController.MoveToPoint(targetPoint);
        return true;
    }

    private bool TryRaycastFloor(Transform pointer, out Vector3 hitPoint)
    {
        hitPoint = Vector3.zero;
        if (pointer == null || !pointer.gameObject.activeInHierarchy)// to sfaeguard if the pointer goes in active when out of view
        {
            return false;
        }

        Ray ray = new Ray(pointer.position, pointer.forward);
        if (floorCollider.Raycast(ray, out RaycastHit hit, maxRayDistance))
        {
            hitPoint = hit.point;
            return true;
        }

        return false;
    }

    private void EnsureReferences()
    {
        if (floorCollider == null)
        {
            GameObject floorObj = GameObject.Find("floor");
            if (floorObj != null)
            {
                floorCollider = floorObj.GetComponent<Collider>();
            }
        }

        if (ghostModeController == null)
        {
            ghostModeController = FindObjectOfType<GhostModeController>();
        }
    }
}
