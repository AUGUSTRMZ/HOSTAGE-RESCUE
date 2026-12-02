using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// datos de una casilla que nos manda mesa
[Serializable]
public class RescueCell
{
    public int fila;
    public int col;
}

// datos de cada policia
[Serializable]
public class RescueOfficer : RescueCell
{
    public int id;
    public string color;
    public int pa;
    public bool llevaRehen;
    public string rol;
}

// datos del gas de una casilla
[Serializable]
public class RescueGas : RescueCell
{
    public int nivel;
}

// datos visibles de un punto de interes
[Serializable]
public class RescuePoi : RescueCell
{
    public string tipo;
}

// datos de un muro
[Serializable]
public class RescueWall
{
    public int id;
    public int f1;
    public int c1;
    public int f2;
    public int c2;
    public int dano;
    public bool destructible;
}

// datos de una puerta
[Serializable]
public class RescueDoor
{
    public int id;
    public int f1;
    public int c1;
    public int f2;
    public int c2;
    public string estado;
}

// datos de un evento ocurrido durante el turno
[Serializable]
public class RescueEvent : RescueCell
{
    public string tipo;
    public int oficial;
}

// datos de una bomba fija del mapa
[Serializable]
public class RescueBomb : RescueCell
{
    public int id;
}

// informacion del mapa que no cambia durante la partida
[Serializable]
public class RescueMap
{
    public int filas;
    public int columnas;
    public RescueCell[] entradas;
    public RescueCell[] ambulancias;
    public RescueBomb[] bombasFijas;
}

// estado completo de la simulacion en un turno
[Serializable]
public class RescueState
{
    public int turno;
    public int version;
    public bool terminado;
    public string resultado;
    public int rescatados;
    public int perdidos;
    public int dano;
    public float danoExacto;
    public int pdiEnBolsa;
    public RescueOfficer[] oficiales;
    public RescueGas[] gas;
    public RescuePoi[] pdi;
    public RescueWall[] muros;
    public RescueDoor[] puertas;
    public RescueEvent[] eventos;
}

// respuesta que llega al crear una partida
[Serializable]
public class RescueGameResponse
{
    public string id;
    public RescueMap mapa;
    public RescueState estado;
}

// datos que se mandan al iniciar una partida
[Serializable]
public class RescueCreateRequest
{
    public string estrategia;
    public int semilla;
}

// version que se manda al pedir un turno
[Serializable]
public class RescueStepRequest
{
    public int version;
}

// cliente que comunica unity con el servidor de mesa
public class RescueApiClient : MonoBehaviour
{
    [Header("Servidor Mesa")]
    public string baseUrl = "http://localhost:8585";
    public int timeoutSeconds = 15;

    // guardamos los datos de la ultima respuesta valida
    public string GameId { get; private set; }
    public RescueMap Map { get; private set; }
    public RescueState LastState { get; private set; }
    public bool Busy { get; private set; }

    // creamos una partida utilizando la estrategia que se eligio en unity
    public IEnumerator CreateGame(string strategy, int seed,
        Action<RescueGameResponse> onSuccess, Action<string> onError)
    {
        // convertimos el nombre local de la estrategia al que espera python
        string serverStrategy = strategy == "coordinated" || strategy == "coordinada"
            ? "coordinada" : "aleatoria";

        // preparamos los datos de la nueva partida
        RescueCreateRequest data = new RescueCreateRequest();
        data.estrategia = serverStrategy;
        data.semilla = seed;

        // enviamos los datos al servidor
        yield return Send<RescueGameResponse>("POST", "/partida", JsonUtility.ToJson(data),
            response =>
            {
                // si la respuesta no contiene una partida valida
                if (string.IsNullOrEmpty(response.id) || response.mapa == null || !ValidState(response.estado))
                {
                    // entonces informamos el problema sin cambiar la partida actual
                    onError?.Invoke("La respuesta de creacion no es valida");
                    return;
                }

                // guardamos la partida que creo mesa
                GameId = response.id;
                Map = response.mapa;
                LastState = response.estado;
                onSuccess?.Invoke(response);
            }, onError);
    }

    // pedimos a mesa que avance un solo turno
    public IEnumerator StepGame(Action<RescueState> onSuccess, Action<string> onError)
    {
        // si todavia no existe una partida
        if (string.IsNullOrEmpty(GameId) || LastState == null)
        {
            // entonces no podemos avanzar
            onError?.Invoke("Primero crea una partida");
            yield break;
        }

        // usamos la version anterior para evitar avanzar dos veces el mismo turno
        RescueStepRequest data = new RescueStepRequest();
        data.version = LastState.version;

        // pedimos al modelo que ejecute el turno
        yield return Send<RescueState>("POST", "/partida/" + GameId + "/paso",
            JsonUtility.ToJson(data), state => AcceptState(state, onSuccess, onError), onError);
    }

    // consultamos el estado sin avanzar el modelo
    public IEnumerator ReadGame(Action<RescueState> onSuccess, Action<string> onError)
    {
        // si no hay una partida que consultar
        if (string.IsNullOrEmpty(GameId))
        {
            // entonces informamos el problema
            onError?.Invoke("Primero crea una partida");
            yield break;
        }

        // usamos get para consultar el estado actual
        yield return Send<RescueState>("GET", "/partida/" + GameId, null,
            state => AcceptState(state, onSuccess, onError), onError);
    }

    // verificamos que el json contenga las listas necesarias para la visualizacion
    private bool ValidState(RescueState state)
    {
        return state != null && !string.IsNullOrEmpty(state.resultado)
            && state.oficiales != null && state.oficiales.Length == 6
            && state.gas != null && state.pdi != null && state.muros != null
            && state.puertas != null && state.eventos != null;
    }

    // guardamos el estado recibido si es valido
    private void AcceptState(RescueState state, Action<RescueState> onSuccess,
        Action<string> onError)
    {
        // si el estado no contiene los datos esperados
        if (!ValidState(state) || (LastState != null && state.version < LastState.version))
        {
            // entonces conservamos la version anterior
            onError?.Invoke("El estado recibido de Mesa no es valido");
            return;
        }

        // actualizamos la copia local sin tomar decisiones por los agentes
        LastState = state;
        onSuccess?.Invoke(state);
    }

    // funcion comun para enviar peticiones http y leer las respuestas json
    private IEnumerator Send<T>(string method, string route, string body,
        Action<T> onSuccess, Action<string> onError) where T : class
    {
        // si ya hay una peticion en proceso
        if (Busy)
        {
            // entonces evitamos mandar otra al mismo tiempo
            onError?.Invoke("Ya existe una peticion en proceso");
            yield break;
        }

        Busy = true;

        // construimos la direccion del servidor
        string url = baseUrl.TrimEnd('/') + route;
        using (UnityWebRequest request = new UnityWebRequest(url, method))
        {
            // preparamos la lectura de la respuesta
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = Mathf.Max(1, timeoutSeconds);

            // si la peticion lleva datos json
            if (body != null)
            {
                // entonces los convertimos a bytes y especificamos su formato
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.SetRequestHeader("Content-Type", "application/json");
            }

            // esperamos la respuesta sin detener los frames de unity
            yield return request.SendWebRequest();
            Busy = false;

            // si el servidor no respondio correctamente
            if (request.result != UnityWebRequest.Result.Success)
            {
                // entonces informamos el error y conservamos el estado anterior
                onError?.Invoke("HTTP " + request.responseCode + " | " + request.error);
                yield break;
            }

            // convertimos la respuesta json a una clase de c sharp
            T response = null;
            string parseError = null;
            try
            {
                response = JsonUtility.FromJson<T>(request.downloadHandler.text);
            }
            catch (Exception exception)
            {
                parseError = exception.Message;
            }

            // si no pudimos leer la respuesta
            if (response == null)
            {
                // entonces informamos que los datos no son validos
                onError?.Invoke("JSON no valido: " + parseError);
                yield break;
            }

            // entregamos la respuesta al controlador que hizo la peticion
            onSuccess?.Invoke(response);
        }
    }

    // prueba manual desde el inspector sin mover ningun objeto de la escena
    [ContextMenu("Probar conexion con Mesa")]
    public void TestConnection()
    {
        // si unity no esta en modo play o hay una peticion en proceso
        if (!Application.isPlaying || Busy)
        {
            // entonces no ejecutamos la prueba
            Debug.LogWarning("Activa Play y espera a que termine cualquier peticion anterior");
            return;
        }

        StartCoroutine(TestRoutine());
    }

    // comprobamos los tres endpoints que utilizara la simulacion
    private IEnumerator TestRoutine()
    {
        bool success = false;
        yield return CreateGame("coordinada", 42, response =>
        {
            success = response.estado.turno == 0 && response.mapa.filas == 8
                && response.mapa.columnas == 10 && response.estado.oficiales[0].rol == "rescate";
            Debug.Log("[API] Partida " + response.id + " | turno " + response.estado.turno
                + " | policias " + response.estado.oficiales.Length + " | rol inicial "
                + response.estado.oficiales[0].rol);
        }, error => Debug.LogError("[API] " + error));

        // si no se pudo crear la partida correctamente
        if (!success)
        {
            Debug.LogError("[API] Fallo en la creacion de partida coordinada");
            yield break;
        }

        success = false;
        yield return StepGame(state =>
        {
            success = state.turno == 1 && state.version == 1;
            Debug.Log("[API] Turno " + state.turno + " | version " + state.version
                + " | eventos " + state.eventos.Length);
        }, error => Debug.LogError("[API] " + error));

        // si el turno no avanzo correctamente
        if (!success)
        {
            Debug.LogError("[API] Fallo al avanzar el turno");
            yield break;
        }

        success = false;
        yield return ReadGame(state =>
        {
            success = state.turno == 1 && state.version == 1;
        }, error => Debug.LogError("[API] " + error));

        // si la consulta no modifico el turno
        if (success)
            Debug.Log("[OK] Unity conectado con Mesa | crear avanzar consultar");
        else
            Debug.LogError("[API] Fallo al consultar el estado");
    }
}
