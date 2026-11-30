
using UnityEngine;

// clase que guarda el estado general de la simulacion
public class GameManager : MonoBehaviour
{
    // definimos los posibles estados de la partida
    public enum GameState
    {
        Waiting,
        Running,
        Victory,
        Defeat,
        Collapse
    }

    [Header("Configuracion")]

    // cantidad de rehenes necesarios para ganar
    public int rescueGoal = 7;

    // cantidad maxima de rehenes perdidos
    public int lossLimit = 4;

    // limite provisional de daño estructural
    public int damageLimit = 24;

    [Header("Contadores")]

    // cantidad de rehenes rescatados
    public int rescuedHostages;

    // cantidad de rehenes perdidos
    public int lostHostages;

    // cantidad de daño estructural
    public int structuralDamage;

    // numero del turno actual
    public int currentTurn;

    // identificador del policia activo
    public int activePoliceID = -1;

    [Header("Simulacion")]

    // estrategia seleccionada
    public string strategy = "coordinated";

    // semilla de la partida
    public int seed = 42;

    // estado actual de la simulacion
    public GameState state = GameState.Waiting;

    // indica si la reproduccion esta pausada
    public bool paused = false;

    // velocidad de reproduccion
    public float simulationSpeed = 1f;

    // funcion para actualizar los contadores
    public void ApplyCounters(
        int rescued,
        int lost,
        int damage
    )
    {
        // guardamos los rehenes rescatados
        rescuedHostages = rescued;

        // guardamos los rehenes perdidos
        lostHostages = lost;

        // guardamos el daño estructural
        structuralDamage = damage;
    }

    // funcion para actualizar la informacion del turno
    public void ApplyTurn(int turn, int policeID)
    {
        // guardamos el numero del turno
        currentTurn = turn;

        // guardamos el identificador del policia activo
        activePoliceID = policeID;
    }

    // funcion para actualizar el resultado recibido
    public void SetState(GameState newState)
    {
        // guardamos el estado oficial de mesa
        state = newState;
    }

    // funcion para seleccionar la estrategia aleatoria
    public void SelectRandom()
    {
        // guardamos la estrategia seleccionada
        strategy = "random";
    }

    // funcion para seleccionar la estrategia coordinada
    public void SelectCoordinated()
    {
        // guardamos la estrategia seleccionada
        strategy = "coordinated";
    }

    // funcion para cambiar la semilla
    public void SetSeed(int newSeed)
    {
        // guardamos la semilla seleccionada
        seed = newSeed;
    }

    // funcion para pausar la reproduccion
    public void Pause()
    {
        // indicamos que no queremos avanzar mas turnos
        paused = true;
    }

    // funcion para continuar la reproduccion
    public void Resume()
    {
        // permitimos avanzar nuevamente
        paused = false;
    }

    // funcion para cambiar la velocidad de reproduccion
    public void SetSpeed(float speed)
    {
        // evitamos velocidades iguales a cero o negativas
        simulationSpeed = Mathf.Clamp(speed, 0.25f, 4f);
    }

    // funcion para saber si termino la partida
    public bool IsFinished()
    {
        // si existe un resultado final
        // entonces la simulacion ya termino
        return state == GameState.Victory ||
               state == GameState.Defeat ||
               state == GameState.Collapse;
    }

    // funcion para reiniciar la informacion
    public void ResetGame()
    {
        // reiniciamos los rehenes rescatados
        rescuedHostages = 0;

        // reiniciamos los rehenes perdidos
        lostHostages = 0;

        // reiniciamos el daño estructural
        structuralDamage = 0;

        // reiniciamos el numero de turno
        currentTurn = 0;

        // quitamos el policia activo
        activePoliceID = -1;

        // quitamos la pausa
        paused = false;

        // regresamos al estado de espera
        state = GameState.Waiting;
    }

    // prueba manual de los contadores
    [ContextMenu("Probar contadores")]
    public void TestCounters()
    {
        // aplicamos valores de ejemplo
        ApplyCounters(2, 1, 5);

        // aplicamos un turno de ejemplo
        ApplyTurn(14, 0);

        // mostramos que la partida esta en curso
        SetState(GameState.Running);
    }

    // prueba manual de victoria
    [ContextMenu("Probar victoria")]
    public void TestVictory()
    {
        // mostramos los rehenes necesarios
        rescuedHostages = rescueGoal;

        // representamos una victoria
        SetState(GameState.Victory);
    }

    // prueba manual de derrota
    [ContextMenu("Probar derrota")]
    public void TestDefeat()
    {
        // mostramos los rehenes perdidos
        lostHostages = lossLimit;

        // representamos una derrota
        SetState(GameState.Defeat);
    }

    // prueba manual de derrumbe
    [ContextMenu("Probar derrumbe")]
    public void TestCollapse()
    {
        // mostramos el limite de daño
        structuralDamage = damageLimit;

        // representamos el derrumbe
        SetState(GameState.Collapse);
    }
}
