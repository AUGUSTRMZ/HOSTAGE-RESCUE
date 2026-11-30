
using UnityEngine;

// clase que controla el movimiento de cada policia
public class PoliceController : MonoBehaviour
{
    [Header("Informacion del policia")]

    // identificador de cada policia
    public int policeID = 0;

    // nombre o color del policia
    public string policeName = "Azul";

    [Header("Posicion en el tablero")]

    // fila en la que se encuentra el policia
    public int row = 0;

    // columna en la que se encuentra el policia
    public int column = 1;

    [Header("Movimiento")]

    // velocidad con la que se mueve el policia
    public float movementSpeed = 8f;

    // velocidad con la que gira el policia
    public float rotationSpeed = 10f;

    // altura adicional respecto al suelo
    public float heightOffset = 0f;

    [Header("Referencia a la cuadricula")]

    // nos permite acceder a las casillas del mapa
    public GridManager grid;

    // posicion a la que queremos mover al policia
    private Vector3 targetPosition;

    // nos permite saber si el policia se esta moviendo
    private bool moving = false;

    // funcion que se ejecuta al iniciar el juego
    private void Start()
    {
        // si no tenemos una cuadricula asignada
        if (grid == null)
        {
            // mostramos un mensaje en la consola
            Debug.LogError("Falta asignar GridManager");

            // detenemos la funcion
            return;
        }

        // colocamos al policia en su casilla inicial
        SetPosition(row, column);
    }

    // funcion que se ejecuta en cada frame
    private void Update()
    {
        // si el policia no se esta moviendo
        if (!moving)
        {
            // entonces no hacemos nada
            return;
        }

        // calculamos hacia donde se debe mover
        Vector3 direction =
            targetPosition - transform.position;

        // evitamos que el policia se incline
        direction.y = 0;

        // si existe una direccion hacia donde girar
        if (direction.sqrMagnitude > 0.001f)
        {
            // calculamos la rotacion hacia el destino
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            // giramos al policia poco a poco
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        // movemos al policia hacia la casilla objetivo
        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            movementSpeed * Time.deltaTime
        );

        // calculamos la distancia que falta por recorrer
        float distance = Vector3.Distance(
            transform.position,
            targetPosition
        );

        // si el policia ya llego a su destino
        if (distance < 0.01f)
        {
            // lo colocamos en el centro exacto
            transform.position = targetPosition;

            // indicamos que termino de moverse
            moving = false;
        }
    }

    // funcion para colocar al policia en una casilla
    public void SetPosition(int newRow, int newColumn)
    {
        // si no tenemos una cuadricula asignada
        if (grid == null)
        {
            // entonces detenemos la funcion
            return;
        }

        // si la casilla no existe en el tablero
        if (!grid.IsValidPosition(newRow, newColumn))
        {
            // entonces no podemos colocar al policia
            return;
        }

        // actualizamos su fila
        row = newRow;

        // actualizamos su columna
        column = newColumn;

        // obtenemos la posicion real de la casilla
        targetPosition = grid.GetWorldPosition(
            row,
            column
        );

        // ajustamos la altura del policia
        targetPosition.y += heightOffset;

        // colocamos al policia en la posicion
        transform.position = targetPosition;

        // indicamos que no se esta moviendo
        moving = false;
    }

    // funcion para mover al policia a otra casilla
    public void MoveTo(int newRow, int newColumn)
    {
        // si el policia ya se esta moviendo
        // o no tiene una cuadricula asignada
        if (moving || grid == null)
        {
            // entonces no puede comenzar otro movimiento
            return;
        }

        // si la casilla objetivo no existe
        if (!grid.IsValidPosition(newRow, newColumn))
        {
            // entonces no realizamos el movimiento
            return;
        }

        // si la casilla objetivo no es vecina
        if (!grid.AreAdjacent(
            row,
            column,
            newRow,
            newColumn
        ))
        {
            // entonces no permitimos el movimiento
            return;
        }

        // actualizamos la fila del policia
        row = newRow;

        // actualizamos la columna del policia
        column = newColumn;

        // obtenemos la posicion de la casilla objetivo
        targetPosition = grid.GetWorldPosition(
            row,
            column
        );

        // ajustamos la altura del policia
        targetPosition.y += heightOffset;

        // indicamos que el policia comienza a moverse
        moving = true;
    }

    // funcion para saber si el policia se esta moviendo
    public bool IsMoving()
    {
        // regresamos el estado de su movimiento
        return moving;
    }

    // prueba para mover al policia hacia arriba
    [ContextMenu("Mover arriba")]
    public void MoveUp()
    {
        // si el juego esta ejecutandose
        if (Application.isPlaying)
        {
            // movemos al policia una fila hacia arriba
            MoveTo(row - 1, column);
        }
    }

    // prueba para mover al policia hacia abajo
    [ContextMenu("Mover abajo")]
    public void MoveDown()
    {
        // si el juego esta ejecutandose
        if (Application.isPlaying)
        {
            // movemos al policia una fila hacia abajo
            MoveTo(row + 1, column);
        }
    }

    // prueba para mover al policia hacia la izquierda
    [ContextMenu("Mover izquierda")]
    public void MoveLeft()
    {
        // si el juego esta ejecutandose
        if (Application.isPlaying)
        {
            // movemos al policia una columna a la izquierda
            MoveTo(row, column - 1);
        }
    }

    // prueba para mover al policia hacia la derecha
    [ContextMenu("Mover derecha")]
    public void MoveRight()
    {
        // si el juego esta ejecutandose
        if (Application.isPlaying)
        {
            // movemos al policia una columna a la derecha
            MoveTo(row, column + 1);
        }
    }
}
