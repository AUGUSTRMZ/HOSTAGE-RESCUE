# usamos arreglos de numpy como en los ejercicios de memoria compartida
import numpy as np

# usamos infinito cuando un policia no puede llegar al objetivo
from math import inf

# usamos el algoritmo que ya comprobamos en la prueba de dijkstra
from rutas_rescate import dijkstra
from rescate_constantes import FILAS_TOTALES, COLUMNAS_TOTALES, TOXICO


# el modelo tiene una sola memoria que todos los agentes pueden consultar
class MemoriaCompartida:
    def __init__(self, modelo):
        # guardamos el modelo para consultar el tablero
        self.modelo = modelo
        forma = (FILAS_TOTALES, COLUMNAS_TOTALES)

        # cero significa que el punto de interes no tiene responsable
        self.responsables = np.zeros(forma, dtype=int)

        # verdadero significa que un policia ya paso por esa casilla
        self.revisadas = np.zeros(forma, dtype=bool)

        # verdadero significa que un policia solicito ventilar esa casilla
        self.solicitudes = np.zeros(forma, dtype=bool)

        # guardamos una referencia a cada marcador para detectar si fue reemplazado
        # no consultamos su contenido oculto para decidir las subastas
        self._marcadores = {}

        # empezamos con tres rescatistas y tres agentes de contencion
        self.roles = {}
        for indice, oficial in enumerate(modelo.oficiales):
            self.roles[oficial.unique_id] = 'rescate' if indice < 3 else 'contencion'

    # guardamos las casillas que ya fueron visitadas
    def registrar_visita(self, casilla):
        if self.modelo.dentro_del_grid(casilla):
            self.revisadas[casilla] = True

    # guardamos una peticion de apoyo para retirar gas toxico
    def solicitar_ventilacion(self, casilla):
        if self.modelo.dentro_del_grid(casilla) and self.modelo.nivel_gas_en(casilla) == TOXICO:
            self.solicitudes[casilla] = True

    # consultamos el punto de interes de un policia
    def objetivo(self, oficial):
        for fila, col in np.argwhere(self.responsables == oficial.unique_id):
            return int(fila), int(col)
        return None

    # liberamos el punto de interes de un policia
    def liberar(self, oficial):
        self.responsables[self.responsables == oficial.unique_id] = 0

    # actualizamos la memoria con los cambios del tablero
    def sincronizar(self):
        modelo = self.modelo
        oficiales = {o.unique_id: o for o in modelo.oficiales}

        # registramos las posiciones observadas y los movimientos de este turno
        for oficial in modelo.oficiales:
            self.registrar_visita(oficial.pos)
        for evento in modelo.eventos_turno:
            if evento['tipo'] == 'mover':
                self.registrar_visita((evento['fila'], evento['col']))

        # eliminamos las solicitudes que ya fueron atendidas
        self.solicitudes[modelo.nivel_gas != TOXICO] = False

        # revisamos las asignaciones anteriores
        for fila, col in np.argwhere(self.responsables != 0):
            casilla = (int(fila), int(col))
            oficial = oficiales.get(int(self.responsables[casilla]))
            marcador = modelo.marcadores_pdi.get(casilla)

            # si el marcador desaparecio o fue reemplazado o su responsable ya no esta libre
            if (marcador is None or marcador is not self._marcadores.get(casilla)
                    or oficial is None or oficial.lleva_rehen
                    or self.roles.get(oficial.unique_id) != 'rescate'):
                # entonces liberamos esa asignacion
                self.responsables[casilla] = 0
                continue

            # si la ruta dejo de existir
            costo, _ = dijkstra(modelo, oficial.pos, {casilla})
            if costo == inf:
                # entonces el punto de interes vuelve a estar disponible
                self.responsables[casilla] = 0

        # recordamos los marcadores actuales sin leer su tipo
        self._marcadores = dict(modelo.marcadores_pdi)

    # cada punto de interes libre se asigna por subasta de oferta sellada
    def subastar(self):
        self.sincronizar()
        resultados = []

        # ordenamos los objetivos por coordenada para que los empates sean reproducibles
        for casilla in sorted(self.modelo.marcadores_pdi):
            # si ya tiene responsable no hacemos otra subasta
            if self.responsables[casilla] != 0:
                continue

            # todos los rescatistas libres calculan su oferta en una sola ronda
            ofertas = []
            for oficial in self.modelo.oficiales:
                if (self.roles.get(oficial.unique_id) != 'rescate'
                        or oficial.lleva_rehen or self.objetivo(oficial) is not None):
                    continue
                costo, _ = dijkstra(self.modelo, oficial.pos, {casilla})
                if costo != inf:
                    ofertas.append((costo, oficial.unique_id))

            # si nadie puede atender el objetivo lo dejamos sin asignar
            if not ofertas:
                continue

            # gana la oferta mas barata y en empate gana el id menor
            costo, ganador = min(ofertas)
            self.responsables[casilla] = ganador
            resultados.append((casilla, ganador, costo))

        # regresamos los resultados para poder comprobar las subastas
        return resultados
