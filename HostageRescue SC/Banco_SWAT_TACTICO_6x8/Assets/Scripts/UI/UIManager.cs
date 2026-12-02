using UnityEngine;
using UnityEngine.UI;

// clase que presenta la informacion de la simulacion
public class UIManager : MonoBehaviour
{
    [Header("Referencias")]
    public GameManager gameManager;
    public PoliceController[] officers;

    [Header("Estadisticas")]
    public Text rescuedText;
    public Text lostText;
    public Text damageText;
    public Text turnText;
    public Text statusText;
    public Text seedText;

    [Header("Unidades")]
    public Text[] officerNames;
    public Text[] officerPositions;
    public Text[] officerDetails;
    public Image[] officerCards;

    [Header("Controles")]
    public Button randomButton;
    public Button coordinatedButton;
    public Button startButton;
    public Button pauseButton;
    public Button stepButton;
    public Button restartButton;
    public Button[] speedButtons;
    public Text connectionText;

    [Header("Resultados")]
    public GameObject resultsPanel;
    public Text resultTitle;
    public Text resultDetails;
    public Button closeResultsButton;

    // velocidades disponibles para la reproduccion
    private readonly float[] speeds = { 0.5f, 1f, 2f, 4f };

    // colores de los controles
    private readonly Color selected = new Color32(37, 99, 235, 255);
    private readonly Color normal = new Color32(39, 52, 68, 255);
    private readonly Color activeCard = new Color32(34, 60, 89, 255);
    private readonly Color normalCard = new Color32(30, 41, 55, 255);

    // guardamos si el usuario cerro los resultados
    private bool resultsDismissed;
    private GameManager.GameState lastState;

    // funcion que se ejecuta al iniciar el juego
    private void Start()
    {
        // si falta el administrador de la partida
        if (gameManager == null)
        {
            // entonces detenemos la interfaz
            Debug.LogError("Falta asignar GameManager en UIManager");
            enabled = false;
            return;
        }

        // conectamos los controles de configuracion local
        randomButton.onClick.AddListener(gameManager.SelectRandom);
        coordinatedButton.onClick.AddListener(gameManager.SelectCoordinated);

        // recorremos las opciones de velocidad
        for (int i = 0; i < speedButtons.Length && i < speeds.Length; i++)
        {
            // guardamos la velocidad correspondiente a este boton
            float speed = speeds[i];
            speedButtons[i].onClick.AddListener(() => gameManager.SetSpeed(speed));
        }

        // permitimos cerrar la ventana de resultados
        closeResultsButton.onClick.AddListener(DismissResults);

        // dejamos desactivados los controles que necesitan mesa
        startButton.interactable = false;
        pauseButton.interactable = false;
        stepButton.interactable = false;
        restartButton.interactable = false;

        // informamos que todavia no existe una conexion
        connectionText.text = "API PENDIENTE";

        // actualizamos la informacion inicial
        Refresh();
    }

    // actualizamos la interfaz despues de los movimientos
    private void LateUpdate()
    {
        Refresh();
    }

    // funcion para presentar la informacion actual
    public void Refresh()
    {
        // si falta el administrador de la partida
        if (gameManager == null)
            return;

        // mostramos los contadores recibidos por el administrador
        rescuedText.text = $"{gameManager.rescuedHostages} / {gameManager.rescueGoal}";
        lostText.text = $"{gameManager.lostHostages} / {gameManager.lossLimit}";
        damageText.text = $"{gameManager.structuralDamage} / {gameManager.damageLimit}";
        turnText.text = gameManager.currentTurn.ToString("D3");
        seedText.text = $"Semilla {gameManager.seed}";

        // mostramos el estado actual sin calcular resultados nuevos
        switch (gameManager.state)
        {
            case GameManager.GameState.Running:
                statusText.text = gameManager.paused ? "PAUSADA" : "EN CURSO";
                break;
            case GameManager.GameState.Victory:
                statusText.text = "VICTORIA";
                break;
            case GameManager.GameState.Defeat:
                statusText.text = "DERROTA";
                break;
            case GameManager.GameState.Collapse:
                statusText.text = "DERRUMBE";
                break;
            default:
                statusText.text = "EN ESPERA";
                break;
        }

        // destacamos la estrategia seleccionada
        bool coordinated = gameManager.strategy == "coordinated" ||
            gameManager.strategy == "coordinada";
        PaintButton(randomButton, !coordinated);
        PaintButton(coordinatedButton, coordinated);

        // evitamos cambiar de estrategia durante una partida
        bool canSelect = gameManager.state == GameManager.GameState.Waiting;
        randomButton.interactable = canSelect;
        coordinatedButton.interactable = canSelect;

        // destacamos la velocidad seleccionada
        for (int i = 0; i < speedButtons.Length && i < speeds.Length; i++)
            PaintButton(speedButtons[i], Mathf.Approximately(gameManager.simulationSpeed, speeds[i]));

        // recorremos los policias de la escena
        for (int i = 0; i < officers.Length; i++)
        {
            PoliceController officer = officers[i];
            if (officer == null)
                continue;

            bool active = gameManager.activePoliceID == officer.policeID;
            officerNames[i].text = officer.policeName.ToUpperInvariant() + (active ? "  |  ACTIVO" : "");
            officerPositions[i].text = $"Casilla ({officer.row}, {officer.column})";
            officerCards[i].color = active ? activeCard : normalCard;
        }

        // si cambio el estado de la partida
        if (lastState != gameManager.state)
        {
            // entonces permitimos mostrar un nuevo resultado
            resultsDismissed = false;
            lastState = gameManager.state;
        }

        // solo mostramos resultados si mesa o una prueba los establecio
        bool showResults = gameManager.IsFinished() && !resultsDismissed;
        resultsPanel.SetActive(showResults);

        if (showResults)
        {
            resultTitle.text = statusText.text;
            resultDetails.text = $"Rescatados: {gameManager.rescuedHostages}\n" +
                $"Perdidos: {gameManager.lostHostages}\n" +
                $"Daño estructural: {gameManager.structuralDamage}\n" +
                $"Turnos: {gameManager.currentTurn}";
        }
    }

    // funcion para indicar los datos reales de un policia cuando conectemos mesa
    public void ApplyOfficerDetails(int policeID, string role, int actionPoints, bool escorting)
    {
        for (int i = 0; i < officers.Length; i++)
        {
            if (officers[i] == null || officers[i].policeID != policeID)
                continue;

            officerDetails[i].text = $"{role}  |  PA {actionPoints}\n" +
                (escorting ? "Escoltando rehen" : "Sin escolta");
            return;
        }
    }

    // funcion para destacar un boton seleccionado
    private void PaintButton(Button button, bool isSelected)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = isSelected ? selected : normal;
        colors.selectedColor = colors.normalColor;
        button.colors = colors;
    }

    // funcion para cerrar el resultado sin reiniciar la partida
    public void DismissResults()
    {
        resultsDismissed = true;
        resultsPanel.SetActive(false);
    }
}
