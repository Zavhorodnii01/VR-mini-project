using UnityEngine;

/// <summary>
/// Slowly rotates a 3D object in the background of the Main Menu.
/// Attach to the space-station / background model.
/// </summary>
public class MenuRotator : MonoBehaviour
{
    [Tooltip("Degrees per second for each axis.")]
    public Vector3 rotationSpeed = new Vector3(0f, 15f, 5f);

    void Update()
    {
        transform.Rotate(rotationSpeed * Time.deltaTime, Space.World);
    }
}
