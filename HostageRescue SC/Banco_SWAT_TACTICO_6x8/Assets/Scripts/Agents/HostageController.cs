
using UnityEngine;

// clase que controla la apariencia de los rehenes
public class HostageController : MonoBehaviour
{
    // definimos los posibles estados de un rehen
    public enum HostageState
    {
        Waiting = 0,
        Escorted = 1,
        Rescued = 2,
        Lost = 3
    }

    [Header("Identificador")]

    // identificador del rehen
    public int hostageID;

    [Header("Posicion")]

    // fila donde se encuentra el rehen
    public int row;

    // columna donde se encuentra el rehen
    public int column;

    // referencia a nuestra cuadricula
    public GridManager grid;

    // altura del rehen respecto al suelo
    public float heightOffset = 0f;

    [Header("Componentes")]

    // objeto que contiene el modelo del rehen
    public GameObject hostageModel;

    // policia que esta escoltando al rehen
    public PoliceController escortPolice;

    // posicion del rehen respecto al policia
    public Vector3 followOffset = new Vector3(0, 0, -0.8f);

    // velocidad con la que sigue al policia
    public float movementSpeed = 12f;

    [Header("Estado")]

    // estado actual del rehen
    public HostageState state = HostageState.Waiting;

    // funcion que se ejecuta al iniciar el juego
    private void Start()
    {
        // si el rehen no esta siendo escoltado
        if (state != HostageState.Escorted)
        {
            // entonces lo colocamos en su casilla
            SetPosition(row, column);
        }

        // aplicamos el estado inicial
        SetState(state);
    }

    // funcion que se ejecuta despues del movimiento del policia
    private void LateUpdate()
    {
        // si el rehen no esta siendo escoltado
        if (state != HostageState.Escorted)
            return;

        // si no tenemos un policia asignado
        if (escortPolice == null)
            return;

        // obtenemos la posicion que debe seguir el rehen
        Vector3 targetPosition =
            escortPolice.transform.position +
            escortPolice.transform.rotation * followOffset;

        // colocamos al rehen a la altura correspondiente
        targetPosition.y =
            grid.GetWorldPosition(
                escortPolice.row,
                escortPolice.column
            ).y + heightOffset;

        // movemos al rehen hacia el policia
        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            movementSpeed * Time.deltaTime
        );

        // hacemos que mire hacia la misma direccion
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            escortPolice.transform.rotation,
            10f * Time.deltaTime
        );

        // actualizamos su fila
        row = escortPolice.row;

        // actualizamos su columna
        column = escortPolice.column;
    }

    // funcion para colocar al rehen en una casilla
    public void SetPosition(int newRow, int newColumn)
    {
        // si no tenemos una cuadricula valida
        if (grid == null || grid.origin == null)
            return;

        // si la casilla no existe
        if (!grid.IsValidPosition(newRow, newColumn))
            return;

        // actualizamos la fila
        row = newRow;

        // actualizamos la columna
        column = newColumn;

        // obtenemos el centro de la casilla
        Vector3 position = grid.GetWorldPosition(row, column);

        // ajustamos su altura
        position.y += heightOffset;

        // colocamos al rehen
        transform.position = position;
    }

    // funcion para comenzar la escolta
    public void StartEscort(PoliceController police)
    {
        // si no tenemos un policia valido
        // o no tenemos una cuadricula
        if (police == null || grid == null || grid.origin == null)
            return;

        // guardamos el policia que lo esta escoltando
        escortPolice = police;

        // cambiamos el estado del rehen
        SetState(HostageState.Escorted);
    }

    // funcion para actualizar el estado del rehen
    public void SetState(HostageState newState)
    {
        // guardamos el nuevo estado
        state = newState;

        // si el rehen ya no esta siendo escoltado
        if (state != HostageState.Escorted)
        {
            // entonces eliminamos su referencia al policia
            escortPolice = null;
        }

        // comprobamos si el rehen sigue dentro del juego
        bool visible =
            state == HostageState.Waiting ||
            state == HostageState.Escorted;

        // si tenemos un modelo asignado
        if (hostageModel != null)
        {
            // entonces mostramos u ocultamos al rehen
            hostageModel.SetActive(visible);
        }
    }

    // funcion que representa un rescate confirmado por mesa
    public void Rescue()
    {
        // cambiamos su estado a rescatado
        SetState(HostageState.Rescued);
    }

    // funcion que representa la perdida de un rehen
    public void Lose()
    {
        // cambiamos su estado a perdido
        SetState(HostageState.Lost);
    }

    // prueba manual de escolta
    [ContextMenu("Probar escolta")]
    public void TestEscort()
    {
        // si estamos ejecutando el juego
        if (Application.isPlaying)
        {
            // comenzamos a seguir al policia asignado
            StartEscort(escortPolice);
        }
    }

    // prueba manual de rescate
    [ContextMenu("Rescatar rehen")]
    public void TestRescue()
    {
        // si estamos ejecutando el juego
        if (Application.isPlaying)
        {
            // entonces representamos el rescate
            Rescue();
        }
    }

    // prueba manual de perdida
    [ContextMenu("Perder rehen")]
    public void TestLoss()
    {
        // si estamos ejecutando el juego
        if (Application.isPlaying)
        {
            // entonces representamos la perdida
            Lose();
        }
    }
}
