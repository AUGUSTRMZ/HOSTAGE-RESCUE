
using UnityEngine;

// clase que se encarga de manejar la cuadricula del banco
public class GridManager : MonoBehaviour
{
    [Header("Dimensiones del banco")]

    // cantidad de filas que tiene el banco
    public int rows = 6;

    // cantidad de columnas que tiene el banco
    public int columns = 8;

    [Header("Distancia entre casillas")]

    // distancia entre el centro de cada casilla en el eje x
    public float cellSizeX = 5f;

    // distancia entre el centro de cada casilla en el eje z
    public float cellSizeZ = 5f;

    [Header("Origen")]

    // objeto que indica donde comienza nuestra cuadricula
    public Transform origin;

    [Header("Visualizacion")]

    // nos permite mostrar u ocultar la cuadricula
    public bool showGrid = true;

    // funcion para obtener la posicion de una casilla dentro del mapa
    public Vector3 GetWorldPosition(int row, int column)
    {
        // calculamos la posicion de la casilla respecto al origen
        Vector3 position = new Vector3(

            // calculamos cuanto se desplaza en el eje x
            (column - 1) * cellSizeX,

            // mantenemos la misma altura del suelo
            0,

            // calculamos cuanto se desplaza en el eje z
            -(row - 1) * cellSizeZ
        );

        // tomamos en cuenta la posicion y rotacion del origen
        // para obtener la posicion real dentro del mapa
        return origin.position + origin.rotation * position;
    }

    // funcion para saber en que casilla se encuentra un objeto
    public Vector2Int GetGridPosition(Vector3 worldPosition)
    {
        // obtenemos la posicion del objeto respecto al origen
        Vector3 localPosition =
            Quaternion.Inverse(origin.rotation) *
            (worldPosition - origin.position);

        // calculamos la fila en la que se encuentra
        int row = Mathf.RoundToInt(
            -localPosition.z / cellSizeZ
        ) + 1;

        // calculamos la columna en la que se encuentra
        int column = Mathf.RoundToInt(
            localPosition.x / cellSizeX
        ) + 1;

        // regresamos la fila y columna del objeto
        return new Vector2Int(row, column);
    }

    // funcion para saber si una casilla esta dentro del banco
    public bool IsInsideBank(int row, int column)
    {
        // si la fila esta dentro de los limites del banco
        // y la columna tambien esta dentro de los limites
        // entonces la casilla pertenece al interior del banco
        return row >= 1 && row <= rows &&
               column >= 1 && column <= columns;
    }

    // funcion para saber si una casilla existe en nuestro mapa
    public bool IsValidPosition(int row, int column)
    {
        // tomamos en cuenta las casillas interiores
        // y tambien las casillas exteriores que forman la calle
        return row >= 0 && row <= rows + 1 &&
               column >= 0 && column <= columns + 1;
    }

    // funcion para saber si una casilla pertenece a la calle
    public bool IsOutsideBank(int row, int column)
    {
        // si la casilla existe dentro de nuestro mapa
        // pero no pertenece al interior del banco
        // entonces se encuentra en la calle
        return IsValidPosition(row, column) &&
               !IsInsideBank(row, column);
    }

    // funcion para saber si dos casillas estan juntas
    public bool AreAdjacent(
        int rowA, int columnA,
        int rowB, int columnB)
    {
        // si alguna de las dos casillas no existe
        if (!IsValidPosition(rowA, columnA) ||
            !IsValidPosition(rowB, columnB))

            // entonces no podemos considerarlas como vecinas
            return false;

        // calculamos la diferencia entre sus filas y columnas
        int distance =
            Mathf.Abs(rowA - rowB) +
            Mathf.Abs(columnA - columnB);

        // si la distancia es igual a uno
        // entonces las casillas estan juntas
        // esto evita que se consideren las diagonales
        return distance == 1;
    }

    // funcion para mostrar nuestra cuadricula en el editor
    private void OnDrawGizmos()
    {
        // si decidimos ocultar la cuadricula
        // o todavia no tenemos un origen asignado
        if (!showGrid || origin == null)

            // entonces no dibujamos nada
            return;

        // guardamos la configuracion original de los gizmos
        Matrix4x4 previousMatrix = Gizmos.matrix;

        // ajustamos los gizmos a la posicion de nuestro mapa
        Gizmos.matrix = Matrix4x4.TRS(

            // usamos la posicion del origen
            origin.position,

            // usamos la rotacion del origen
            origin.rotation,

            // mantenemos la escala original
            Vector3.one
        );

        // recorremos todas las filas incluyendo las de la calle
        for (int row = 0; row <= rows + 1; row++)
        {
            // recorremos todas las columnas incluyendo las de la calle
            for (int col = 0; col <= columns + 1; col++)
            {
                // si la casilla pertenece al interior del banco
                if (IsInsideBank(row, col))

                    // entonces la dibujamos de color azul claro
                    Gizmos.color = Color.cyan;

                // de lo contrario pertenece a la calle
                else

                    // entonces la dibujamos de color amarillo
                    Gizmos.color = Color.yellow;

                // calculamos la posicion de la casilla
                Vector3 position = new Vector3(

                    // obtenemos su posicion en el eje x
                    (col - 1) * cellSizeX,

                    // dejamos un pequeño espacio sobre el suelo
                    0.05f,

                    // obtenemos su posicion en el eje z
                    -(row - 1) * cellSizeZ
                );

                // dibujamos los limites de cada casilla
                Gizmos.DrawWireCube(

                    // posicion donde vamos a dibujar la casilla
                    position,

                    // definimos las dimensiones de la casilla
                    new Vector3(
                        cellSizeX,
                        0.02f,
                        cellSizeZ
                    )
                );

                // dibujamos un punto en el centro de cada casilla
                Gizmos.DrawSphere(position, 0.15f);
            }
        }

        // regresamos los gizmos a su configuracion original
        Gizmos.matrix = previousMatrix;
    }
}
