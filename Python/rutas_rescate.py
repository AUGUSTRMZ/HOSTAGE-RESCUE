# aqui usamos la cola de prioridad para explorar primero la casilla mas barata
from heapq import heappush, heappop

# usamos infinito para las casillas a las que todavia no encontramos un camino
from math import inf

# traemos las funciones y constantes que ya usa nuestro modelo
from plano_banco import borde
from rescate_constantes import DIRECCIONES, TOXICO


# esta es la cola de prioridad que usamos para el algoritmo de dijkstra
# cada elemento tiene primero el costo y despues la casilla
class PriorityQueue:
    def __init__(self):
        # empezamos con una cola vacia
        self.elements = []

    def empty(self):
        # revisamos si todavia quedan casillas pendientes
        return len(self.elements) == 0

    def push(self, item):
        # agregamos un elemento manteniendo el menor costo al frente
        heappush(self.elements, item)

    def pop(self):
        # sacamos el elemento que tiene el menor costo
        return heappop(self.elements)

    def top(self):
        # consultamos el primer elemento sin sacarlo
        return self.elements[0]


# calculamos la ruta que gasta menos puntos de accion
# regresamos el costo y una lista de acciones compatibles con el oficial
# si no hay camino entonces regresamos infinito y una lista vacia
# destinos es un conjunto de casillas para poder buscar tambien la salida mas barata

def dijkstra(modelo, origen, destinos, lleva_rehen=False):
    # usamos tuplas para representar las coordenadas del tablero
    origen = tuple(origen)
    destinos = {tuple(casilla) for casilla in destinos
                if modelo.dentro_del_grid(tuple(casilla))}

    # si el origen no existe o no tenemos un destino valido
    if not modelo.dentro_del_grid(origen) or not destinos:
        # entonces no podemos calcular una ruta
        return inf, []

    # guardamos el costo minimo que conocemos para cada casilla
    # la casilla de inicio cuesta cero porque ya estamos ahi
    distancias = {origen: 0}

    # guardamos la casilla anterior y las acciones usadas para llegar
    anteriores = {}

    # agregamos el origen a nuestra cola de prioridad
    pendientes = PriorityQueue()
    pendientes.push((0, origen))

    # mientras queden casillas por revisar
    while not pendientes.empty():
        # sacamos la casilla que tiene el menor costo acumulado
        costo, actual = pendientes.pop()

        # si ya encontramos un costo mejor para esta casilla
        if costo != distancias[actual]:
            # entonces ignoramos la entrada vieja
            continue

        # si llegamos a uno de los destinos
        if actual in destinos:
            # entonces reconstruimos el camino desde el destino hasta el origen
            tramos = []
            casilla = actual
            while casilla != origen:
                previa, acciones = anteriores[casilla]
                tramos.append(acciones)
                casilla = previa

            # invertimos los tramos sin cambiar el orden de las acciones de cada tramo
            ruta = []
            for acciones in reversed(tramos):
                ruta.extend(acciones)
            return costo, ruta

        # revisamos las cuatro direcciones igual que en el modelo original
        for df, dc in DIRECCIONES:
            vecina = (actual[0] + df, actual[1] + dc)

            # si la casilla no existe en el tablero
            if not modelo.dentro_del_grid(vecina):
                # entonces revisamos otra direccion
                continue

            # obtenemos el borde que separa las dos casillas
            linea = borde(actual, vecina)

            # si existe un muro que sigue en pie
            if modelo.muro_intacto(linea):
                # entonces no podemos atravesarlo
                continue

            # consultamos el nivel de gas actual de la casilla vecina
            gas = modelo.nivel_gas_en(vecina)

            # si llevamos un rehen y la casilla tiene gas toxico
            if lleva_rehen and gas == TOXICO:
                # entonces la casilla queda bloqueada para esta ruta
                continue

            # si llevamos un rehen o entramos en gas toxico
            if lleva_rehen or gas == TOXICO:
                # entonces movernos cuesta dos puntos
                costo_mover = 2
            else:
                # movernos a una casilla limpia o con nube cuesta un punto
                costo_mover = 1

            # guardamos las acciones necesarias para pasar a la casilla vecina
            acciones = []

            # si hay una puerta cerrada
            if modelo.puertas.get(linea) == 'cerrada':
                # entonces primero debemos abrirla por un punto de accion
                acciones.append(('abrir_puerta', vecina, 1))
            elif modelo.bloqueado(linea):
                # si el borde sigue bloqueado no lo podemos usar
                continue

            # despues de abrir la puerta si hace falta podemos movernos
            acciones.append(('mover', vecina, costo_mover))

            # sumamos el costo del camino anterior y las nuevas acciones
            nuevo_costo = costo + sum(accion[2] for accion in acciones)

            # si encontramos un camino mas barato para llegar a la vecina
            if nuevo_costo < distancias.get(vecina, inf):
                # entonces guardamos el costo y como llegamos hasta ahi
                distancias[vecina] = nuevo_costo
                anteriores[vecina] = (actual, acciones)

                # agregamos la vecina a la cola para revisarla despues
                pendientes.push((nuevo_costo, vecina))

    # si revisamos todas las casillas sin llegar al destino no hay ruta
    return inf, []
