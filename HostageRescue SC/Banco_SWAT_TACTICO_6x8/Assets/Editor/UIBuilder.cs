using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// herramienta de editor para construir la interfaz tactica
public static class UIBuilder
{
    private static Font font;
    private static readonly Color background = new Color32(16, 23, 32, 250);
    private static readonly Color sidebar = new Color32(24, 34, 46, 248);
    private static readonly Color card = new Color32(30, 41, 55, 255);
    private static readonly Color white = new Color32(237, 242, 248, 255);
    private static readonly Color muted = new Color32(158, 174, 192, 255);
    private static readonly Color blue = new Color32(37, 99, 235, 255);
    private static readonly Color green = new Color32(74, 222, 128, 255);
    private static readonly Color red = new Color32(248, 113, 113, 255);
    private static readonly Color amber = new Color32(251, 191, 36, 255);
    private static readonly Color[] unitColors = {
        new Color32(59,130,246,255), new Color32(239,68,68,255),
        new Color32(34,197,94,255), new Color32(234,179,8,255),
        new Color32(249,115,22,255), new Color32(168,85,247,255)
    };

    // agregamos la herramienta al menu superior
    [MenuItem("Tools/Hostage Rescue/Construir interfaz")]
    public static void Build()
    {
        // si estamos ejecutando el juego
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            // entonces detenemos la herramienta
            Debug.LogError("Sal del modo Play antes de construir la interfaz");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();

        // buscamos los objetos de la escena actual
        Canvas canvas = FindInScene<Canvas>(scene).FirstOrDefault(c => c.name == "SimulationUI");
        GameManager[] managers = FindInScene<GameManager>(scene);
        PoliceController[] officers = FindInScene<PoliceController>(scene)
            .OrderBy(p => p.policeID).ToArray();

        // verificamos que existan todas las referencias necesarias
        if (canvas == null || managers.Length != 1 || officers.Length != 6 ||
            !officers.Select(p => p.policeID).SequenceEqual(Enumerable.Range(0, 6)))
        {
            EditorUtility.DisplayDialog("Faltan referencias",
                "Se necesita SimulationUI un GameManager y seis policias con IDs del 0 al 5", "Aceptar");
            return;
        }

        // obtenemos una fuente integrada en unity
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
        {
            Debug.LogError("No se encontro la fuente de la interfaz");
            return;
        }

        // buscamos una interfaz generada anteriormente
        Transform previous = canvas.transform.Find("GeneratedHUD");
        if (previous != null && !EditorUtility.DisplayDialog("Reconstruir interfaz",
            "Se reemplazara solamente GeneratedHUD y su contenido", "Reconstruir", "Cancelar"))
            return;

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Construir interfaz tactica");
        if (previous != null)
            Undo.DestroyObjectImmediate(previous.gameObject);

        // creamos el contenedor sin cubrir la vista central
        RectTransform root = RectObject("GeneratedHUD", canvas.transform, 0, 0, 1, 1);
        UIManager ui = Undo.AddComponent<UIManager>(root.gameObject);
        ui.gameManager = managers[0];
        ui.officers = officers;

        // construimos la barra superior
        RectTransform top = Panel("TopPanel", root, background, 0, 0.90f, 1, 1);
        Label("Title", top, "HOSTAGE RESCUE", 28, white, 0.015f, .40f, .27f, .94f, true);
        Label("Subtitle", top, "CENTRO DE OPERACIONES  /  SWAT", 15, muted, .015f, .08f, .27f, .42f);
        ui.statusText = Label("StatusText", top, "EN ESPERA", 18, amber, .275f, .12f, .40f, .86f, true);
        ui.rescuedText = Metric(top, "Rescued", "RESCATADOS", green, .41f, .55f);
        ui.lostText = Metric(top, "Lost", "PERDIDOS", red, .56f, .70f);
        ui.damageText = Metric(top, "Damage", "DAÑO ESTRUCTURAL", amber, .71f, .85f);
        ui.turnText = Metric(top, "Turn", "TURNO", white, .86f, .985f);

        // construimos el panel de unidades
        RectTransform agents = Panel("AgentsPanel", root, sidebar, .82f, .09f, 1, .90f);
        Label("AgentsTitle", agents, "UNIDADES SWAT", 23, white, .045f, .93f, .96f, .99f, true);
        Label("AgentsSubtitle", agents, "6 agentes en el tablero", 15, muted, .045f, .885f, .96f, .935f);
        ui.officerNames = new Text[6];
        ui.officerPositions = new Text[6];
        ui.officerDetails = new Text[6];
        ui.officerCards = new Image[6];

        // creamos una tarjeta para cada policia
        for (int i = 0; i < officers.Length; i++)
        {
            float upper = .875f - i * .143f;
            RectTransform unit = Panel("Officer_" + officers[i].policeID, agents, card,
                .045f, upper - .132f, .955f, upper);
            ui.officerCards[i] = unit.GetComponent<Image>();
            Panel("Color", unit, unitColors[officers[i].policeID], 0, 0, .018f, 1);
            ui.officerNames[i] = Label("Name", unit, officers[i].policeName.ToUpperInvariant(),
                22, white, .055f, .65f, .97f, .97f, true);
            ui.officerPositions[i] = Label("Position", unit, $"Casilla ({officers[i].row}, {officers[i].column})",
                17, muted, .055f, .39f, .97f, .65f);
            ui.officerDetails[i] = Label("Details", unit, "Rol --  |  PA --\nEscolta --",
                15, muted, .055f, .04f, .97f, .39f);
        }

        // construimos la barra inferior de controles
        RectTransform controls = Panel("ControlsPanel", root, background, 0, 0, 1, .09f);
        Label("StrategyLabel", controls, "ESTRATEGIA", 14, muted, .015f, .65f, .245f, .95f, true);
        ui.randomButton = MakeButton("RandomButton", controls, "Aleatoria", .015f, .13f, .13f, .64f);
        ui.coordinatedButton = MakeButton("CoordinatedButton", controls, "Coordinada", .135f, .13f, .25f, .64f);
        ui.connectionText = Label("Connection", controls, "API PENDIENTE", 15, amber, .265f, .52f, .39f, .95f, true);
        ui.seedText = Label("Seed", controls, "Semilla 42", 15, muted, .265f, .10f, .39f, .51f);
        ui.startButton = MakeButton("StartButton", controls, "Iniciar", .40f, .16f, .485f, .82f);
        ui.pauseButton = MakeButton("PauseButton", controls, "Pausa", .49f, .16f, .57f, .82f);
        ui.stepButton = MakeButton("StepButton", controls, "Paso", .575f, .16f, .655f, .82f);
        ui.restartButton = MakeButton("RestartButton", controls, "Reiniciar", .66f, .16f, .745f, .82f);
        ui.startButton.interactable = false;
        ui.pauseButton.interactable = false;
        ui.stepButton.interactable = false;
        ui.restartButton.interactable = false;
        Label("SpeedLabel", controls, "VELOCIDAD", 14, muted, .765f, .65f, .985f, .95f, true);
        ui.speedButtons = new Button[4];
        string[] speedLabels = { "0.5x", "1x", "2x", "4x" };
        for (int i = 0; i < 4; i++)
        {
            float left = .765f + i * .055f;
            ui.speedButtons[i] = MakeButton("Speed" + i, controls, speedLabels[i], left, .13f, left + .05f, .64f);
        }

        // construimos la ventana de resultados
        RectTransform results = Panel("ResultsPanel", root, new Color32(0, 0, 0, 176), 0, 0, 1, 1, true);
        RectTransform modal = Panel("ResultCard", results, sidebar, .30f, .25f, .70f, .75f, true);
        Label("ResultLabel", modal, "RESULTADO DE LA OPERACION", 20, muted, .08f, .85f, .92f, .97f, true, TextAnchor.MiddleCenter);
        ui.resultTitle = Label("ResultTitle", modal, "RESULTADO", 48, white, .08f, .65f, .92f, .85f, true, TextAnchor.MiddleCenter);
        ui.resultDetails = Label("ResultDetails", modal, "", 27, white, .14f, .25f, .86f, .64f, false, TextAnchor.MiddleCenter);
        ui.closeResultsButton = MakeButton("CloseResultsButton", modal, "Volver al tablero", .24f, .08f, .76f, .20f);
        ui.resultsPanel = results.gameObject;
        results.gameObject.SetActive(false);

        // guardamos las referencias del administrador visual
        ui.Refresh();
        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject = root.gameObject;
        EditorUtility.DisplayDialog("Interfaz creada", "Se crearon los cuatro paneles y se conecto UIManager. Guarda con Ctrl + S", "Aceptar");
    }

    // funcion para buscar componentes en la escena
    private static T[] FindInScene<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
    }

    // funcion para crear un objeto de interfaz con anclajes relativos
    private static RectTransform RectObject(string name, Transform parent, float x1, float y1, float x2, float y2)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x1, y1);
        rect.anchorMax = new Vector2(x2, y2);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Undo.RegisterCreatedObjectUndo(obj, "Crear " + name);
        return rect;
    }

    // funcion para crear un panel con fondo
    private static RectTransform Panel(string name, Transform parent, Color color,
        float x1, float y1, float x2, float y2, bool blockRaycasts = false)
    {
        RectTransform rect = RectObject(name, parent, x1, y1, x2, y2);
        Image image = Undo.AddComponent<Image>(rect.gameObject);
        image.color = color;
        image.raycastTarget = blockRaycasts;
        return rect;
    }

    // funcion para crear un texto que se ajuste al espacio disponible
    private static Text Label(string name, Transform parent, string value, int size, Color color,
        float x1, float y1, float x2, float y2, bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        RectTransform rect = RectObject(name, parent, x1, y1, x2, y2);
        Text text = Undo.AddComponent<Text>(rect.gameObject);
        text.font = font;
        text.text = value;
        text.color = color;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        text.alignment = alignment;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = size;
        text.raycastTarget = false;
        return text;
    }

    // funcion para crear un contador de la barra superior
    private static Text Metric(Transform parent, string name, string title, Color color, float left, float right)
    {
        RectTransform metric = Panel(name, parent, card, left, .12f, right, .88f);
        Label("Label", metric, title, 15, muted, .04f, .58f, .96f, .96f, true, TextAnchor.MiddleCenter);
        return Label("Value", metric, "0", 34, color, .04f, .04f, .96f, .58f, true, TextAnchor.MiddleCenter);
    }

    // funcion para crear un boton
    private static Button MakeButton(string name, Transform parent, string title, float x1, float y1, float x2, float y2)
    {
        RectTransform rect = Panel(name, parent, Color.white, x1, y1, x2, y2, true);
        Button button = Undo.AddComponent<Button>(rect.gameObject);
        button.targetGraphic = rect.GetComponent<Image>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color32(39, 52, 68, 255);
        colors.highlightedColor = new Color32(64, 83, 105, 255);
        colors.pressedColor = blue;
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color32(38, 43, 51, 255);
        button.colors = colors;
        Label("Text", rect, title, 19, white, .04f, .05f, .96f, .95f, true, TextAnchor.MiddleCenter);
        return button;
    }
}
