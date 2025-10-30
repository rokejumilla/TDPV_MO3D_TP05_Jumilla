using UnityEngine;

[RequireComponent(typeof(Camera))]
public class Cam_TWA : MonoBehaviour
{
    public Transform Target;
    public Vector3 Offset = new Vector3(0f, 1f, -10f);

    [Header("Follow")]
    public float SmoothTime = 0.18f;
    [Tooltip("Velocidad máxima (unidades/s) a la que la cámara puede moverse (evita saltos).")]
    public float MaxFollowSpeed = 20f;

    [Header("LookAhead")]
    public float LookAheadFactor = 1.6f;
    public float LookAheadReturnSpeed = 4f;
    public float LookAheadMoveThreshold = 0.05f;
    public float LookAheadSmoothTime = 0.1f; // suaviza el movimiento del look-ahead

    [Header("Dead Zone (no seguir al jugador dentro de esta caja)")]
    public bool UseDeadZone = true;
    [Tooltip("Tamaño (width, height) de la dead zone en unidades del mundo.")]
    public Vector2 DeadZone = new Vector2(1.5f, 1.0f); // ancho, alto

    [Header("Zoom (ortho)")]
    public bool EnableZoom = true;
    public float MinOrtho = 4f;
    public float MaxOrtho = 7f;
    public float ZoomLerpSpeed = 2f;
    public float ZoomSpeedFactor = 0.02f;

    [Header("Bounds (opcional)")]
    public BoxCollider2D Bounds;

    [Header("Piso (para que la cámara no lo atraviese)")]
    public Transform FloorTransform;
    public float FloorY = 0f; // si no usas FloorTransform

    [Header("Paredes (opcional) - prioridad a los Transforms si están asignados)")]
    public Transform LeftWall;   // si lo asignas se usa su posición.x
    public Transform RightWall;  // si lo asignas se usa su posición.x
    public float LeftWallX = -10f;   // usado si LeftWall == null
    public float RightWallX = 10f;   // usado si RightWall == null

    // Interno
    Vector3 _velocity = Vector3.zero;
    Vector3 _lastTargetPos;
    Vector3 _lookAheadPos;
    Vector3 _lookAheadVelocity = Vector3.zero;
    Rigidbody2D _rb2d;
    Camera _cam;

    void Start()
    {
        if (Target == null)
        {
            Debug.LogWarning("Cam_TWA: asigna un Target.");
            enabled = false;
            return;
        }

        _lastTargetPos = Target.position;
        _rb2d = Target.GetComponent<Rigidbody2D>();
        _cam = GetComponent<Camera>();

        if (!_cam.orthographic)
            Debug.LogWarning("Cam_TWA está pensada para cámara ortográfica (2D).");

        // seguridad: evitar SmoothTime <= 0
        if (SmoothTime <= 0f) SmoothTime = 0.01f;
        if (LookAheadSmoothTime <= 0f) LookAheadSmoothTime = 0.01f;
    }

    void LateUpdate()
    {
        if (Target == null) return;

        // delta de posición desde el último frame
        Vector3 rawDelta = Target.position - _lastTargetPos;

        // Si el target se teleporta (delta muy grande), reseteo velocidades internas pero NO salto la ejecución.
        if (rawDelta.magnitude > 5f)
        {
            _lastTargetPos = Target.position;
            _lookAheadPos = Vector3.zero;
            _velocity = Vector3.zero;
            _lookAheadVelocity = Vector3.zero;
            // NO return; dejamos que la cámara se mueva suavemente hacia el nuevo target
        }

        // Usar velocity del Rigidbody2D si existe para detectar look-ahead; si no, usar delta
        float xMoveValue;
        if (_rb2d != null)
            xMoveValue = _rb2d.linearVelocity.x;
        else
            xMoveValue = rawDelta.x / Mathf.Max(Time.deltaTime, Mathf.Epsilon);

        // Determinar si debe aplicarse look-ahead
        bool moveTrigger = Mathf.Abs(xMoveValue) > LookAheadMoveThreshold;

        // Target del lookahead
        Vector3 desiredLookAhead = Vector3.zero;
        if (moveTrigger)
        {
            float sign = Mathf.Sign(xMoveValue);
            desiredLookAhead = Vector3.right * (LookAheadFactor * sign);
        }

        // Suavizar la transición del look-ahead (evita jitter)
        _lookAheadPos = Vector3.SmoothDamp(_lookAheadPos, desiredLookAhead, ref _lookAheadVelocity, LookAheadSmoothTime, float.PositiveInfinity, Time.deltaTime);

        // Posición objetivo combinando offset y look-ahead
        Vector3 rawTargetPos = Target.position + Offset + _lookAheadPos;

        // --- Dead Zone: sólo mover la cámara si el objetivo sale de la caja ---
        Vector3 cameraCenter = transform.position;
        Vector3 desiredCameraPos = cameraCenter;

        if (UseDeadZone)
        {
            // DeadZone interpreta (width, height)
            float halfDZx = DeadZone.x * 0.5f;
            float halfDZy = DeadZone.y * 0.5f;

            Vector3 diff = rawTargetPos - cameraCenter;

            // Para X: si el target sale por la derecha, situamos la cámara de forma que el target quede en el borde derecho de la dead zone
            if (diff.x > halfDZx)
            {
                desiredCameraPos.x = rawTargetPos.x - halfDZx;
            }
            else if (diff.x < -halfDZx)
            {
                desiredCameraPos.x = rawTargetPos.x + halfDZx;
            }
            // Para Y: igual
            if (diff.y > halfDZy)
            {
                desiredCameraPos.y = rawTargetPos.y - halfDZy;
            }
            else if (diff.y < -halfDZy)
            {
                desiredCameraPos.y = rawTargetPos.y + halfDZy;
            }
        }
        else
        {
            desiredCameraPos = rawTargetPos;
        }

        // Suavizado principal de la cámara hacia desiredCameraPos
        Vector3 newPos = Vector3.SmoothDamp(transform.position, desiredCameraPos, ref _velocity, Mathf.Max(0.01f, SmoothTime));

        // Limitar la distancia que la cámara puede moverse este frame (MaxFollowSpeed)
        float maxDelta = MaxFollowSpeed * Time.deltaTime;
        Vector3 limitedPos = Vector3.MoveTowards(transform.position, newPos, maxDelta);

        // Cálculo de extensiones ortográficas
        float vertExt = _cam.orthographicSize;
        float horzExt = vertExt * Screen.width / (float)Screen.height;

        // Determinar valores de piso y paredes (prioridad a transforms si no son null)
        float floorValue = (FloorTransform != null) ? FloorTransform.position.y : FloorY;
        float leftWallValue = (LeftWall != null) ? LeftWall.position.x : LeftWallX;
        float rightWallValue = (RightWall != null) ? RightWall.position.x : RightWallX;

        // Limits por defecto infinito (si no hay bounds)
        float leftLimit = float.NegativeInfinity;
        float rightLimit = float.PositiveInfinity;
        float bottomLimit = float.NegativeInfinity;
        float topLimit = float.PositiveInfinity;

        // Si hay Bounds, calcular límites desde el collider
        if (Bounds != null)
        {
            leftLimit = Bounds.bounds.min.x + horzExt;
            rightLimit = Bounds.bounds.max.x - horzExt;
            bottomLimit = Bounds.bounds.min.y + vertExt;
            topLimit = Bounds.bounds.max.y - vertExt;
        }

        // Convertir paredes a límites aplicables para el centro de la cámara:
        float leftWallLimit = leftWallValue + horzExt;
        float rightWallLimit = rightWallValue - horzExt;

        // Combinar límites: si hay bounds, reconciliar; si no hay, usar paredes/floor
        float effectiveLeft = leftLimit;
        float effectiveRight = rightLimit;

        if (float.IsNegativeInfinity(effectiveLeft)) effectiveLeft = leftWallLimit;
        else effectiveLeft = Mathf.Max(effectiveLeft, leftWallLimit);

        if (float.IsPositiveInfinity(effectiveRight)) effectiveRight = rightWallLimit;
        else effectiveRight = Mathf.Min(effectiveRight, rightWallLimit);

        // Para Y: combinar bottomLimit con floor (floor + vertExt es el mínimo centro Y permitido)
        float floorCenterMin = floorValue + vertExt;
        if (float.IsNegativeInfinity(bottomLimit)) bottomLimit = floorCenterMin;
        else bottomLimit = Mathf.Max(bottomLimit, floorCenterMin);

        // Aplicar clamp en X y Y según límites calculados (a limitedPos)
        Vector3 clampedPos = limitedPos;

        if (!float.IsInfinity(effectiveLeft) && !float.IsInfinity(effectiveRight))
            clampedPos.x = Mathf.Clamp(limitedPos.x, effectiveLeft, effectiveRight);
        else if (!float.IsInfinity(effectiveLeft))
            clampedPos.x = Mathf.Max(limitedPos.x, effectiveLeft);
        else if (!float.IsInfinity(effectiveRight))
            clampedPos.x = Mathf.Min(limitedPos.x, effectiveRight);

        if (!float.IsInfinity(bottomLimit) && !float.IsInfinity(topLimit))
            clampedPos.y = Mathf.Clamp(limitedPos.y, bottomLimit, topLimit);
        else if (!float.IsInfinity(bottomLimit))
            clampedPos.y = Mathf.Max(limitedPos.y, bottomLimit);
        else if (!float.IsInfinity(topLimit))
            clampedPos.y = Mathf.Min(limitedPos.y, topLimit);

        // Aplicar posición final (preservar Z del Offset)
        transform.position = new Vector3(clampedPos.x, clampedPos.y, Offset.z);

        // Zoom por velocidad (ortho)
        if (EnableZoom)
        {
            float speed;
            if (_rb2d != null) speed = _rb2d.linearVelocity.magnitude;
            else speed = rawDelta.magnitude / Mathf.Max(Time.deltaTime, Mathf.Epsilon);

            float targetOrtho = Mathf.Clamp(MaxOrtho - speed * ZoomSpeedFactor, MinOrtho, MaxOrtho);
            _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetOrtho, Time.deltaTime * ZoomLerpSpeed);
        }

        // actualizar estado
        _lastTargetPos = Target.position;
    }

    // Opcional: dibujar la dead zone en la escena para ajustarla visualmente (solo en editor)
    void OnDrawGizmosSelected()
    {
        if (!UseDeadZone) return;
        Gizmos.color = Color.cyan;
        Vector3 center = transform.position;
        Gizmos.DrawWireCube(center, new Vector3(DeadZone.x, DeadZone.y, 0.1f));
    }
}
