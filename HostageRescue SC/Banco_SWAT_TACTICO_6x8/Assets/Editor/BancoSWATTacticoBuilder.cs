#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class BancoSWATTacticoBuilder
{
    const int COLS = 8;
    const int ROWS = 6;
    const float CELL = 5f;        // casilla grande para que el escenario no se vea pequeno
    const float FLOOR_THICK = 0.12f;
    const float WALL_H = 3.2f;
    const float WALL_T = 0.22f;
    const string ROOT_FOLDER = "Assets/BancoSWAT_Tactico";

    static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
    static Transform root;
    static Transform floorRoot;
    static Transform wallRoot;
    static Transform textRoot;

    // distribucion 8 x 6 dividida en 9 zonas rectangulares
    // columnas: 2 | 4 | 2
    // filas:    2 | 2 | 2
    static readonly string[,] Grid = new string[ROWS, COLS]
    {
        { "VESTIBULO", "VESTIBULO", "CAJAS", "CAJAS", "CAJAS", "CAJAS", "GERENCIA", "GERENCIA" },
        { "VESTIBULO", "VESTIBULO", "CAJAS", "CAJAS", "CAJAS", "CAJAS", "GERENCIA", "GERENCIA" },
        { "ESPERA", "ESPERA", "HALL", "HALL", "HALL", "HALL", "ARCHIVO", "ARCHIVO" },
        { "ESPERA", "ESPERA", "HALL", "HALL", "HALL", "HALL", "ARCHIVO", "ARCHIVO" },
        { "JUNTAS", "JUNTAS", "BOVEDA", "BOVEDA", "BOVEDA", "BOVEDA", "CAJAS SEGURIDAD", "CAJAS SEGURIDAD" },
        { "JUNTAS", "JUNTAS", "BOVEDA", "BOVEDA", "BOVEDA", "BOVEDA", "CAJAS SEGURIDAD", "CAJAS SEGURIDAD" }
    };

    [MenuItem("Tools/Banco SWAT/Generar mapa tactico 6x8 limpio")]
    public static void Generate()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder("Assets", "Scenes");
        EnsureFolder("Assets", "BancoSWAT_Tactico");
        EnsureFolder(ROOT_FOLDER, "Materials");

        BuildMaterials();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        root = NewGroup("BANCO_SWAT_TACTICO_6x8");
        floorRoot = NewGroup("01_Piso_y_casillas", root);
        wallRoot = NewGroup("02_Muros_y_limites", root);
        textRoot = NewGroup("03_Textos_de_zona", root);

        BuildTiles();
        BuildRoomLabels();
        BuildPerimeterWalls();
        BuildPartitionWalls();
        BuildCameraAndLight();

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.86f, 0.88f, 0.90f);
        RenderSettings.fog = false;

        string path = "Assets/Scenes/Banco_SWAT_TACTICO_6x8.unity";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (SceneView.lastActiveSceneView != null)
        {
            SceneView.lastActiveSceneView.orthographic = true;
            SceneView.lastActiveSceneView.LookAt(new Vector3(COLS * CELL * 0.5f, 0f, ROWS * CELL * 0.5f), Quaternion.Euler(90f, 0f, 0f), 34f);
            SceneView.lastActiveSceneView.Repaint();
        }

        EditorUtility.DisplayDialog(
            "Banco SWAT",
            "Se genero la escena limpia en:\nAssets/Scenes/Banco_SWAT_TACTICO_6x8.unity\n\n" +
            "- 8 x 6 casillas\n" +
            "- casillas grandes de 5 x 5 m\n" +
            "- sin amueblado\n" +
            "- sin fotos ni letreros en muros\n" +
            "- un solo nombre por zona en el piso",
            "OK");
    }

    static void EnsureFolder(string parent, string folder)
    {
        string full = parent + "/" + folder;
        if (!AssetDatabase.IsValidFolder(full)) AssetDatabase.CreateFolder(parent, folder);
    }

    static Shader ChooseShader()
    {
        Shader s = null;
        if (GraphicsSettings.currentRenderPipeline != null)
        {
            s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("HDRP/Lit");
        }
        if (s == null) s = Shader.Find("Standard");
        if (s == null) s = Shader.Find("Unlit/Color");
        return s;
    }

    static Material MakeMat(string name, Color color, float metallic = 0f, float smoothness = 0.25f)
    {
        string path = ROOT_FOLDER + "/Materials/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = ChooseShader();
        if (m == null)
        {
            m = new Material(shader);
            m.name = name;
            AssetDatabase.CreateAsset(m, path);
        }
        else if (m.shader != shader)
        {
            m.shader = shader;
        }

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void BuildMaterials()
    {
        Mats.Clear();
        Mats["grid"] = MakeMat("01_Grid", new Color(0.18f, 0.21f, 0.24f), 0.0f, 0.20f);
        Mats["vestibulo"] = MakeMat("02_Vestibulo", new Color(0.82f, 0.84f, 0.86f), 0.02f, 0.45f);
        Mats["cajas"] = MakeMat("03_Cajas", new Color(0.79f, 0.83f, 0.88f), 0.02f, 0.43f);
        Mats["gerencia"] = MakeMat("04_Gerencia", new Color(0.83f, 0.86f, 0.80f), 0.02f, 0.38f);
        Mats["espera"] = MakeMat("05_Espera", new Color(0.88f, 0.83f, 0.80f), 0.02f, 0.32f);
        Mats["hall"] = MakeMat("06_Hall", new Color(0.85f, 0.85f, 0.81f), 0.02f, 0.36f);
        Mats["archivo"] = MakeMat("07_Archivo", new Color(0.81f, 0.85f, 0.86f), 0.02f, 0.30f);
        Mats["juntas"] = MakeMat("08_Juntas", new Color(0.84f, 0.80f, 0.87f), 0.02f, 0.30f);
        Mats["boveda"] = MakeMat("09_Boveda", new Color(0.72f, 0.74f, 0.76f), 0.08f, 0.42f);
        Mats["seguridad"] = MakeMat("10_CajasSeg", new Color(0.78f, 0.82f, 0.78f), 0.03f, 0.34f);
        Mats["wall"] = MakeMat("11_Wall", new Color(0.40f, 0.44f, 0.49f), 0.08f, 0.35f);
        Mats["trim"] = MakeMat("12_Trim", new Color(0.24f, 0.26f, 0.29f), 0.12f, 0.32f);
        Mats["label"] = MakeMat("13_Label", new Color(0.12f, 0.14f, 0.16f), 0f, 0.15f);
        Mats["reference"] = MakeMat("14_Reference", new Color(0.92f, 0.20f, 0.20f), 0f, 0.15f);
    }

    static Transform NewGroup(string name, Transform parent = null)
    {
        GameObject g = new GameObject(name);
        if (parent != null) g.transform.SetParent(parent, false);
        return g.transform;
    }

    static GameObject CreateCube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool withCollider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!withCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static string ZoneKey(string zone)
    {
        if (zone == "VESTIBULO") return "vestibulo";
        if (zone == "CAJAS") return "cajas";
        if (zone == "GERENCIA") return "gerencia";
        if (zone == "ESPERA") return "espera";
        if (zone == "HALL") return "hall";
        if (zone == "ARCHIVO") return "archivo";
        if (zone == "JUNTAS") return "juntas";
        if (zone == "BOVEDA") return "boveda";
        return "seguridad";
    }

    static void BuildTiles()
    {
        // base general oscura muy delgada para que se vean las lineas entre casillas
        CreateCube("Base", floorRoot, new Vector3(COLS * CELL * 0.5f, -0.08f, ROWS * CELL * 0.5f), new Vector3(COLS * CELL, 0.04f, ROWS * CELL), Mats["grid"]);

        for (int r = 0; r < ROWS; r++)
        {
            for (int c = 0; c < COLS; c++)
            {
                string zone = Grid[r, c];
                string zoneKey = ZoneKey(zone);
                float x = c * CELL + CELL * 0.5f;
                float z = (ROWS - 1 - r) * CELL + CELL * 0.5f;
                CreateCube(
                    $"Tile_{r}_{c}_{zone}",
                    floorRoot,
                    new Vector3(x, 0f, z),
                    new Vector3(CELL - 0.18f, FLOOR_THICK, CELL - 0.18f),
                    Mats[zoneKey],
                    false);
            }
        }
    }

    static void AddLabel(string text, Vector3 pos, Vector3 scale)
    {
        GameObject go = new GameObject("Label_" + text);
        go.transform.SetParent(textRoot, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = scale;

        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = 0.2f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(0.10f, 0.11f, 0.12f);

        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = Mats["label"];
    }

    static void BuildRoomLabels()
    {
        AddLabel("VESTIBULO", new Vector3(5f, 0.07f, 25f), Vector3.one);
        AddLabel("CAJAS", new Vector3(20f, 0.07f, 25f), Vector3.one * 1.2f);
        AddLabel("GERENCIA", new Vector3(35f, 0.07f, 25f), Vector3.one * 0.95f);

        AddLabel("ESPERA", new Vector3(5f, 0.07f, 15f), Vector3.one * 1.1f);
        AddLabel("HALL", new Vector3(20f, 0.07f, 15f), Vector3.one * 1.3f);
        AddLabel("ARCHIVO", new Vector3(35f, 0.07f, 15f), Vector3.one);

        AddLabel("JUNTAS", new Vector3(5f, 0.07f, 5f), Vector3.one * 1.05f);
        AddLabel("BOVEDA", new Vector3(20f, 0.07f, 5f), Vector3.one * 1.05f);
        AddLabel("CAJAS SEGURIDAD", new Vector3(35f, 0.07f, 5f), Vector3.one * 0.63f);
    }

    static void BuildPerimeterWalls()
    {
        float width = COLS * CELL;
        float depth = ROWS * CELL;
        float y = WALL_H * 0.5f;

        // norte
        CreateCube("Wall_North", wallRoot, new Vector3(width * 0.5f, y, depth - WALL_T * 0.5f), new Vector3(width, WALL_H, WALL_T), Mats["wall"]);
        // sur con apertura de entrada al vestíbulo
        CreateCube("Wall_South_Left", wallRoot, new Vector3(7.5f, y, WALL_T * 0.5f), new Vector3(15f, WALL_H, WALL_T), Mats["wall"]);
        CreateCube("Wall_South_Right", wallRoot, new Vector3(27.5f, y, WALL_T * 0.5f), new Vector3(25f, WALL_H, WALL_T), Mats["wall"]);
        // oeste y este
        CreateCube("Wall_West", wallRoot, new Vector3(WALL_T * 0.5f, y, depth * 0.5f), new Vector3(WALL_T, WALL_H, depth), Mats["wall"]);
        CreateCube("Wall_East", wallRoot, new Vector3(width - WALL_T * 0.5f, y, depth * 0.5f), new Vector3(WALL_T, WALL_H, depth), Mats["wall"]);
    }

    static void BuildVerticalBoundary(float x, float zMin, float zMax, float doorCenterZ, float doorWidth, string name)
    {
        float y = WALL_H * 0.5f;
        float lowerLen = Mathf.Max(0f, doorCenterZ - doorWidth * 0.5f - zMin);
        float upperLen = Mathf.Max(0f, zMax - (doorCenterZ + doorWidth * 0.5f));

        if (lowerLen > 0.01f)
        {
            CreateCube(name + "_A", wallRoot,
                new Vector3(x, y, zMin + lowerLen * 0.5f),
                new Vector3(WALL_T, WALL_H, lowerLen), Mats["wall"]);
        }
        if (upperLen > 0.01f)
        {
            CreateCube(name + "_B", wallRoot,
                new Vector3(x, y, zMax - upperLen * 0.5f),
                new Vector3(WALL_T, WALL_H, upperLen), Mats["wall"]);
        }
    }

    static void BuildHorizontalBoundary(float z, float xMin, float xMax, float doorCenterX, float doorWidth, string name)
    {
        float y = WALL_H * 0.5f;
        float leftLen = Mathf.Max(0f, doorCenterX - doorWidth * 0.5f - xMin);
        float rightLen = Mathf.Max(0f, xMax - (doorCenterX + doorWidth * 0.5f));

        if (leftLen > 0.01f)
        {
            CreateCube(name + "_A", wallRoot,
                new Vector3(xMin + leftLen * 0.5f, y, z),
                new Vector3(leftLen, WALL_H, WALL_T), Mats["wall"]);
        }
        if (rightLen > 0.01f)
        {
            CreateCube(name + "_B", wallRoot,
                new Vector3(xMax - rightLen * 0.5f, y, z),
                new Vector3(rightLen, WALL_H, WALL_T), Mats["wall"]);
        }
    }

    static void BuildPartitionWalls()
    {
        // limites entre columnas de zonas x = 10 y x = 30
        // tramo superior: z 20 a 30
        BuildVerticalBoundary(10f, 20f, 30f, 25f, 2.4f, "V_10_top");
        BuildVerticalBoundary(30f, 20f, 30f, 25f, 2.4f, "V_30_top");
        // tramo medio: z 10 a 20
        BuildVerticalBoundary(10f, 10f, 20f, 15f, 2.4f, "V_10_mid");
        BuildVerticalBoundary(30f, 10f, 20f, 15f, 2.4f, "V_30_mid");
        // tramo inferior: z 0 a 10
        BuildVerticalBoundary(10f, 0f, 10f, 5f, 2.4f, "V_10_bot");
        BuildVerticalBoundary(30f, 0f, 10f, 5f, 2.4f, "V_30_bot");

        // limites entre filas de zonas z = 10 y z = 20
        // bloque izquierdo: x 0 a 10
        BuildHorizontalBoundary(20f, 0f, 10f, 5f, 2.4f, "H_20_left");
        BuildHorizontalBoundary(10f, 0f, 10f, 5f, 2.4f, "H_10_left");
        // bloque central: x 10 a 30
        BuildHorizontalBoundary(20f, 10f, 30f, 20f, 2.8f, "H_20_mid");
        BuildHorizontalBoundary(10f, 10f, 30f, 20f, 2.8f, "H_10_mid");
        // bloque derecho: x 30 a 40
        BuildHorizontalBoundary(20f, 30f, 40f, 35f, 2.4f, "H_20_right");
        BuildHorizontalBoundary(10f, 30f, 40f, 35f, 2.4f, "H_10_right");
    }

    static void BuildCameraAndLight()
    {
        GameObject lightGO = new GameObject("Directional Light");
        Light light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = Color.white;
        light.intensity = 1.12f;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

        GameObject camGO = new GameObject("Main Camera");
        Camera cam = camGO.AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.88f, 0.90f, 0.93f);
        cam.orthographic = true;
        cam.orthographicSize = 17f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;
        cam.transform.position = new Vector3(COLS * CELL * 0.5f, 35f, ROWS * CELL * 0.5f);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }
}
#endif
