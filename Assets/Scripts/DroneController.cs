using UnityEngine;

/// <summary>
/// 6-DOF drone movement in zero gravity using AddForce / AddTorque.
///
/// Controls:
///   WASD           – forward / back / strafe
///   Space / LShift – up / down
///   Q / E          – yaw left / right
///   Hold LMB       – pull nearest crate toward drone
///   Hold RMB       – push nearest crate away
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class DroneController : MonoBehaviour
{
    [Header("Movement")]
    public float thrustForce   = 15f;
    public float yawTorque     = 8f;
    public float linearDamping = 2f;
    public float angularDamping = 4f;

    [Header("Fuel")]
    public float maxFuel          = 100f;
    public float fuelBurnRate     = 12f;   // units per second while thrusting
    public float fuelRechargeRate = 5f;    // units per second while idle

    [Header("Tractor Beam")]
    public float tractorRange = 12f;
    public float tractorForce = 20f;
    public LayerMask crateLayer;           // set "Crate" layer in Inspector (or leave 0 = Everything)

    // ── Internals ──────────────────────────────────────────────
    private Rigidbody rb;
    private float currentFuel;

    public float FuelPercent => currentFuel / maxFuel;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        currentFuel   = maxFuel;
    }

    void FixedUpdate()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        HandleMovement();
        HandleTractorBeam();
        ApplyDamping();
    }

    void HandleMovement()
    {
        float h   = Input.GetAxisRaw("Horizontal");
        float v   = Input.GetAxisRaw("Vertical");
        float upD = 0f;
        if (Input.GetKey(KeyCode.Space))     upD =  1f;
        if (Input.GetKey(KeyCode.LeftShift)) upD = -1f;
        float yaw = 0f;
        if (Input.GetKey(KeyCode.Q)) yaw = -1f;
        if (Input.GetKey(KeyCode.E)) yaw =  1f;

        bool moving = (h != 0f || v != 0f || upD != 0f || yaw != 0f);

        if (moving && currentFuel > 0f)
        {
            Vector3 force = transform.right   * h   * thrustForce
                          + transform.forward * v   * thrustForce
                          + transform.up      * upD * thrustForce;

            rb.AddForce(force, ForceMode.Force);
            rb.AddTorque(transform.up * yaw * yawTorque, ForceMode.Force);

            currentFuel = Mathf.Max(currentFuel - fuelBurnRate * Time.fixedDeltaTime, 0f);
        }
        else
        {
            currentFuel = Mathf.Min(currentFuel + fuelRechargeRate * Time.fixedDeltaTime, maxFuel);
        }
    }

    void HandleTractorBeam()
    {
        bool pull = Input.GetMouseButton(0);
        bool push = Input.GetMouseButton(1);
        if (!pull && !push) return;

        // Find closest crate in range
        Collider[] hits = Physics.OverlapSphere(transform.position, tractorRange, crateLayer == 0 ? ~0 : crateLayer);
        float     best  = float.MaxValue;
        Rigidbody tgt   = null;

        foreach (var col in hits)
        {
            if (col.gameObject == gameObject) continue;
            if (!col.CompareTag("Crate")) continue;

            float d = Vector3.Distance(transform.position, col.transform.position);
            if (d < best) { best = d; tgt = col.attachedRigidbody; }
        }

        if (tgt == null) return;

        Vector3 dir = pull
            ? (transform.position - tgt.position).normalized   // pull → toward drone
            : (tgt.position - transform.position).normalized;  // push → away

        tgt.AddForce(dir * tractorForce, ForceMode.Force);
    }

    void ApplyDamping()
    {
        // Manual damping keeps zero-gravity feel while preventing endless drift
        rb.velocity        = Vector3.Lerp(rb.velocity,        Vector3.zero, linearDamping  * Time.fixedDeltaTime);
        rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, Vector3.zero, angularDamping * Time.fixedDeltaTime);
    }
}
