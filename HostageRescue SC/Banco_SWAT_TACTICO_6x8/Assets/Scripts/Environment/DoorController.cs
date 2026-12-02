
using UnityEngine;

// clase que controla el estado visual de las puertas
public class DoorController : MonoBehaviour
{
    // definimos los posibles estados de una puerta
    public enum DoorState
    {
        Closed,
        Open,
        Destroyed
    }

    [Header("Identificador")]

    // identificador de la puerta
    public int doorID = 0;

    [Header("Coordenadas de la puerta")]

    // fila de la primera casilla
    public int rowA;

    // columna de la primera casilla
    public int columnA;

    // fila de la segunda casilla
    public int rowB;

    // columna de la segunda casilla
    public int columnB;

    [Header("Componentes de la puerta")]

    // objeto desde donde gira la puerta
    public Transform hinge;

    // objeto que contiene el modelo de la puerta
    public GameObject doorModel;

    [Header("Movimiento")]

    // cantidad de grados que gira al abrirse
    public float openingAngle = 90f;

    // velocidad con la que gira la puerta
    public float rotationSpeed = 180f;

    [Header("Estado de la puerta")]

    // todas las puertas comienzan cerradas
    public DoorState state = DoorState.Closed;

    // guardamos la rotacion de la puerta cerrada
    private Quaternion closedRotation;

    // guardamos la rotacion a la que queremos llegar
    private Quaternion targetRotation;

    // funcion que se ejecuta al iniciar el juego
    private void Awake()
    {
        // si no tenemos los objetos asignados
        if (hinge == null || doorModel == null)
        {
            // entonces mostramos un error
            Debug.LogError("Faltan componentes de la puerta");

            // desactivamos el controlador
            enabled = false;

            // detenemos la funcion
            return;
        }

        // guardamos la rotacion inicial de la bisagra
        closedRotation = hinge.localRotation;

        // establecemos la rotacion inicial
        targetRotation = closedRotation;

        // aplicamos el estado inicial de la puerta
        SetState(state);

        // colocamos la puerta en su rotacion inicial
        hinge.localRotation = targetRotation;
    }

    // funcion que se ejecuta en cada frame
    private void Update()
    {
        // si la puerta esta destruida
        if (state == DoorState.Destroyed)
        {
            // entonces no necesitamos moverla
            return;
        }

        // giramos la bisagra poco a poco
        hinge.localRotation = Quaternion.RotateTowards(
            hinge.localRotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    // funcion para cambiar el estado de la puerta
    public void SetState(DoorState newState)
    {
        // si la puerta ya fue destruida
        if (state == DoorState.Destroyed &&
            newState != DoorState.Destroyed)
        {
            // entonces no podemos volver a abrirla o cerrarla
            return;
        }

        // actualizamos el estado de la puerta
        state = newState;

        // si la puerta esta cerrada
        if (state == DoorState.Closed)
        {
            // regresamos a su rotacion original
            targetRotation = closedRotation;
        }

        // si la puerta esta abierta
        else if (state == DoorState.Open)
        {
            // calculamos la rotacion de apertura
            targetRotation = closedRotation *
                Quaternion.Euler(0, openingAngle, 0);
        }

        // si la puerta fue destruida
        else if (state == DoorState.Destroyed)
        {
            // entonces ocultamos el modelo de la puerta
            doorModel.SetActive(false);
        }
    }

    // funcion para abrir la puerta
    [ContextMenu("Abrir puerta")]
    public void OpenDoor()
    {
        // si estamos ejecutando el juego
        if (Application.isPlaying)
        {
            // entonces cambiamos su estado a abierta
            SetState(DoorState.Open);
        }
    }

    // funcion para cerrar la puerta
    [ContextMenu("Cerrar puerta")]
    public void CloseDoor()
    {
        // si estamos ejecutando el juego
        if (Application.isPlaying)
        {
            // entonces cambiamos su estado a cerrada
            SetState(DoorState.Closed);
        }
    }

    // funcion para destruir la puerta
    [ContextMenu("Destruir puerta")]
    public void DestroyDoor()
    {
        // si estamos ejecutando el juego
        if (Application.isPlaying)
        {
            // entonces cambiamos su estado a destruida
            SetState(DoorState.Destroyed);
        }
    }

    // funcion para restaurar la puerta al iniciar otra partida
    [ContextMenu("Reiniciar puerta")]
    public void ResetDoor()
    {
        // si no estamos ejecutando el juego
        if (!Application.isPlaying)
        {
            // entonces detenemos la funcion
            return;
        }

        // si faltan los componentes de la puerta
        if (hinge == null || doorModel == null)
        {
            // entonces detenemos la funcion
            return;
        }

        // regresamos la puerta al estado cerrado
        state = DoorState.Closed;

        // mostramos nuevamente el modelo de la puerta
        doorModel.SetActive(true);

        // recuperamos la rotacion original
        targetRotation = closedRotation;

        // colocamos la bisagra en su rotacion original
        hinge.localRotation = closedRotation;
    }
}
