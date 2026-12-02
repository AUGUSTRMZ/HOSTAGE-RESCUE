
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

// herramienta para importar las coordenadas del banco
public static class BoardMapper
{
    // estructura de cada elemento del mapa
    [Serializable]
    private class MapElement
    {
        public int id;
        public string objeto;
        public int[] a;
        public int[] b;
        public int[] casilla;
    }

    // estructura principal del archivo json
    [Serializable]
    private class BoardData
    {
        public MapElement[] muros_destructibles;
        public MapElement[] puertas;
        public MapElement[] bombas_fijas;
    }

    // agregamos una opcion al menu superior de unity
    [MenuItem("Tools/Hostage Rescue/Importar mapa")]
    public static void ImportMap()
    {
        // si estamos ejecutando el juego
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            // entonces detenemos la importacion
            Debug.LogError("Debes salir del modo Play");
            return;
        }

        // abrimos una ventana para seleccionar el json
        string path = EditorUtility.OpenFilePanel(
            "Seleccionar mapa del banco",
            "",
            "json"
        );

        // si no seleccionamos un archivo
        if (string.IsNullOrEmpty(path))
            return;

        try
        {
            // leemos el contenido del archivo
            string json = File.ReadAllText(path);

            // convertimos el json en objetos de csharp
            BoardData data =
                JsonUtility.FromJson<BoardData>(json);

            // obtenemos la escena actual
            Scene scene = SceneManager.GetActiveScene();

            // buscamos los controladores de la escena
            GridManager[] grids =
                FindInScene<GridManager>(scene);

            WallController[] walls =
                FindInScene<WallController>(scene);

            DoorController[] doors =
                FindInScene<DoorController>(scene);

            BombController[] bombs =
                FindInScene<BombController>(scene);

            // verificamos que exista una sola cuadricula
            if (grids.Length != 1 || grids[0].origin == null)
                throw new Exception("GridManager no valido");

            GridManager grid = grids[0];

            // verificamos las dimensiones del banco
            if (grid.rows != 6 || grid.columns != 8)
                throw new Exception("Dimensiones incorrectas");

            // validamos los identificadores antes de cambiar algo
            ValidateIDs(
                data.muros_destructibles,
                walls.Select(w => w.wallID).ToArray(),
                "muros",
                8
            );

            ValidateIDs(
                data.puertas,
                doors.Select(d => d.doorID).ToArray(),
                "puertas",
                4
            );

            ValidateIDs(
                data.bombas_fijas,
                bombs.Select(b => b.bombID).ToArray(),
                "bombas",
                5
            );

            // validamos las coordenadas de los muros
            foreach (MapElement item in data.muros_destructibles)
                ValidateEdge(item, grid);

            // validamos las coordenadas de las puertas
            foreach (MapElement item in data.puertas)
                ValidateEdge(item, grid);

            // validamos las coordenadas de las bombas
            foreach (MapElement item in data.bombas_fijas)
                ValidateCell(item.casilla, grid);

            // registramos los cambios para poder deshacerlos
            Undo.IncrementCurrentGroup();

            int undoGroup = Undo.GetCurrentGroup();

            Undo.SetCurrentGroupName("Importar mapa del banco");

            // recorremos los muros del archivo
            foreach (MapElement item in data.muros_destructibles)
            {
                // buscamos el muro por su identificador
                WallController wall = walls.First(
                    w => w.wallID == item.id
                );

                // guardamos el estado anterior
                Undo.RecordObject(wall, "Configurar muro");

                // asignamos las coordenadas del muro
                wall.rowA = item.a[0];
                wall.columnA = item.a[1];

                wall.rowB = item.b[0];
                wall.columnB = item.b[1];

                // registramos los cambios
                SaveChanges(wall);

                Debug.Log(
                    $"Muro {item.id} configurado " +
                    $"({wall.rowA},{wall.columnA}) - " +
                    $"({wall.rowB},{wall.columnB})",
                    wall
                );
            }

            // recorremos las puertas del archivo
            foreach (MapElement item in data.puertas)
            {
                // buscamos la puerta por su identificador
                DoorController door = doors.First(
                    d => d.doorID == item.id
                );

                // guardamos el estado anterior
                Undo.RecordObject(door, "Configurar puerta");

                // asignamos las coordenadas de la puerta
                door.rowA = item.a[0];
                door.columnA = item.a[1];

                door.rowB = item.b[0];
                door.columnB = item.b[1];

                // registramos los cambios
                SaveChanges(door);

                Debug.Log(
                    $"Puerta {item.id} configurada " +
                    $"({door.rowA},{door.columnA}) - " +
                    $"({door.rowB},{door.columnB})",
                    door
                );
            }

            // recorremos las bombas del archivo
            foreach (MapElement item in data.bombas_fijas)
            {
                // buscamos la bomba por su identificador
                BombController bomb = bombs.First(
                    b => b.bombID == item.id
                );

                // guardamos el estado anterior
                Undo.RecordObject(bomb, "Configurar bomba");

                // asignamos las coordenadas de la bomba
                bomb.row = item.casilla[0];
                bomb.column = item.casilla[1];

                // asignamos la referencia a la cuadricula
                bomb.grid = grid;

                // no usamos setposition porque las bombas son fijas

                // registramos los cambios
                SaveChanges(bomb);

                Debug.Log(
                    $"Bomba {item.id} configurada " +
                    $"({bomb.row},{bomb.column})",
                    bomb
                );
            }

            // agrupamos todos los cambios realizados
            Undo.CollapseUndoOperations(undoGroup);

            // indicamos que la escena tiene cambios pendientes
            EditorSceneManager.MarkSceneDirty(scene);

            // mostramos el resultado de la importacion
            EditorUtility.DisplayDialog(
                "Mapa importado",
                "Muros configurados: " + walls.Length +
                "\nPuertas configuradas: " + doors.Length +
                "\nBombas configuradas: " + bombs.Length +
                "\n\nGuarda la escena con Ctrl + S",
                "Aceptar"
            );

            Debug.Log("Importacion del mapa completada");
        }

        // si ocurre un error durante la importacion
        catch (Exception error)
        {
            // entonces mostramos el motivo del error
            Debug.LogError(error.Message);

            EditorUtility.DisplayDialog(
                "Error de importacion",
                error.Message,
                "Aceptar"
            );
        }
    }

    // funcion para buscar componentes de la escena actual
    private static T[] FindInScene<T>(Scene scene)
        where T : Component
    {
        return scene.GetRootGameObjects()
            .SelectMany(root =>
                root.GetComponentsInChildren<T>(true))
            .ToArray();
    }

    // funcion para validar los identificadores
    private static void ValidateIDs(
        MapElement[] elements,
        int[] sceneIDs,
        string elementType,
        int expectedCount)
    {
        // verificamos la cantidad de elementos
        if (elements == null ||
            elements.Length != expectedCount ||
            sceneIDs.Length != expectedCount)
        {
            throw new Exception(
                $"Cantidad incorrecta de {elementType}"
            );
        }

        // obtenemos los identificadores del archivo
        int[] jsonIDs = elements.Select(e => e.id).ToArray();

        // verificamos que no existan identificadores repetidos
        if (sceneIDs.Distinct().Count() != sceneIDs.Length ||
            jsonIDs.Distinct().Count() != jsonIDs.Length)
        {
            throw new Exception(
                $"IDs repetidos en {elementType}"
            );
        }

        // verificamos que los identificadores coincidan
        if (!new HashSet<int>(sceneIDs).SetEquals(jsonIDs))
        {
            throw new Exception(
                $"Los IDs de {elementType} no coinciden"
            );
        }
    }

    // funcion para validar una casilla
    private static void ValidateCell(
        int[] cell,
        GridManager grid)
    {
        // si las coordenadas no son validas
        if (cell == null ||
            cell.Length != 2 ||
            !grid.IsValidPosition(cell[0], cell[1]))
        {
            // entonces detenemos la importacion
            throw new Exception("Coordenada no valida");
        }
    }

    // funcion para validar el borde entre dos casillas
    private static void ValidateEdge(
        MapElement item,
        GridManager grid)
    {
        // validamos ambas casillas
        ValidateCell(item.a, grid);
        ValidateCell(item.b, grid);

        // si las casillas no son vecinas
        if (!grid.AreAdjacent(
            item.a[0],
            item.a[1],
            item.b[0],
            item.b[1]))
        {
            // entonces el borde no es valido
            throw new Exception(
                $"Borde incorrecto en {item.objeto}"
            );
        }
    }

    // funcion para conservar los cambios de cada componente
    private static void SaveChanges(Component component)
    {
        // guardamos los cambios de las instancias de prefabs
        PrefabUtility.RecordPrefabInstancePropertyModifications(
            component
        );

        // indicamos que el componente fue modificado
        EditorUtility.SetDirty(component);
    }
}
