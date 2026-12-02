
# aqui esta el agente osea el policia que en flash point es el bombero
# lo hicimos igual que los agentes que vimos en clase como el robot que limpia
# primero el __init__ con super().__init__(model) y luego sus funciones y al final su step

# en cada turno el policia hace tres cosas
#   1 ve que puede hacer desde donde esta con opciones_validas
#   2 escoge una opcion al azar con turno_aleatorio
#   3 la hace con ejecutar y se le restan sus puntos de accion

# lo que cuesta cada cosa en puntos de accion segun flash point modo familiar
#   moverse a una casilla de al lado ............ 1
#   moverse a una casilla con gas toxico ........ 2
#   moverse cargando a un rehen ................. 2 y no puede meterse al gas toxico
#   abrir o cerrar una puerta ................... 1
#   quitar una nube de gas ...................... 1
#   bajar el gas toxico a nube .................. 1
#   ventilar osea quitar todo el gas toxico ..... 2
#   ariete osea pegarle a un muro ............... 2
#   cargar a un rehen que ya se descubrio ....... 0
#   descubrir un punto de interes ............... 0 porque pasa solito al entrar a la casilla

# traemos la clase Agent de mesa igualito que en clase
from mesa import Agent

# traemos los numeros que vamos a usar de nuestro archivo de constantes
from rescate_constantes import PA_POR_TURNO, PA_MAXIMOS_GUARDADOS, LIMPIO, NUBE, TOXICO, DIRECCIONES

# traemos las funciones del tablero para saber donde hay muros y si una casilla es de la calle
from plano_banco import borde, es_interior

# traemos las prioridades de la estrategia coordinada
from coordinacion_rescate import turno_coordinado


# esta es la clase del policia
class Oficial(Agent):
    # esto pasa cuando creamos a un policia
    def __init__(self, model, color):
        # le avisamos a mesa que este policia es parte del modelo
        super().__init__(model)
        # guardamos su color para saber cual es en unity
        self.color = color
        # puntos de accion que le sobraron del turno pasado
        self.pa_guardados = 0
        # puntos de accion que tiene en este turno
        self.pa = 0
        # al principio no carga a nadie y solo puede cargar a un rehen a la vez
        self.lleva_rehen = False
        # cuantas cosas ha hecho para las graficas
        self.acciones_hechas = 0
        # cuantas veces se ha intoxicado para las graficas
        self.veces_intoxicado = 0

    # esta funcion ve todo lo que el policia puede hacer desde donde esta
    # cada opcion es un nombre una casilla y lo que cuesta
    def opciones_validas(self):
        # agarramos el modelo para poder preguntarle cosas del tablero
        modelo = self.model
        # aqui vamos guardando las opciones
        opciones = []
        # la casilla donde esta parado el policia
        aqui = self.pos

        # si no carga a nadie y aqui hay un rehen que ya se descubrio
        if not self.lleva_rehen and modelo.hay_rehen_visible(aqui):
            # puede cargarlo y no le cuesta nada
            opciones.append(("cargar_rehen", aqui, 0))

        # revisamos las casillas de al lado a las que si puede pasar
        for vecina in modelo.vecinas_conectadas(aqui):
            # vemos cuanto gas tiene esa casilla
            gas = modelo.nivel_gas_en(vecina)

            # si va cargando a un rehen
            if self.lleva_rehen:
                # nada mas puede moverse si la casilla no tiene gas toxico
                if gas != TOXICO:
                    # y le cuesta 2
                    opciones.append(("mover", vecina, 2))
            # si no carga a nadie
            else:
                # si la casilla tiene gas toxico
                if gas == TOXICO:
                    # meterse le cuesta 2
                    opciones.append(("mover", vecina, 2))
                # si no tiene gas toxico
                else:
                    # moverse le cuesta 1
                    opciones.append(("mover", vecina, 1))

            # si la casilla de al lado tiene nube
            if gas == NUBE:
                # la puede quitar con 1
                opciones.append(("quitar_nube", vecina, 1))
            # si la casilla de al lado tiene gas toxico
            if gas == TOXICO:
                # lo puede bajar a nube con 1
                opciones.append(("reducir_gas", vecina, 1))
                # o quitarlo todo con 2
                opciones.append(("ventilar", vecina, 2))

        # ahora vemos el gas de la casilla donde esta parado
        gas_aqui = modelo.nivel_gas_en(aqui)
        # si aqui hay nube
        if gas_aqui == NUBE:
            # la puede quitar con 1
            opciones.append(("quitar_nube", aqui, 1))
        # si aqui hay gas toxico
        if gas_aqui == TOXICO:
            # lo puede bajar a nube con 1
            opciones.append(("reducir_gas", aqui, 1))
            # o quitarlo todo con 2
            opciones.append(("ventilar", aqui, 2))

        # ahora revisamos las puertas y muros de los 4 lados
        for (df, dc) in DIRECCIONES:
            # la casilla que esta de ese lado
            otra = (aqui[0] + df, aqui[1] + dc)
            # la linea que separa las dos casillas
            linea = borde(aqui, otra)
            # vemos si ahi hay una puerta y como esta
            estado_puerta = modelo.puertas.get(linea)
            # si la puerta esta cerrada
            if estado_puerta == "cerrada":
                # la puede abrir con 1
                opciones.append(("abrir_puerta", otra, 1))
            # si la puerta esta abierta
            elif estado_puerta == "abierta":
                # la puede cerrar con 1
                opciones.append(("cerrar_puerta", otra, 1))
            # si no hay puerta pero hay un muro destructible que sigue en pie
            elif modelo.muro_destructible(linea):
                # le puede pegar con el ariete con 2
                opciones.append(("ariete", otra, 2))

        # al final nos quedamos nada mas con las que si le alcanzan con sus puntos
        alcanzables = []
        # revisamos cada opcion
        for opcion in opciones:
            # si lo que cuesta es menos o igual a lo que tiene
            if opcion[2] <= self.pa:
                # la dejamos
                alcanzables.append(opcion)
        # regresamos las opciones que si puede hacer
        return alcanzables

    # esta funcion hace la accion que escogio el policia
    def ejecutar(self, opcion):
        # separamos el nombre la casilla y lo que cuesta
        (nombre, casilla, costo) = opcion
        # agarramos el modelo para cambiar el tablero
        modelo = self.model
        # le quitamos los puntos que cuesta
        self.pa -= costo
        # sumamos una accion mas
        self.acciones_hechas += 1

        # si se va a mover
        if nombre == "mover":
            # lo movemos en el grid de mesa
            modelo.grid.move_agent(self, casilla)
            # lo anotamos para que unity lo dibuje
            modelo.anotar("mover", self, casilla)
            # si en esa casilla habia un punto de interes se descubre solito
            modelo.revelar_pdi(casilla)
            # si iba cargando a un rehen y ya salio a la calle
            if self.lleva_rehen and not es_interior(casilla):
                # ya no lo carga
                self.lleva_rehen = False
                # y contamos un rehen rescatado
                modelo.rescatados += 1
                # lo anotamos para unity
                modelo.anotar("rescatado", self, casilla)

        # si va a cargar a un rehen
        elif nombre == "cargar_rehen":
            # quitamos el rehen del tablero
            modelo.marcadores_pdi.pop(casilla)
            # y ahora el policia lo lleva
            self.lleva_rehen = True
            # lo anotamos para unity
            modelo.anotar("cargar_rehen", self, casilla)

        # si va a quitar una nube
        elif nombre == "quitar_nube":
            # la casilla queda limpia
            modelo.nivel_gas[casilla] = LIMPIO
            # lo anotamos para unity
            modelo.anotar("quitar_nube", self, casilla)

        # si va a bajar el gas toxico
        elif nombre == "reducir_gas":
            # el gas toxico se vuelve nube
            modelo.nivel_gas[casilla] = NUBE
            # lo anotamos para unity
            modelo.anotar("reducir_gas", self, casilla)

        # si va a ventilar
        elif nombre == "ventilar":
            # la casilla queda limpia de golpe
            modelo.nivel_gas[casilla] = LIMPIO
            # lo anotamos para unity
            modelo.anotar("ventilar", self, casilla)

        # si va a abrir una puerta
        elif nombre == "abrir_puerta":
            # la puerta queda abierta
            modelo.puertas[borde(self.pos, casilla)] = "abierta"
            # lo anotamos para unity
            modelo.anotar("abrir_puerta", self, casilla)

        # si va a cerrar una puerta
        elif nombre == "cerrar_puerta":
            # la puerta queda cerrada
            modelo.puertas[borde(self.pos, casilla)] = "cerrada"
            # lo anotamos para unity
            modelo.anotar("cerrar_puerta", self, casilla)

        # si va a usar el ariete
        elif nombre == "ariete":
            # el muro recibe un golpe de daño
            modelo.danar_muro(borde(self.pos, casilla))
            # lo anotamos para unity
            modelo.anotar("ariete", self, casilla)

    # esta es la estrategia aleatoria osea el policia escoge todo al azar
    def turno_aleatorio(self):
        # mientras le queden puntos y la partida no se haya acabado
        while self.pa > 0 and not self.model.terminado:
            # vemos que puede hacer
            opciones = self.opciones_validas()
            # tambien le dejamos la opcion de terminar su turno y guardar sus puntos
            opciones.append(("terminar", self.pos, 0))
            # escogemos una opcion al azar con el random del modelo como en clase
            eleccion = opciones[self.model.random.randrange(len(opciones))]
            # si escogio terminar
            if eleccion[0] == "terminar":
                # se sale y ya
                break
            # si no hace lo que escogio
            self.ejecutar(eleccion)

    # esto pasa cuando le toca su turno al policia
    def step(self):
        # le damos sus 4 puntos mas los que tenia guardados
        self.pa = self.pa_guardados + PA_POR_TURNO

        # si la estrategia es la aleatoria
        if self.model.estrategia == "aleatoria":
            # juega al azar
            self.turno_aleatorio()
        # si la estrategia es la coordinada usamos las prioridades de su equipo
        elif self.model.estrategia == "coordinada":
            turno_coordinado(self)

        # los puntos que no uso los guarda pero maximo 4
        self.pa_guardados = min(self.pa, PA_MAXIMOS_GUARDADOS)
