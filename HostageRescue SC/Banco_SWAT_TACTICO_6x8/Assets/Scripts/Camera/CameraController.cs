
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// clase que controla la camara de la simulacion
public class CameraController : MonoBehaviour
{
    [Header("Referencia")]

    // objeto que representa el centro del banco
    public Transform target;

    [Header("Movimiento")]

    // velocidad de desplazamiento
    public float movementSpeed = 15f;

    // velocidad de rotacion
    public float rotationSpeed = 60f;

    // velocidad del zoom
    public float zoomSpeed = 3f;

    // distancia maxima de desplazamiento desde el centro
    public float panLimit = 25f;

    [Header("Vista")]

    // distancia entre la camara y el banco
    public float distance = 50f;

    // distancia minima permitida
    public float minDistance = 10f;

    // distancia maxima permitida
    public float maxDistance = 80f;

    // inclinacion de la camara
    public float pitch = 70f;

    // rotacion horizontal de la camara
    public float yaw = 180f;

    // componente de la camara
    private Camera cameraComponent;

    // posicion hacia donde mira la camara
    private Vector3 focusPoint;

    // guardamos el centro inicial
    private Vector3 initialFocus;

    // guardamos la distancia inicial
    private float initialDistance;

    // guardamos la rotacion inicial
    private float initialYaw;

    // guardamos la inclinacion inicial
    private float initialPitch;

    // funcion que se ejecuta al iniciar el juego
    private void Start()
    {
        // obtenemos el componente de la camara
        cameraComponent = GetComponent<Camera>();

        // si tenemos un centro asignado
        if (target != null)
        {
            // entonces miramos hacia ese centro
            focusPoint = target.position;
        }

        // guardamos la posicion inicial
        initialFocus = focusPoint;

        // guardamos la distancia inicial
        initialDistance = distance;

        // guardamos la rotacion inicial
        initialYaw = yaw;

        // guardamos la inclinacion inicial
        initialPitch = pitch;

        // aplicamos la posicion de la camara
        UpdateCamera();
    }

    // funcion que se ejecuta en cada frame
    private void Update()
    {
        // variable para el movimiento horizontal
        float horizontal = 0f;

        // variable para el movimiento vertical
        float vertical = 0f;

        // variable para la rotacion
        float rotation = 0f;

        // variable para el zoom
        float scroll = 0f;

        // si utilizamos el nuevo sistema de controles
        #if ENABLE_INPUT_SYSTEM

        // obtenemos el teclado
        Keyboard keyboard = Keyboard.current;

        // si tenemos un teclado disponible
        if (keyboard != null)
        {
            // si presionamos la tecla a
            if (keyboard.aKey.isPressed)
                horizontal -= 1f;

            // si presionamos la tecla d
            if (keyboard.dKey.isPressed)
                horizontal += 1f;

            // si presionamos la tecla w
            if (keyboard.wKey.isPressed)
                vertical += 1f;

            // si presionamos la tecla s
            if (keyboard.sKey.isPressed)
                vertical -= 1f;

            // si presionamos la tecla q
            if (keyboard.qKey.isPressed)
                rotation -= 1f;

            // si presionamos la tecla e
            if (keyboard.eKey.isPressed)
                rotation += 1f;

            // si presionamos la tecla r
            if (keyboard.rKey.wasPressedThisFrame)
            {
                // entonces recuperamos la vista inicial
                ResetCamera();

                return;
            }
        }

        // si tenemos un mouse disponible
        if (Mouse.current != null)
        {
            // obtenemos el movimiento de su rueda
            scroll = Mouse.current.scroll.ReadValue().y / 120f;
        }

        // si utilizamos el sistema anterior de controles
        #elif ENABLE_LEGACY_INPUT_MANAGER

        // obtenemos el movimiento horizontal
        horizontal = Input.GetAxisRaw("Horizontal");

        // obtenemos el movimiento vertical
        vertical = Input.GetAxisRaw("Vertical");

        // si presionamos la tecla q
        if (Input.GetKey(KeyCode.Q))
            rotation -= 1f;

        // si presionamos la tecla e
        if (Input.GetKey(KeyCode.E))
            rotation += 1f;

        // si presionamos la tecla r
        if (Input.GetKeyDown(KeyCode.R))
        {
            // entonces recuperamos la vista inicial
            ResetCamera();

            return;
        }

        // obtenemos el movimiento de la rueda
        scroll = Input.mouseScrollDelta.y;

        #endif

        // calculamos el movimiento respecto a la camara
        Vector3 movement = Quaternion.Euler(0, yaw, 0) *
            new Vector3(horizontal, 0, vertical).normalized;

        // desplazamos el punto que observa la camara
        focusPoint += movement *
            movementSpeed * Time.unscaledDeltaTime;

        // obtenemos la distancia respecto al centro inicial
        Vector3 offset = focusPoint - initialFocus;

        // limitamos el desplazamiento de la camara
        focusPoint = initialFocus +
            Vector3.ClampMagnitude(offset, panLimit);

        // actualizamos la rotacion horizontal
        yaw += rotation *
            rotationSpeed * Time.unscaledDeltaTime;

        // actualizamos la distancia de la camara
        distance -= scroll * zoomSpeed;

        // limitamos la distancia permitida
        distance = Mathf.Clamp(
            distance,
            minDistance,
            maxDistance
        );

        // aplicamos los cambios
        UpdateCamera();
    }

    // funcion para actualizar la posicion de la camara
    private void UpdateCamera()
    {
        // calculamos la rotacion de la camara
        Quaternion cameraRotation =
            Quaternion.Euler(pitch, yaw, 0);

        // calculamos su posicion respecto al centro
        transform.position = focusPoint +
            cameraRotation * new Vector3(0, 0, -distance);

        // aplicamos la rotacion de la camara
        transform.rotation = cameraRotation;

        // si utilizamos una camara ortografica
        if (cameraComponent != null &&
            cameraComponent.orthographic)
        {
            // entonces ajustamos el tamaño de la vista
            cameraComponent.orthographicSize = distance * 0.5f;
        }
    }

    // funcion para recuperar la vista inicial
    public void ResetCamera()
    {
        // recuperamos el centro inicial
        focusPoint = initialFocus;

        // recuperamos la distancia inicial
        distance = initialDistance;

        // recuperamos la rotacion inicial
        yaw = initialYaw;

        // recuperamos la inclinacion inicial
        pitch = initialPitch;

        // actualizamos la posicion de la camara
        UpdateCamera();
    }
}
