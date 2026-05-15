using UnityEngine;

/// <summary>
/// Trigger zone that waits for the assigned crate.
/// When the crate stays inside for dockHoldTime seconds it is locked in place
/// and GameManager.OnCrateDocked() is called.
///
/// Requires: BoxCollider with Is Trigger = true, and a Renderer for color feedback.
/// </summary>
public class DockingZone : MonoBehaviour
{
    [Tooltip("The crate GameObject that belongs in this zone.")]
    public GameObject targetCrate;

    [Tooltip("Seconds the crate must remain inside to count as docked.")]
    public float dockHoldTime = 1.5f;

    [Header("Zone Colors")]
    public Color idleColor   = new Color(0.2f, 0.6f, 1f,  0.35f);
    public Color activeColor = new Color(0.2f, 1f,   0.4f, 0.55f);
    public Color dockedColor = new Color(0f,   1f,   0.3f, 0.7f);

    private Renderer zoneRenderer;
    private float    holdTimer;
    private bool     crateInside;
    private bool     isDocked;

    public bool IsDocked => isDocked;

    void Awake()
    {
        zoneRenderer = GetComponent<Renderer>();
        SetColor(idleColor);
    }

    void OnTriggerEnter(Collider other)
    {
        if (isDocked) return;
        if (other.gameObject == targetCrate)
        {
            crateInside = true;
            SetColor(activeColor);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (isDocked) return;
        if (other.gameObject == targetCrate)
        {
            crateInside = false;
            holdTimer   = 0f;
            SetColor(idleColor);
        }
    }

    void Update()
    {
        if (isDocked || !crateInside) return;

        holdTimer += Time.deltaTime;
        if (holdTimer >= dockHoldTime)
            DockCrate();
    }

    void DockCrate()
    {
        isDocked = true;

        if (targetCrate != null)
        {
            var rb = targetCrate.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity        = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic     = true;
            }
            targetCrate.transform.position = transform.position;
        }

        SetColor(dockedColor);
        GameManager.Instance?.OnCrateDocked();
        Debug.Log($"[DockingZone] '{gameObject.name}' docked successfully.");
    }

    void SetColor(Color c)
    {
        if (zoneRenderer != null)
            zoneRenderer.material.color = c;
    }
}
