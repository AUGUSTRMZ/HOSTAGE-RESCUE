using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// clase que conecta los estados de mesa con los objetos de unity
// aqui no decidimos las acciones de los policias
public class RescueSimulationController : MonoBehaviour
{
    [Header("Referencias de la escena")]
    public RescueApiClient api;
    public GridManager grid;
    public GameManager gameManager;
    public UIManager ui;

    [Header("Prefabs")]
    public GasController gasPrefab;
    public POIController poiPrefab;
    public HostageController hostagePrefab;

    [Header("Contenedores")]
    public Transform gasParent;
    public Transform poiParent;
    public Transform hostageParent;

    [Header("Reproduccion")]
    public float secondsBetweenTurns = 0.3f;

    // guardamos los objetos de la escena por su identificador
    private readonly Dictionary<int, PoliceController> officers = new Dictionary<int, PoliceController>();
    private readonly Dictionary<int, DoorController> doors = new Dictionary<int, DoorController>();
    private readonly Dictionary<int, WallController> walls = new Dictionary<int, WallController>();
    private readonly Dictionary<int, float> movementSpeeds = new Dictionary<int, float>();

    // guardamos los objetos que aparecen y desaparecen durante la partida
    private readonly Dictionary<Vector2Int, GasController> gases = new Dictionary<Vector2Int, GasController>();
    private readonly Dictionary<Vector2Int, POIController> points = new Dictionary<Vector2Int, POIController>();
    private readonly Dictionary<Vector2Int, HostageController> hostages = new Dictionary<Vector2Int, HostageController>();
    private readonly Dictionary<int, HostageController> escorts = new Dictionary<int, HostageController>();

    private bool ready;
    private bool working;
    private RescueState displayedState;
    private int nextHostageID;

    // esperamos a que los controladores y la interfaz hayan iniciado
    private IEnumerator Start()
    {
        yield return null;
        if (api == null) api = FindFirstObjectByType<RescueApiClient>();
        if (grid == null) grid = FindFirstObjectByType<GridManager>();
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (ui == null) ui = FindFirstObjectByType<UIManager>();

        // si falta una referencia necesaria
        if (api == null || grid == null || grid.origin == null || gameManager == null || ui == null ||
            gasPrefab == null || poiPrefab == null || hostagePrefab == null ||
            gasParent == null || poiParent == null || hostageParent == null)
        {
            // entonces informamos el problema sin iniciar una partida
            Debug.LogError("[SIM] Faltan referencias prefabs o contenedores en RescueSimulationController");
            yield break;
        }

        // relacionamos los ids de unity del cero al cinco con los ids de mesa del uno al seis
        foreach (PoliceController officer in FindObjectsByType<PoliceController>(FindObjectsSortMode.None))
        {
            int id = officer.policeID + 1;
            if (officers.ContainsKey(id) || id < 1 || id > 6 || officer.grid != grid || officer.movementSpeed <= 0)
            {
                Debug.LogError("[SIM] Revisa los ids la cuadricula y la velocidad de los policias");
                yield break;
            }
            officers.Add(id, officer);
            movementSpeeds.Add(id, officer.movementSpeed);
        }
        foreach (DoorController door in FindObjectsByType<DoorController>(FindObjectsSortMode.None))
        {
            if (doors.ContainsKey(door.doorID) || door.hinge == null || door.doorModel == null)
            {
                Debug.LogError("[SIM] Puerta duplicada o incompleta");
                yield break;
            }
            doors.Add(door.doorID, door);
        }
        foreach (WallController wall in FindObjectsByType<WallController>(FindObjectsSortMode.None))
        {
            if (walls.ContainsKey(wall.wallID))
            {
                Debug.LogError("[SIM] Id de muro duplicado");
                yield break;
            }
            walls.Add(wall.wallID, wall);
        }
        if (officers.Count != 6 || doors.Count != 4 || walls.Count != 8)
        {
            Debug.LogError("[SIM] Se esperan 6 policias 4 puertas y 8 muros | encontrados " +
                officers.Count + " " + doors.Count + " " + walls.Count);
            yield break;
        }

        // conectamos los botones existentes sin cambiar el script de la interfaz
        gameManager.damageLimit = 25;
        ui.startButton.onClick.AddListener(StartGame);
        ui.pauseButton.onClick.AddListener(TogglePause);
        ui.stepButton.onClick.AddListener(StepOnce);
        ui.restartButton.onClick.AddListener(RestartGame);
        ready = true;
        ui.connectionText.text = "API LISTA";
        RefreshControls();
        Debug.Log("[OK] Escena vinculada | 6 policias | 4 puertas | 8 muros");
        StartCoroutine(AutomaticTurns());
    }

    // actualizamos los botones sin ejecutar reglas del juego
    private void RefreshControls()
    {
        if (!ready) return;
        bool waiting = gameManager.state == GameManager.GameState.Waiting;
        bool running = gameManager.state == GameManager.GameState.Running;
        ui.startButton.interactable = waiting && !working;
        ui.pauseButton.interactable = running;
        ui.stepButton.interactable = running && gameManager.paused && !working;
        ui.restartButton.interactable = !waiting && !working;
        ui.randomButton.interactable = waiting && !working;
        ui.coordinatedButton.interactable = waiting && !working;
    }

    private void LateUpdate()
    {
        RefreshControls();
        // ajustamos solo la velocidad de la animacion
        foreach (var pair in officers)
            pair.Value.movementSpeed = movementSpeeds[pair.Key] * Mathf.Max(0.25f, gameManager.simulationSpeed);
    }

    // creamos una partida y comenzamos su reproduccion
    public void StartGame()
    {
        BeginGame(false);
    }

    // prueba para poder ver el estado inicial antes de avanzar un turno
    [ContextMenu("Crear partida pausada")]
    public void TestInitialState()
    {
        BeginGame(true);
    }

    private void BeginGame(bool paused)
    {
        if (!Application.isPlaying || !ready || working || api.Busy ||
            gameManager.state != GameManager.GameState.Waiting) return;
        working = true;
        StartCoroutine(CreateRoutine(paused));
    }

    private IEnumerator CreateRoutine(bool paused)
    {
        RescueGameResponse response = null;
        string error = null;
        ui.connectionText.text = "CONECTANDO";
        yield return api.CreateGame(gameManager.strategy, gameManager.seed,
            value => response = value, value => error = value);
        if (response == null)
        {
            ReportError(error);
            working = false;
            yield break;
        }
        if (!ValidateState(response.estado) || response.mapa.filas != grid.rows + 2 ||
            response.mapa.columnas != grid.columns + 2)
        {
            ReportError("El mapa o el estado de Mesa no coincide con la escena");
            working = false;
            yield break;
        }
        ClearDynamicObjects();
        ResetDoorsAndWalls();
        displayedState = null;
        ApplySnapshot(response.estado);
        gameManager.paused = paused;
        ui.connectionText.text = "API CONECTADA";
        working = false;
        Debug.Log("[OK] Estado inicial aplicado | partida " + response.id + " | turno " + response.estado.turno +
            " | gas " + response.estado.gas.Length + " | PDI " + response.estado.pdi.Length);
    }

    // pausamos el avance al finalizar el turno que ya se solicito
    public void TogglePause()
    {
        if (!ready || gameManager.state != GameManager.GameState.Running) return;
        gameManager.paused = !gameManager.paused;
        RefreshControls();
    }

    // pedimos un solo turno mientras la partida esta pausada
    [ContextMenu("Avanzar un turno")]
    public void StepOnce()
    {
        if (!ready || working || api.Busy || !gameManager.paused ||
            gameManager.state != GameManager.GameState.Running) return;
        working = true;
        StartCoroutine(StepRoutine());
    }

    private IEnumerator AutomaticTurns()
    {
        while (true)
        {
            if (!working && !api.Busy && !gameManager.paused && gameManager.state == GameManager.GameState.Running)
            {
                working = true;
                yield return StepRoutine();
                yield return new WaitForSeconds(Mathf.Max(0.02f, secondsBetweenTurns) /
                    Mathf.Max(0.25f, gameManager.simulationSpeed));
            }
            else yield return null;
        }
    }

    private IEnumerator StepRoutine()
    {
        RescueState state = null;
        string error = null;
        yield return api.StepGame(value => state = value, value => error = value);
        if (state == null || !ValidateState(state))
        {
            ReportError(error ?? "El estado recibido no coincide con la escena");
            working = false;
            yield break;
        }

        // si mesa devolvio el turno siguiente
        if (displayedState != null && state.version == displayedState.version + 1)
        {
            // entonces reproducimos sus eventos en el orden recibido
            gameManager.ApplyTurn(state.turno, (state.turno - 1) % 6);
            foreach (RescueEvent e in state.eventos)
                yield return PlayEvent(e);
        }
        else if (displayedState != null && state.version != displayedState.version)
        {
            Debug.LogWarning("[SIM] Salto de version | se aplicara el estado completo");
        }

        // el estado final de mesa siempre tiene la ultima palabra
        ApplySnapshot(state);
        ui.connectionText.text = "API CONECTADA";
        working = false;
        Debug.Log("[OK] Turno " + state.turno + " | rescatados " + state.rescatados +
            " | perdidos " + state.perdidos + " | dano " + state.danoExacto);
    }

    // volvemos al menu para seleccionar una estrategia y crear otra partida
    public void RestartGame()
    {
        if (!ready || working || api.Busy) return;
        ClearDynamicObjects();
        ResetDoorsAndWalls();
        foreach (var pair in officers)
        {
            pair.Value.SetPosition(0, pair.Key);
            ui.ApplyOfficerDetails(pair.Key - 1, "Sin asignar", 0, false);
        }
        displayedState = null;
        gameManager.ResetGame();
        ui.connectionText.text = "API LISTA";
        RefreshControls();
    }

    private void ReportError(string error)
    {
        gameManager.paused = true;
        ui.connectionText.text = "API ERROR";
        Debug.LogError("[SIM] " + error);
    }

    // comprobamos ids y bordes para evitar dibujar un mapa distinto al de mesa
    private bool SameEdge(int r1, int c1, int r2, int c2, int a, int b, int c, int d)
    {
        return (r1 == a && c1 == b && r2 == c && c2 == d) ||
            (r1 == c && c1 == d && r2 == a && c2 == b);
    }

    private bool ValidateState(RescueState state)
    {
        if (state == null || state.oficiales == null || state.oficiales.Length != 6) return false;
        HashSet<int> seen = new HashSet<int>();
        foreach (RescueOfficer o in state.oficiales)
            if (!officers.ContainsKey(o.id) || !seen.Add(o.id) || !grid.IsValidPosition(o.fila, o.col)) return false;
        seen.Clear();
        foreach (RescueDoor d in state.puertas)
        {
            DoorController door;
            if (!doors.TryGetValue(d.id, out door) || !seen.Add(d.id) ||
                !SameEdge(d.f1, d.c1, d.f2, d.c2, door.rowA, door.columnA, door.rowB, door.columnB)) return false;
        }
        if (seen.Count != doors.Count) return false;
        seen.Clear();
        foreach (RescueWall w in state.muros)
        {
            if (!w.destructible) continue;
            WallController wall;
            if (!walls.TryGetValue(w.id, out wall) || !seen.Add(w.id) ||
                !SameEdge(w.f1, w.c1, w.f2, w.c2, wall.rowA, wall.columnA, wall.rowB, wall.columnB)) return false;
        }
        return seen.Count == walls.Count;
    }

    private void ResetDoorsAndWalls()
    {
        foreach (var pair in doors)
        {
            // restauramos la puerta incluso si estaba destruida
            pair.Value.state = DoorController.DoorState.Closed;
            pair.Value.doorModel.SetActive(true);
            pair.Value.SetState(DoorController.DoorState.Closed);
        }
        foreach (var pair in walls) pair.Value.ResetWall();
    }

    // reproducimos un evento visual ya decidido por mesa
    private IEnumerator PlayEvent(RescueEvent e)
    {
        Vector2Int cell = new Vector2Int(e.fila, e.col);
        PoliceController officer;
        officers.TryGetValue(e.oficial, out officer);
        switch (e.tipo)
        {
            case "mover":
                if (officer != null)
                {
                    officer.MoveTo(e.fila, e.col);
                    while (officer.IsMoving()) yield return null;
                }
                break;
            case "abrir_puerta":
            case "cerrar_puerta":
                if (officer != null)
                {
                    foreach (var pair in doors)
                    {
                        DoorController d = pair.Value;
                        if (SameEdge(officer.row, officer.column, e.fila, e.col, d.rowA, d.columnA, d.rowB, d.columnB))
                        {
                            d.SetState(e.tipo == "abrir_puerta" ? DoorController.DoorState.Open : DoorController.DoorState.Closed);
                            yield return new WaitForSeconds(0.25f / Mathf.Max(0.25f, gameManager.simulationSpeed));
                            break;
                        }
                    }
                }
                break;
            case "ariete":
                if (officer != null)
                {
                    foreach (var pair in walls)
                    {
                        WallController w = pair.Value;
                        if (SameEdge(officer.row, officer.column, e.fila, e.col, w.rowA, w.columnA, w.rowB, w.columnB))
                        {
                            // el evento corresponde a un golpe confirmado por mesa
                            w.SetDamage(w.damage + 1);
                            break;
                        }
                    }
                }
                break;
            case "quitar_nube":
            case "ventilar":
                SetGas(cell, 0);
                break;
            case "reducir_gas":
                SetGas(cell, 1);
                break;
            case "nuevo_pdi":
                ShowPoint(cell);
                break;
            case "falsa_alarma":
                RemovePoint(cell);
                break;
            case "rehen_encontrado":
                RemovePoint(cell);
                ShowHostage(cell);
                break;
            case "cargar_rehen":
                if (officer != null)
                {
                    RemovePoint(cell);
                    HostageController hostage = ShowHostage(cell);
                    hostages.Remove(cell);
                    RemoveEscort(e.oficial);
                    escorts[e.oficial] = hostage;
                    hostage.StartEscort(officer);
                }
                break;
            case "rescatado":
                RemoveEscort(e.oficial);
                break;
            case "rehen_perdido":
                if (officer != null) RemoveEscort(e.oficial);
                else
                {
                    RemovePoint(cell);
                    RemoveHostage(cell);
                }
                break;
            // los estallidos y la intoxicacion se reflejan con el estado final
            // no inventamos un destino ni una detonacion en unity
        }
    }

    // aplicamos una copia completa del estado que nos envio mesa
    private void ApplySnapshot(RescueState state)
    {
        foreach (RescueOfficer o in state.oficiales)
        {
            PoliceController officer = officers[o.id];
            officer.SetPosition(o.fila, o.col);
            ui.ApplyOfficerDetails(o.id - 1, o.rol, o.pa, o.llevaRehen);
            if (o.llevaRehen)
            {
                if (!escorts.ContainsKey(o.id))
                {
                    HostageController hostage = CreateHostage(new Vector2Int(o.fila, o.col));
                    escorts[o.id] = hostage;
                    hostage.StartEscort(officer);
                }
            }
            else RemoveEscort(o.id);
        }
        foreach (RescueDoor d in state.puertas)
        {
            DoorController door = doors[d.id];
            DoorController.DoorState target = d.estado == "destruida" ? DoorController.DoorState.Destroyed :
                d.estado == "abierta" ? DoorController.DoorState.Open : DoorController.DoorState.Closed;
            if (target != DoorController.DoorState.Destroyed && door.state == DoorController.DoorState.Destroyed)
            {
                door.state = DoorController.DoorState.Closed;
                door.doorModel.SetActive(true);
            }
            door.SetState(target);
        }
        foreach (RescueWall w in state.muros)
            if (w.destructible) walls[w.id].SetDamage(w.dano);

        // quitamos el gas que ya no existe y actualizamos el restante
        HashSet<Vector2Int> gasCells = new HashSet<Vector2Int>();
        foreach (RescueGas g in state.gas)
        {
            Vector2Int cell = new Vector2Int(g.fila, g.col);
            gasCells.Add(cell);
            SetGas(cell, g.nivel);
        }
        foreach (Vector2Int cell in new List<Vector2Int>(gases.Keys))
            if (!gasCells.Contains(cell)) SetGas(cell, 0);

        // distinguimos los puntos ocultos de los rehenes visibles
        HashSet<Vector2Int> pointCells = new HashSet<Vector2Int>();
        HashSet<Vector2Int> hostageCells = new HashSet<Vector2Int>();
        foreach (RescuePoi p in state.pdi)
        {
            Vector2Int cell = new Vector2Int(p.fila, p.col);
            if (p.tipo == "rehen")
            {
                hostageCells.Add(cell);
                ShowHostage(cell);
            }
            else if (p.tipo == "oculto")
            {
                pointCells.Add(cell);
                ShowPoint(cell);
            }
        }
        foreach (Vector2Int cell in new List<Vector2Int>(points.Keys))
            if (!pointCells.Contains(cell)) RemovePoint(cell);
        foreach (Vector2Int cell in new List<Vector2Int>(hostages.Keys))
            if (!hostageCells.Contains(cell)) RemoveHostage(cell);

        gameManager.ApplyCounters(state.rescatados, state.perdidos, state.dano);
        gameManager.ApplyTurn(state.turno, state.turno == 0 ? -1 : (state.turno - 1) % 6);
        if (!state.terminado) gameManager.SetState(GameManager.GameState.Running);
        else if (state.resultado == "victoria") gameManager.SetState(GameManager.GameState.Victory);
        else if (state.resultado == "derrota_derrumbe") gameManager.SetState(GameManager.GameState.Collapse);
        else gameManager.SetState(GameManager.GameState.Defeat);
        displayedState = state;
        ui.Refresh();
    }

    // mostramos el nivel de gas de una casilla sin calcular su propagacion
    private void SetGas(Vector2Int cell, int level)
    {
        GasController gas;
        if (level == 0)
        {
            if (gases.TryGetValue(cell, out gas))
            {
                gas.ApplyState(0);
                Destroy(gas.gameObject);
                gases.Remove(cell);
            }
            return;
        }
        if (!gases.TryGetValue(cell, out gas))
        {
            gas = Instantiate(gasPrefab, gasParent);
            gas.grid = grid;
            gas.SetPosition(cell.x, cell.y);
            gases.Add(cell, gas);
        }
        gas.ApplyState(level);
    }

    private void ShowPoint(Vector2Int cell)
    {
        if (points.ContainsKey(cell)) return;
        POIController point = Instantiate(poiPrefab, poiParent);
        point.grid = grid;
        point.poiID = cell.x * (grid.columns + 2) + cell.y;
        point.SetPosition(cell.x, cell.y);
        point.Show();
        points.Add(cell, point);
    }

    private void RemovePoint(Vector2Int cell)
    {
        POIController point;
        if (!points.TryGetValue(cell, out point)) return;
        point.SetVisible(false);
        Destroy(point.gameObject);
        points.Remove(cell);
    }

    private HostageController CreateHostage(Vector2Int cell)
    {
        HostageController hostage = Instantiate(hostagePrefab, hostageParent);
        hostage.grid = grid;
        hostage.hostageID = ++nextHostageID;
        hostage.SetPosition(cell.x, cell.y);
        hostage.SetState(HostageController.HostageState.Waiting);
        return hostage;
    }

    private HostageController ShowHostage(Vector2Int cell)
    {
        HostageController hostage;
        if (!hostages.TryGetValue(cell, out hostage))
        {
            hostage = CreateHostage(cell);
            hostages.Add(cell, hostage);
        }
        return hostage;
    }

    private void RemoveHostage(Vector2Int cell)
    {
        HostageController hostage;
        if (!hostages.TryGetValue(cell, out hostage)) return;
        hostage.gameObject.SetActive(false);
        Destroy(hostage.gameObject);
        hostages.Remove(cell);
    }

    private void RemoveEscort(int id)
    {
        HostageController hostage;
        if (!escorts.TryGetValue(id, out hostage)) return;
        hostage.gameObject.SetActive(false);
        Destroy(hostage.gameObject);
        escorts.Remove(id);
    }

    // eliminamos solamente los objetos creados por este controlador
    private void ClearDynamicObjects()
    {
        foreach (Vector2Int cell in new List<Vector2Int>(gases.Keys)) SetGas(cell, 0);
        foreach (Vector2Int cell in new List<Vector2Int>(points.Keys)) RemovePoint(cell);
        foreach (Vector2Int cell in new List<Vector2Int>(hostages.Keys)) RemoveHostage(cell);
        foreach (int id in new List<int>(escorts.Keys)) RemoveEscort(id);
        nextHostageID = 0;
    }
}
