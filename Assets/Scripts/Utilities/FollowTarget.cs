using UnityEngine;

/// <summary>
/// Positions a UI element at the screen-space projection of a world-space target each frame.
/// Useful for floating damage numbers, interact prompts, waypoint indicators, and status icons
/// that must track a moving 3D/2D object.
/// </summary>
/// <remarks>
/// Supports both <b>Screen Space – Overlay</b> and <b>Screen Space – Camera</b> canvases.
/// For World Space canvases use a dedicated Billboard component instead.
/// </remarks>
public class FollowTarget : MonoBehaviour
{
    [Tooltip("The world-space Transform this UI element will track.")]
    public Transform worldTarget;

    [Tooltip("Additional world-space offset applied before projecting to screen space.")]
    public Vector3 offset;

    [Tooltip("The Canvas this element lives on. Required for Screen Space – Camera mode.")]
    [SerializeField] private Canvas canvas;

    private Camera          _cam;
    private RectTransform   _rectTransform;

    // ── Unity lifecycle ──────────────────────────────────────────────────────

    private void Awake()
    {
        _cam           = Camera.main;
        _rectTransform = transform as RectTransform;
    }

    private void Update()
    {
        if (worldTarget == null) return;

        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;

        Vector3 worldPos  = worldTarget.position + offset;
        Vector3 screenPos = _cam.WorldToScreenPoint(worldPos);

        // Object is behind the camera — hide the UI element.
        if (screenPos.z < 0f)
        {
            gameObject.SetActive(false);
            return;
        }

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera)
        {
            // Convert screen-point to the canvas's local rect coordinates.
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvas.transform as RectTransform,
                screenPos,
                canvas.worldCamera,
                out Vector2 localPos);

            _rectTransform.localPosition = localPos;
        }
        else
        {
            // Screen Space – Overlay: screen position maps directly to transform.position.
            transform.position = screenPos;
        }
    }

    // ── Convenience ──────────────────────────────────────────────────────────

    /// <summary>Assign a new world target at runtime.</summary>
    public void SetTarget(Transform target, Vector3 worldOffset = default)
    {
        worldTarget = target;
        offset      = worldOffset;
    }
}
