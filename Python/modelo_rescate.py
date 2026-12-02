# Requiere Mesa == 3.5
# modelo_rescate.py
# aqui esta el modelo osea el banco y todas las reglas que no dependen de lo que decida el policia
# como el gas que avanza las bombas que estallan el daño al banco los rehenes y como se gana o se pierde
# lo hicimos igual que los modelos de clase como el del robot que limpia
# primero el __init__ con el grid el arreglo de numpy y los agentes luego el DataCollector y al final el step

# lo unico diferente a clase es que flash point es por turnos
# entonces en cada step juega un solo policia en orden en vez de usar shuffle_do

# asi va un turno segun flash point modo familiar
#   1 el policia que le toca gasta sus puntos de accion
#   2 avanza el gas porque se tiran los dados
#   3 pasan los efectos secundarios
#   4 se ponen puntos de interes nuevos hasta que haya 3
#   5 revisamos si ganaron o perdieron

# traemos la clase Model de mesa
from mesa import Model

# usamos MultiGrid porque puede haber mas de un policia en la misma casilla
from mesa.space import MultiGrid

# usamos DataCollector para guardar los datos de cada paso y hacer graficas
from mesa.datacollection import DataCollector

# usamos numpy para guardar el gas de cada casilla en un arreglo como el de las celdas sucias en clase
import numpy as np

# traemos todos los numeros del juego
from rescate_constantes import *

# traemos las funciones del tablero
from plano_banco import borde, es_interior, leer_plano

# traemos al policia
from oficial_rescate import Oficial

# traemos la memoria compartida de la estrategia coordinada
from memoria_rescate import MemoriaCompartida

# traemos la actualizacion de las coaliciones
from coordinacion_rescate import coordinar


# esta funcion cuenta cuantas casillas tienen gas toxico para el DataCollector
def contar_casillas_toxicas(model):
    # contamos las casillas que valen 2 en el arreglo del gas
    return int((model.nivel_gas == TOXICO).sum())


# esta es la clase del banco
class BancoModel(Model):
    # esto pasa cuando creamos una partida
    def __init__(self, ruta_plano="final.txt", estrategia="aleatoria", seed=None, **kwargs):
        # le avisamos a mesa que es un modelo y le pasamos la semilla
        super().__init__(rng=seed)
        # guardamos la estrategia que van a usar los policias
        self.estrategia = estrategia
        # al principio la partida no se ha acabado
        self.terminado = False
        # y todavia no hay resultado
        self.resultado = "en_curso"
        # empezamos en el turno cero
        self.turno = 0
        # esta version la usa unity para no pedir dos veces el mismo turno
        self.version = 0
        # todavia no hay rehenes rescatados
        self.rescatados = 0
        # ni perdidos
        self.perdidos = 0
        # ni daño al banco
        self.dano_total = 0.0
        # aqui anotamos lo que pasa en cada turno para mandarselo a unity
        self.eventos_turno = []

        # el grid es de 8 por 10 porque es el banco de 6 por 8 mas la calle alrededor
        self.grid = MultiGrid(FILAS_TOTALES, COLUMNAS_TOTALES, torus=False)

        # aqui guardamos el gas de cada casilla 0 limpio 1 nube 2 toxico
        self.nivel_gas = np.zeros((FILAS_TOTALES, COLUMNAS_TOTALES), dtype=int)

        # aqui guardamos los muros y cuanto daño tiene cada uno 0 bien 1 dañado 2 destruido
        self.muros = {}
        # aqui guardamos las puertas y si estan cerradas abiertas o destruidas
        self.puertas = {}
        # aqui guardamos los puntos de interes de cada casilla y si ya se descubrieron
        self.marcadores_pdi = {}
        # aqui guardamos las entradas al banco
        self.entradas = []

        # leemos el archivo del tablero del profe
        plano = leer_plano(ruta_plano)
        # y armamos el banco con lo que dice
        # guardamos la clasificacion de los bordes y los ids del mapa de unity
        self.muros_permanentes = plano["muros_permanentes"]
        self.ids_muros = plano["ids_muros"]
        self.ids_puertas = plano["ids_puertas"]
        self.accesos = plano["accesos"]
        self.bombas_fijas = plano["bombas_fijas"]
        self.armar_tablero(plano)

        # contamos cuantos rehenes vienen en el archivo
        rehenes_archivo = 0
        # revisamos cada punto de interes del archivo
        for (casilla, tipo) in plano["pdi"]:
            # si es rehen
            if tipo == "rehen":
                # sumamos uno
                rehenes_archivo += 1
        # los que no son rehenes son falsas alarmas
        falsas_archivo = len(plano["pdi"]) - rehenes_archivo
        # la bolsa tiene 10 rehenes y 5 falsas menos los que ya vienen en el archivo como pide el reto
        self.bolsa_pdi = ["rehen"] * (REHENES_EN_BOLSA - rehenes_archivo) + \
                         ["falsa"] * (FALSAS_EN_BOLSA - falsas_archivo)
        # revolvemos la bolsa
        self.random.shuffle(self.bolsa_pdi)

        # aqui guardamos las casillas de la calle que estan enfrente de cada entrada
        self.salidas_calle = []
        # revisamos cada entrada
        for entrada in self.entradas:
            # y guardamos la casilla de la calle que le toca
            self.salidas_calle.append(self.casilla_de_calle(entrada))
        # creamos a los 6 policias
        for i in range(TOTAL_OFICIALES):
            # cada uno con su color
            oficial = Oficial(self, COLORES_OFICIALES[i])
            # y lo ponemos en la calle enfrente de una entrada
            self.grid.place_agent(oficial, self.salidas_calle[i % len(self.salidas_calle)])
        # guardamos a los policias en una lista para que siempre jueguen en el mismo orden
        self.oficiales = list(self.agents)

        # la estrategia aleatoria no usa memoria ni subastas
        self.memoria = None
        if self.estrategia == "coordinada":
            # creamos la memoria y asignamos los primeros puntos de interes
            self.memoria = MemoriaCompartida(self)
            coordinar(self)

        # el DataCollector guarda los datos de cada paso para hacer las graficas
        self.datacollector = DataCollector(
            # datos de todo el banco
            model_reporters={"Rescatados": "rescatados",
                             "Perdidos": "perdidos",
                             "Dano": "dano_total",
                             "Toxicas": contar_casillas_toxicas},
            # datos de cada policia
            agent_reporters={"Acciones": "acciones_hechas",
                             "Intoxicado": "veces_intoxicado"})
        # guardamos como empieza todo
        self.datacollector.collect(self)

    # ----- 1 armar el tablero con el archivo -----

    # esta funcion pone los muros puertas gas y puntos de interes en el banco
    def armar_tablero(self, plano):
        # revisamos el codigo de cada casilla
        for (casilla, codigo) in plano["muros"]:
            # el codigo tiene 4 numeros uno por cada lado
            for i in range(4):
                # si ese numero es 1 hay muro de ese lado
                if codigo[i] == "1":
                    # sacamos para donde es ese lado
                    (df, dc) = DIRECCIONES[i]
                    # sacamos la casilla de ese lado
                    vecina = (casilla[0] + df, casilla[1] + dc)
                    # y ponemos un muro sin daño en medio
                    self.muros[borde(casilla, vecina)] = 0
        # revisamos cada puerta
        for (a, b) in plano["puertas"]:
            # sacamos la linea donde va la puerta
            linea = borde(a, b)
            # si ahi habia muro lo quitamos porque la puerta va en su lugar
            self.muros.pop(linea, None)
            # y todas las puertas empiezan cerradas
            self.puertas[linea] = "cerrada"
        # revisamos cada entrada
        for entrada in plano["entradas"]:
            # la guardamos
            self.entradas.append(entrada)
            # y quitamos el muro que da a la calle para que se pueda entrar
            self.muros.pop(borde(entrada, self.casilla_de_calle(entrada)), None)
        # revisamos las casillas que empiezan con gas
        for casilla in plano["gas"]:
            # y les ponemos gas toxico
            self.nivel_gas[casilla] = TOXICO
        # revisamos los puntos de interes del archivo
        for (casilla, tipo) in plano["pdi"]:
            # y los ponemos boca abajo osea sin descubrir
            self.marcadores_pdi[casilla] = {"tipo": tipo, "revelado": False}

    # esta funcion nos da la casilla de la calle que esta justo afuera de una entrada
    def casilla_de_calle(self, entrada):
        # usamos el acceso exacto del mapa de unity
        if entrada in self.accesos:
            return self.accesos[entrada]
        # sacamos la fila y la columna de la entrada
        (fila, col) = entrada
        # si la entrada esta en la fila de hasta arriba
        if fila == 1:
            # la calle esta arriba
            return (0, col)
        # si esta en la fila de hasta abajo
        if fila == FILAS_BANCO:
            # la calle esta abajo
            return (FILAS_TOTALES - 1, col)
        # si esta en la columna de la izquierda
        if col == 1:
            # la calle esta a la izquierda
            return (fila, 0)
        # si no la calle esta a la derecha
        return (fila, COLUMNAS_TOTALES - 1)

    # ----- 2 preguntas que le hace el policia al tablero -----

    # esta funcion nos dice cuanto gas hay en una casilla
    def nivel_gas_en(self, casilla):
        # regresamos el numero del arreglo
        return self.nivel_gas[casilla]

    # esta funcion nos dice si un muro sigue en pie
    def muro_intacto(self, linea):
        # hay muro y tiene menos de 2 de daño porque con 2 ya esta destruido
        return linea in self.muros and self.muros[linea] < 2

    # esta funcion nos dice si el muro puede recibir daño
    def muro_destructible(self, linea):
        return linea in self.ids_muros and self.muro_intacto(linea)

    # esta funcion nos dice si no se puede pasar por una linea
    def bloqueado(self, linea):
        # no se puede pasar si hay un muro en pie o una puerta cerrada
        return self.muro_intacto(linea) or self.puertas.get(linea) == "cerrada"

    # esta funcion nos dice si una casilla existe en el grid
    def dentro_del_grid(self, casilla):
        # tiene que estar entre 0 y el tamaño del grid
        return 0 <= casilla[0] < FILAS_TOTALES and 0 <= casilla[1] < COLUMNAS_TOTALES

    # esta funcion nos da las casillas de al lado a las que si se puede pasar
    def vecinas_conectadas(self, casilla):
        # aqui vamos guardando las casillas
        resultado = []
        # revisamos arriba izquierda abajo y derecha y no en diagonal como en flash point
        for (df, dc) in DIRECCIONES:
            # sacamos la casilla de ese lado
            vecina = (casilla[0] + df, casilla[1] + dc)
            # si existe y no hay nada que bloquee el paso
            if self.dentro_del_grid(vecina) and not self.bloqueado(borde(casilla, vecina)):
                # la guardamos
                resultado.append(vecina)
        # regresamos las casillas
        return resultado

    # esta funcion nos dice si en una casilla hay un rehen que ya se descubrio
    def hay_rehen_visible(self, casilla):
        # sacamos el punto de interes de esa casilla si hay
        marcador = self.marcadores_pdi.get(casilla)
        # tiene que haber uno ya descubierto y que sea rehen
        return marcador is not None and marcador["revelado"] and marcador["tipo"] == "rehen"

    # esta funcion anota algo que paso para que unity lo dibuje
    def anotar(self, tipo, oficial, casilla):
        # armamos el evento con que paso y donde
        evento = {"tipo": tipo, "fila": int(casilla[0]), "col": int(casilla[1]), "oficial": -1}
        # si lo hizo un policia
        if oficial is not None:
            # guardamos cual fue
            evento["oficial"] = oficial.unique_id
        # lo agregamos a la lista del turno
        self.eventos_turno.append(evento)

    # ----- 3 reglas de los puntos de interes -----

    # esta funcion descubre el punto de interes de una casilla
    def revelar_pdi(self, casilla):
        # sacamos el punto de interes de esa casilla
        marcador = self.marcadores_pdi.get(casilla)
        # si no hay o ya estaba descubierto
        if marcador is None or marcador["revelado"]:
            # no hacemos nada
            return
        # si era falsa alarma
        if marcador["tipo"] == "falsa":
            # la quitamos del tablero
            self.marcadores_pdi.pop(casilla)
            # y lo anotamos para unity
            self.anotar("falsa_alarma", None, casilla)
        # si era un rehen
        else:
            # se queda ahi pero ya descubierto
            marcador["revelado"] = True
            # y lo anotamos para unity
            self.anotar("rehen_encontrado", None, casilla)

    # esta funcion cuenta cuantos puntos de interes hay en juego
    def pdi_en_juego(self):
        # aqui contamos los rehenes que van cargando
        escoltados = 0
        # revisamos a cada policia
        for oficial in self.oficiales:
            # si va cargando a alguien
            if oficial.lleva_rehen:
                # sumamos uno
                escoltados += 1
        # cuentan los del tablero mas los que van cargando
        return len(self.marcadores_pdi) + escoltados

    # esta funcion pone puntos de interes nuevos hasta que haya 3 como dice flash point
    def reponer_pdi(self):
        # contamos los intentos por si acaso para que no se quede trabado
        intentos = 0
        # mientras haya menos de 3 y todavia queden en la bolsa
        while self.pdi_en_juego() < PDI_EN_TABLERO and len(self.bolsa_pdi) > 0 and intentos < 500:
            # sumamos un intento
            intentos += 1
            # tiramos los dados para ver donde cae
            casilla = self.tirar_dados()
            # si ahi ya hay un punto de interes
            if casilla in self.marcadores_pdi:
                # volvemos a tirar
                continue
            # si habia gas en esa casilla se quita
            self.nivel_gas[casilla] = LIMPIO
            # sacamos uno de la bolsa y lo ponemos boca abajo
            self.marcadores_pdi[casilla] = {"tipo": self.bolsa_pdi.pop(), "revelado": False}
            # lo anotamos para unity
            self.anotar("nuevo_pdi", None, casilla)
            # si ahi esta parado un policia
            if len(self.grid.get_cell_list_contents([casilla])) > 0:
                # se descubre de una vez
                self.revelar_pdi(casilla)

    # ----- 4 reglas del daño al banco -----

    # esta funcion le pega a un muro
    def danar_muro(self, linea):
        # si el muro es destructible y sigue en pie
        # entonces le podemos hacer daño
        if self.muro_destructible(linea):
            # le sumamos un daño al muro
            self.muros[linea] += 1
            # contamos los impactos acumulados en los muros destructibles
            impactos = sum(self.muros[borde_muro] for borde_muro in self.ids_muros)
            # repartimos el limite de dano entre los dos impactos de cada muro
            impactos_maximos = 2 * len(self.ids_muros)
            # calculamos el dano sin acumular errores de redondeo
            self.dano_total = LIMITE_DANO * impactos / impactos_maximos

    # ----- 5 reglas de como avanza el gas -----

    # esta funcion tira los dados para escoger una casilla del banco
    def tirar_dados(self):
        # el dado de 6 caras nos da la fila
        fila = self.random.randint(1, FILAS_BANCO)
        # el dado de 8 caras nos da la columna
        col = self.random.randint(1, COLUMNAS_BANCO)
        # regresamos la casilla
        return (fila, col)

    # esta funcion activa una bomba en la casilla de los dados
    def avanzar_gas(self):
        # tiramos los dados
        casilla = self.tirar_dados()
        # lo anotamos para unity
        self.anotar("bomba", None, casilla)
        # si la casilla estaba limpia
        if self.nivel_gas[casilla] == LIMPIO:
            # le sale una nube
            self.nivel_gas[casilla] = NUBE
        # si ya tenia nube
        elif self.nivel_gas[casilla] == NUBE:
            # se vuelve gas toxico
            self.nivel_gas[casilla] = TOXICO
        # si ya tenia gas toxico
        else:
            # estalla
            self.estallido(casilla)

    # esta funcion hace el estallido que en flash point es la explosion
    def estallido(self, casilla):
        # lo anotamos para unity
        self.anotar("estallido", None, casilla)
        # el estallido sale para los 4 lados y en cada lado pasa una sola cosa
        for (df, dc) in DIRECCIONES:
            # sacamos la casilla de ese lado
            vecina = (casilla[0] + df, casilla[1] + dc)
            # sacamos la linea entre las dos casillas
            linea = borde(casilla, vecina)
            # si hay un muro en pie
            if self.muro_intacto(linea):
                # el muro recibe un daño
                self.danar_muro(linea)
            # si hay una puerta que no esta destruida
            elif linea in self.puertas and self.puertas[linea] != "destruida":
                # la puerta sale volando
                self.puertas[linea] = "destruida"
            # si del otro lado es la calle
            elif not es_interior(vecina):
                # el gas se va al aire y no pasa nada
                continue
            # si del otro lado ya hay gas toxico
            elif self.nivel_gas[vecina] == TOXICO:
                # sigue la onda expansiva para ese lado
                self.onda_expansiva(vecina, (df, dc))
            # si del otro lado no hay gas toxico
            else:
                # se vuelve gas toxico
                self.nivel_gas[vecina] = TOXICO

    # esta funcion hace la onda expansiva que en flash point es la onda de choque
    # la onda avanza derechito por las casillas con gas toxico hasta que choca con algo
    def onda_expansiva(self, casilla, direccion):
        # empezamos en la casilla que nos dieron
        actual = casilla
        # seguimos avanzando hasta que choque
        while True:
            # sacamos la siguiente casilla en la misma direccion
            siguiente = (actual[0] + direccion[0], actual[1] + direccion[1])
            # sacamos la linea entre las dos
            linea = borde(actual, siguiente)
            # si hay un muro en pie
            if self.muro_intacto(linea):
                # el muro recibe un daño
                self.danar_muro(linea)
                # y la onda se acaba
                return
            # vemos si hay una puerta
            estado = self.puertas.get(linea)
            # si la puerta esta cerrada
            if estado == "cerrada":
                # sale volando
                self.puertas[linea] = "destruida"
                # y la onda se acaba
                return
            # si la puerta esta abierta
            if estado == "abierta":
                # la onda pasa y tambien la destruye
                self.puertas[linea] = "destruida"
            # si ya llegamos a la calle
            if not es_interior(siguiente):
                # la onda se acaba
                return
            # si la siguiente casilla tambien tiene gas toxico
            if self.nivel_gas[siguiente] == TOXICO:
                # avanzamos a esa casilla
                actual = siguiente
                # y seguimos
                continue
            # si no tenia gas toxico ahora si lo tiene
            self.nivel_gas[siguiente] = TOXICO
            # y la onda se acaba
            return

    # esta funcion hace que las nubes que tocan gas toxico tambien se vuelvan toxicas
    # en flash point esto se llama flashover
    def expansion_del_gas(self):
        # empezamos diciendo que si hubo cambios para entrar al ciclo
        hubo_cambio = True
        # repetimos mientras algo cambie
        while hubo_cambio:
            # suponemos que ya no va a cambiar nada
            hubo_cambio = False
            # revisamos cada fila del banco
            for fila in range(1, FILAS_BANCO + 1):
                # y cada columna
                for col in range(1, COLUMNAS_BANCO + 1):
                    # si la casilla no tiene nube
                    if self.nivel_gas[fila][col] != NUBE:
                        # nos la saltamos
                        continue
                    # revisamos las casillas de al lado a las que el gas puede pasar
                    for vecina in self.vecinas_conectadas((fila, col)):
                        # si alguna tiene gas toxico
                        if self.nivel_gas[vecina] == TOXICO:
                            # la nube se vuelve toxica
                            self.nivel_gas[fila][col] = TOXICO
                            # y anotamos que si hubo un cambio
                            hubo_cambio = True
                            # ya no revisamos mas vecinas
                            break

    # esta funcion hace los efectos secundarios despues de que avanza el gas
    def efectos_secundarios(self):
        # primero las nubes que tocan gas toxico se vuelven toxicas
        self.expansion_del_gas()

        # revisamos a cada policia
        for oficial in self.oficiales:
            # si quedo parado en gas toxico
            if self.nivel_gas[oficial.pos] == TOXICO:
                # se intoxica
                oficial.veces_intoxicado += 1
                # si iba cargando a un rehen
                if oficial.lleva_rehen:
                    # ya no lo carga
                    oficial.lleva_rehen = False
                    # y ese rehen se pierde
                    self.perdidos += 1
                    # lo anotamos para unity
                    self.anotar("rehen_perdido", oficial, oficial.pos)
                # buscamos la ambulancia mas cercana
                destino = self.ambulancia_mas_cercana(oficial.pos)
                # lo anotamos para unity
                self.anotar("intoxicado", oficial, oficial.pos)
                # y lo mandamos a la ambulancia
                self.grid.move_agent(oficial, destino)

        # revisamos cada punto de interes del tablero
        for casilla in list(self.marcadores_pdi.keys()):
            # si quedo en gas toxico
            if self.nivel_gas[casilla] == TOXICO:
                # lo quitamos del tablero
                marcador = self.marcadores_pdi.pop(casilla)
                # si era un rehen
                if marcador["tipo"] == "rehen":
                    # se pierde
                    self.perdidos += 1
                    # lo anotamos para unity
                    self.anotar("rehen_perdido", None, casilla)
                # si era falsa alarma
                else:
                    # nada mas lo anotamos para unity
                    self.anotar("falsa_alarma", None, casilla)

        # en la calle el gas se va al aire entonces la limpiamos toda
        for fila in range(FILAS_TOTALES):
            # revisamos cada columna
            for col in range(COLUMNAS_TOTALES):
                # si la casilla es de la calle
                if not es_interior((fila, col)):
                    # la dejamos limpia
                    self.nivel_gas[fila][col] = LIMPIO

    # esta funcion busca la ambulancia mas cercana a una casilla
    def ambulancia_mas_cercana(self, casilla):
        # empezamos con la primera ambulancia
        mejor = self.salidas_calle[0]
        # y con una distancia muy grande
        mejor_distancia = 10 ** 6
        # revisamos cada ambulancia
        for salida in self.salidas_calle:
            # medimos cuantas casillas hay de distancia contando filas y columnas
            distancia = abs(salida[0] - casilla[0]) + abs(salida[1] - casilla[1])
            # si esta mas cerca que la mejor que llevamos
            if distancia < mejor_distancia:
                # esta es la nueva mejor
                mejor = salida
                # y guardamos su distancia
                mejor_distancia = distancia
        # regresamos la mas cercana
        return mejor

    # ----- 6 como se acaba la partida -----

    # esta funcion revisa si ya ganaron o perdieron
    def revisar_fin(self):
        # si ya rescataron 7
        if self.rescatados >= META_RESCATADOS:
            # ganaron
            self.resultado = "victoria"
        # si ya se perdieron 4
        elif self.perdidos >= LIMITE_PERDIDOS:
            # perdieron por los rehenes
            self.resultado = "derrota_rehenes"
        # si el daño llego al limite
        elif self.dano_total >= LIMITE_DANO:
            # perdieron porque el banco se derrumbo
            self.resultado = "derrota_derrumbe"
        # si ya no hay rehenes ni en el tablero ni en la bolsa
        elif self.pdi_en_juego() == 0 and len(self.bolsa_pdi) == 0:
            # ya no queda nadie por rescatar
            self.resultado = "sin_rehenes"
        # si ya hay un resultado la partida se acabo
        self.terminado = self.resultado != "en_curso"

    # ----- 7 un paso del modelo es el turno de un policia -----

    # esto pasa cada vez que avanzamos un turno
    def step(self):
        # si la partida ya se acabo
        if self.terminado:
            # no hacemos nada
            return
        # borramos lo que paso en el turno anterior
        self.eventos_turno = []
        # escogemos al policia que le toca en orden
        oficial = self.oficiales[self.turno % TOTAL_OFICIALES]
        # antes de actuar actualizamos las asignaciones de la estrategia coordinada
        if self.memoria is not None:
            coordinar(self)
        # 1 el policia juega su turno
        oficial.step()
        # revisamos si ya ganaron o perdieron
        self.revisar_fin()
        # si la partida sigue
        if not self.terminado:
            # 2 se activa una bomba
            self.avanzar_gas()
            # 3 pasan los efectos secundarios
            self.efectos_secundarios()
            # 4 se ponen puntos de interes nuevos
            self.reponer_pdi()
            # 5 revisamos otra vez si ganaron o perdieron
            self.revisar_fin()
        # registramos las visitas y los cambios de los puntos de interes
        if self.memoria is not None:
            if self.terminado:
                self.memoria.sincronizar()
            else:
                coordinar(self)
        # sumamos un turno
        self.turno += 1
        # sumamos una version para unity
        self.version += 1
        # guardamos los datos de este paso
        self.datacollector.collect(self)

    # ----- 8 datos que le mandamos a unity -----

    # esta funcion arma lo que no cambia en toda la partida
    def mapa_json(self):
        # aqui guardamos las entradas
        entradas = []
        # revisamos cada entrada
        for e in self.entradas:
            # y la guardamos con su fila y columna
            entradas.append({"fila": e[0], "col": e[1]})
        # aqui guardamos las ambulancias
        ambulancias = []
        # revisamos cada ambulancia
        for s in self.salidas_calle:
            # y la guardamos con su fila y columna
            ambulancias.append({"fila": s[0], "col": s[1]})
        # regresamos el tamaño las entradas y las ambulancias
        return {"filas": FILAS_TOTALES, "columnas": COLUMNAS_TOTALES,
                "entradas": entradas, "ambulancias": ambulancias,
                "bombasFijas": [{"id": b["id"], "fila": b["casilla"][0],
                                  "col": b["casilla"][1]} for b in self.bombas_fijas]}

    # esta funcion arma como va la partida en este turno
    # lo que hay abajo de un punto de interes sin descubrir nunca se manda para no hacer trampa
    def estado_json(self):
        # aqui guardamos a los policias
        oficiales = []
        # revisamos a cada policia
        for oficial in self.oficiales:
            # guardamos su numero color casilla puntos y si carga a alguien
            oficiales.append({"id": oficial.unique_id, "color": oficial.color,
                              "fila": int(oficial.pos[0]), "col": int(oficial.pos[1]),
                              "pa": int(oficial.pa_guardados), "llevaRehen": oficial.lleva_rehen,
                              "rol": self.memoria.roles[oficial.unique_id] if self.memoria is not None else "aleatorio"})
        # aqui guardamos las casillas con gas
        gas = []
        # revisamos cada fila
        for fila in range(FILAS_TOTALES):
            # y cada columna
            for col in range(COLUMNAS_TOTALES):
                # si la casilla tiene algo de gas
                if self.nivel_gas[fila][col] != LIMPIO:
                    # la guardamos con su nivel
                    gas.append({"fila": fila, "col": col, "nivel": int(self.nivel_gas[fila][col])})
        # aqui guardamos los puntos de interes
        pdi = []
        # revisamos cada punto de interes
        for (casilla, marcador) in self.marcadores_pdi.items():
            # si ya se descubrio
            if marcador["revelado"]:
                # decimos que es un rehen
                pdi.append({"fila": casilla[0], "col": casilla[1], "tipo": "rehen"})
            # si no se ha descubierto
            else:
                # nada mas decimos que esta oculto
                pdi.append({"fila": casilla[0], "col": casilla[1], "tipo": "oculto"})
        # aqui guardamos los muros
        muros = []
        # revisamos cada muro
        for ((a, b), dano) in self.muros.items():
            # lo guardamos con sus dos casillas y su daño
            muros.append({"f1": a[0], "c1": a[1], "f2": b[0], "c2": b[1], "dano": dano,
                          "id": self.ids_muros.get((a, b), -1),
                          "destructible": (a, b) in self.ids_muros})
        # aqui guardamos las puertas
        puertas = []
        # revisamos cada puerta
        for ((a, b), estado) in self.puertas.items():
            # la guardamos con sus dos casillas y como esta
            puertas.append({"f1": a[0], "c1": a[1], "f2": b[0], "c2": b[1], "estado": estado,
                            "id": self.ids_puertas[(a, b)]})
        # regresamos todo junto
        return {"turno": self.turno, "version": self.version,
                "terminado": self.terminado, "resultado": self.resultado,
                "rescatados": self.rescatados, "perdidos": self.perdidos,
                "dano": int(self.dano_total), "danoExacto": self.dano_total,
                "pdiEnBolsa": len(self.bolsa_pdi),
                "oficiales": oficiales, "gas": gas, "pdi": pdi,
                "muros": muros, "puertas": puertas, "eventos": self.eventos_turno}
