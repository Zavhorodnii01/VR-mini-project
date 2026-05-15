using UnityEngine;

/// <summary>
/// Smoothly follows the drone from a fixed offset behind and above it.
/// Attach to the Main Camera in the Game scene.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;            // Assign the Drone transform

    [Header("Offset & Smoothing")]
    public Vector3 offset       = new Vector3(0f, 2.5f, -6f);
    public float   smoothSpeed  = 8f;

    void LateUpdate()
    {
        if (target == null) return;

        // Position: smoothly move to desired position
        Vector3 desiredPos = target.TransformPoint(offset);
        transform.position = Vector3.Lerp(transform.position, desiredPos, smoothSpeed * Time.deltaTime);

        // Rotation: always look at the drone
        transform.LookAt(target.position);
    }
}
