using UnityEngine;

[AddComponentMenu("Camera/ Smooth Deadzone Camera")]
public class SmoothDeadzoneCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform player; // arrastra el player aquí

    [Header("Deadzone (si el player está dentro, la cámara no se mueve)")]
    public float deadZoneX = 1.0f;
    public float deadZoneY = 0.5f;

    [Header("Suavizado")]
    public float smoothTimeX = 0.12f;
    public float smoothTimeY = 0.12f;

    [Header("Límites opcionales")]
    public bool useBounds = true;
    public Vector2 minBounds = new Vector2(-10f, -3f);
    public Vector2 maxBounds = new Vector2(10f, 5f);

    // estado interno
    private float velX = 0f;
    private float velY = 0f;

    void LateUpdate()
    {
        if (player == null) return;

        Vector3 camPos = transform.position;
        Vector3 playerPos = player.position;

        // calcular objetivo solo si el player sale de la deadzone
        float targetX = camPos.x;
        float dx = playerPos.x - camPos.x;
        if (Mathf.Abs(dx) > deadZoneX)
            targetX = playerPos.x - Mathf.Sign(dx) * deadZoneX;

        float targetY = camPos.y;
        float dy = playerPos.y - camPos.y;
        if (Mathf.Abs(dy) > deadZoneY)
            targetY = playerPos.y - Mathf.Sign(dy) * deadZoneY;

        // suavizar hacia el objetivo
        float newX = Mathf.SmoothDamp(camPos.x, targetX, ref velX, smoothTimeX);
        float newY = Mathf.SmoothDamp(camPos.y, targetY, ref velY, smoothTimeY);

        // aplicar límites si se quiere
        if (useBounds)
        {
            newX = Mathf.Clamp(newX, minBounds.x, maxBounds.x);
            newY = Mathf.Clamp(newY, minBounds.y, maxBounds.y);
        }

        // mantener la Z de la cámara (por ejemplo -10 para ortográfica)
        transform.position = new Vector3(newX, newY, camPos.z);
    }
}
