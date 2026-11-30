
using UnityEngine;

// clase que controla los puntos de interes
public class POIController : MonoBehaviour
{
    [Header("Identificador")]

    // identificador del punto de interes
    public int poiID;

    [Header("Posicion")]

    // fila donde se encuentra el punto de interes
    public int row;

    // columna donde se encuentra el punto de interes
    public int column;

    // referencia a nuestra cuadricula
    public GridManager grid;

    // altura del marcador respecto al suelo
    public float heightOffset = 0.5f;

    [Header("Componentes")]

    // modelo que representa el punto de interes
    public GameObject markerModel;

    // velocidad con la que gira el marcador
    public float rotationSpeed = 35f;

    // indica si el marcador debe aparecer
    public bool visible = true;

    // funcion que se ejecuta al iniciar el juego
    private void Start()
    {
        // colocamos el marcador en su casilla
        SetPosition(row, column);

        // aplicamos su estado inicial
        SetVisible(visible);
    }

    // funcion que se ejecuta en cada frame
    private void Update()
    {
        // si el marcador esta oculto
        // o no tenemos un modelo asignado
        if (!visible || markerModel == null)
            return;

        // entonces giramos el marcador poco a poco
        markerModel.transform.Rotate(
            0,
            rotationSpeed * Time.deltaTime,
            0,
            Space.Self
        );
    }

    // funcion para colocar el marcador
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

        // obtenemos la posicion de la casilla
        Vector3 position = grid.GetWorldPosition(row, column);

        // ajustamos la altura del marcador
        position.y += heightOffset;

        // colocamos el punto de interes
        transform.position = position;
    }

    // funcion para cambiar la visibilidad del marcador
    public void SetVisible(bool newVisible)
    {
        // guardamos el nuevo estado
        visible = newVisible;

        // si tenemos el modelo asignado
        if (markerModel != null)
        {
            // entonces aplicamos su visibilidad
            markerModel.SetActive(visible);
        }
    }

    // funcion para revelar el punto de interes
    [ContextMenu("Revelar PDI")]
    public void Reveal()
    {
        // ocultamos el signo de interrogacion
        SetVisible(false);
    }

    // funcion para mostrar el punto de interes
    [ContextMenu("Mostrar PDI")]
    public void Show()
    {
        // mostramos nuevamente el marcador
        SetVisible(true);
    }
}
