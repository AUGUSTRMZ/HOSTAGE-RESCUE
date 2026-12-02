from pathlib import Path
from math import inf

from plano_banco import borde, leer_plano, es_interior
from rescate_constantes import TOXICO
from rutas_rescate import dijkstra


# tablero pequeño para comprobar cada regla sin depender de mesa
class TableroPrueba:
    def __init__(self, filas, columnas, muros=None, puertas=None, gas=None):
        self.filas = filas
        self.columnas = columnas
        self.muros = set(muros or [])
        self.puertas = dict(puertas or {})
        self.gas = set(gas or [])

    def dentro_del_grid(self, casilla):
        return 0 <= casilla[0] < self.filas and 0 <= casilla[1] < self.columnas

    def muro_intacto(self, linea):
        return linea in self.muros

    def bloqueado(self, linea):
        return self.muro_intacto(linea) or self.puertas.get(linea) == 'cerrada'

    def nivel_gas_en(self, casilla):
        return TOXICO if casilla in self.gas else 0


# comprobamos los costos de movimiento y apertura
A, B, C = (0, 0), (0, 1), (0, 2)
tablero = TableroPrueba(1, 3, puertas={borde(A, B): 'cerrada'}, gas={C})
assert dijkstra(tablero, A, {C}) == (4, [('abrir_puerta', B, 1), ('mover', B, 1), ('mover', C, 2)])
assert dijkstra(tablero, A, {C}, True) == (inf, [])
tablero.gas.clear()
assert dijkstra(tablero, A, {C}, True)[0] == 5
tablero.puertas[borde(A, B)] = 'abierta'
assert dijkstra(tablero, A, {C})[0] == 2
print('[OK] costos de movimiento gas escolta y puertas')

# comprobamos que los muros bloqueen y que su destruccion habilite el paso
tablero.muros.add(borde(B, C))
assert dijkstra(tablero, A, {C}) == (inf, [])
tablero.muros.clear()
assert dijkstra(tablero, A, {C})[0] == 2
assert dijkstra(tablero, A, {A, C}) == (0, [])
print('[OK] muros rutas imposibles y destinos multiples')

# comprobamos que se elija una ruta mas barata aunque tenga mas casillas
tablero = TableroPrueba(2, 5, puertas={borde((0, c), (0, c+1)): 'cerrada' for c in range(4)})
costo, acciones = dijkstra(tablero, (0, 0), {(0, 4)})
assert costo == 6 and len(acciones) == 6
assert all(a[0] == 'mover' for a in acciones)
print('[OK] se minimizan puntos de accion y no solamente distancia')

# cargamos el mapa real del banco con los estados iniciales
plano = leer_plano(Path(__file__).resolve().with_name('final.txt'))
tablero = TableroPrueba(8, 10, plano['muros_permanentes'] | set(plano['ids_muros']),
                       {p: 'cerrada' for p in plano['puertas']}, plano['gas'])

# comprobamos las rutas desde todos los accesos hasta todas las casillas
for origen in plano['accesos'].values():
    for f in range(8):
        for c in range(10):
            destino = (f, c)
            costo, acciones = dijkstra(tablero, origen, {destino})
            assert costo < inf and costo == sum(a[2] for a in acciones)
            actual = origen
            abiertas = set()
            for nombre, otra, pa in acciones:
                assert abs(actual[0]-otra[0]) + abs(actual[1]-otra[1]) == 1
                linea = borde(actual, otra)
                assert not tablero.muro_intacto(linea)
                if nombre == 'abrir_puerta':
                    assert tablero.puertas[linea] == 'cerrada' and pa == 1
                    abiertas.add(linea)
                else:
                    assert not tablero.bloqueado(linea) or linea in abiertas
                    assert pa == (2 if tablero.nivel_gas_en(otra) == TOXICO else 1)
                    actual = otra
            assert actual == destino
print('[OK] 240 rutas en el mapa real sin atravesar muros')

# mostramos una ruta de ejemplo hacia el primer punto de interes
origen = next(iter(plano['accesos'].values()))
destino = plano['pdi'][0][0]
costo, acciones = dijkstra(tablero, origen, {destino})
print('Ejemplo:', origen, '->', destino, '| PA:', costo)
for accion in acciones:
    print(accion)
print('Todas las pruebas de Dijkstra pasaron')

# con esta opcion podemos probar el algoritmo sin tener mesa instalado
import sys

if '--solo-algoritmo' not in sys.argv:
    # ahora comprobamos que las rutas funcionan con el agente real de mesa
    from modelo_rescate import BancoModel

    modelo = BancoModel(str(Path(__file__).resolve().with_name('final.txt')),
                       estrategia='aleatoria', seed=42)
    oficial = modelo.oficiales[0]
    origen = oficial.pos
    destino = next(iter(modelo.marcadores_pdi))
    costo, acciones = dijkstra(modelo, origen, {destino})
    assert costo < inf

    # probamos cada accion de la ruta contra las opciones del agente original
    # damos puntos suficientes para probar cada accion por separado sin avanzar el turno
    for accion in acciones:
        oficial.pa = 8
        assert accion in oficial.opciones_validas(), accion
        oficial.ejecutar(accion)
    assert oficial.pos == destino
    print('[OK] ruta ejecutada con el agente real de mesa')
    print('Todas las pruebas con Mesa pasaron')
