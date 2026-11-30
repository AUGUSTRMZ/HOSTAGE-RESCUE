
using UnityEngine;

// clase que controla la apariencia del gas
public class GasController : MonoBehaviour
{
    // definimos los posibles estados del gas
    public enum GasState
    {
        Clean = 0,
        Cloud = 1,
        Toxic = 2
    }

    [Header("Posicion")]

    // fila donde se encuentra el gas
    public int row;

    // columna donde se encuentra el gas
    public int column;

    // referencia a nuestra cuadricula
    public GridManager grid;

    // altura del gas respecto al suelo
    public float heightOffset = 0.1f;

    [Header("Modelos")]

    // modelo que representa la nube ligera
    public GameObject cloudModel;

    // modelo que representa el gas toxico
    public GameObject toxicModel;

    [Header("Estado")]

    // estado actual de la casilla
    public GasState state = GasState.Clean;

    // funcion que se ejecuta al iniciar el juego
    private void Start()
    {
        // colocamos el gas en su casilla
        SetPosition(row, column);

        // mostramos su estado inicial
        SetState(state);
    }

    // funcion para colocar el gas en una casilla
    public void SetPosition(int newRow, int newColumn)
    {
        // si no tenemos una cuadricula asignada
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

        // ajustamos la altura del gas
        position.y += heightOffset;

        // colocamos el objeto en la casilla
        transform.position = position;
    }

    // funcion para actualizar el estado recibido desde mesa
    public void SetState(GasState newState)
    {
        // guardamos el nuevo estado
        state = newState;

        // si tenemos un modelo de nube ligera
        if (cloudModel != null)
        {
            // lo mostramos solamente si el estado es nube
            cloudModel.SetActive(state == GasState.Cloud);
        }

        // si tenemos un modelo de gas toxico
        if (toxicModel != null)
        {
            // lo mostramos solamente si el estado es toxico
            toxicModel.SetActive(state == GasState.Toxic);
        }
    }

    // funcion para recibir un estado numerico
    public void ApplyState(int newState)
    {
        // si el estado recibido no existe
        if (newState < 0 || newState > 2)
            return;

        // convertimos el numero al estado correspondiente
        SetState((GasState)newState);
    }

    // funcion para limpiar la casilla
    [ContextMenu("Eliminar gas")]
    public void ClearGas()
    {
        // ocultamos los dos modelos de gas
        SetState(GasState.Clean);
    }

    // prueba para mostrar la nube ligera
    [ContextMenu("Mostrar nube")]
    public void ShowCloud()
    {
        // cambiamos al estado de nube
        SetState(GasState.Cloud);
    }

    // prueba para mostrar el gas toxico
    [ContextMenu("Mostrar gas toxico")]
    public void ShowToxicGas()
    {
        // cambiamos al estado de gas toxico
        SetState(GasState.Toxic);
    }
}
