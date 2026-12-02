# probamos la memoria y las subastas sin cambiar el comportamiento aleatorio
from pathlib import Path
from types import SimpleNamespace
import sys
import numpy as np
from memoria_rescate import MemoriaCompartida
from rescate_constantes import FILAS_TOTALES, COLUMNAS_TOTALES, TOXICO


# creamos un tablero pequeño dentro de las dimensiones del banco
class TableroPrueba:
    def __init__(self):
        self.oficiales = [SimpleNamespace(unique_id=i+1, pos=p, lleva_rehen=False)
                          for i, p in enumerate([(1, 1), (1, 3), (1, 5), (1, 2), (1, 2), (1, 2)])]
        self.marcadores_pdi = {(1, 2): {'tipo': 'falsa', 'revelado': False},
                               (1, 6): {'tipo': 'rehen', 'revelado': False}}
        self.eventos_turno = []
        self.nivel_gas = np.zeros((FILAS_TOTALES, COLUMNAS_TOTALES), dtype=int)
        self.puertas = {}

    def dentro_del_grid(self, casilla):
        return 0 <= casilla[0] < FILAS_TOTALES and 0 <= casilla[1] < COLUMNAS_TOTALES

    def muro_intacto(self, linea):
        return False

    def bloqueado(self, linea):
        return False

    def nivel_gas_en(self, casilla):
        return self.nivel_gas[casilla]


modelo = TableroPrueba()
memoria = MemoriaCompartida(modelo)
assert memoria.subastar() == [((1, 2), 1, 1), ((1, 6), 3, 1)]
assert memoria.objetivo(modelo.oficiales[1]) is None
assert memoria.subastar() == []
print('[OK] oferta minima desempate por id y asignacion unica')

# cambiamos el contenido secreto y verificamos que las ofertas sean iguales
modelo2 = TableroPrueba()
for marcador in modelo2.marcadores_pdi.values():
    marcador['tipo'] = 'rehen' if marcador['tipo'] == 'falsa' else 'falsa'
assert MemoriaCompartida(modelo2).subastar() == [((1, 2), 1, 1), ((1, 6), 3, 1)]
print('[OK] no se utiliza el contenido oculto de los puntos de interes')

# quitamos un marcador y comprobamos que el policia queda libre
modelo.marcadores_pdi.pop((1, 2))
memoria.sincronizar()
assert memoria.objetivo(modelo.oficiales[0]) is None
assert memoria.responsables[1, 2] == 0

# el oficial que escolta no puede recibir otro objetivo
modelo.oficiales[0].lleva_rehen = True
modelo.marcadores_pdi[1, 2] = {'tipo': 'rehen', 'revelado': False}
assert memoria.subastar() == [((1, 2), 2, 1)]

# reemplazamos un marcador y comprobamos que se vuelve a subastar
modelo.marcadores_pdi[1, 2] = {'tipo': 'falsa', 'revelado': False}
modelo.oficiales[0].lleva_rehen = False
assert memoria.subastar() == [((1, 2), 1, 1)]
print('[OK] liberacion reasignacion y exclusion de escoltas')

# probamos las casillas revisadas y las solicitudes de apoyo
modelo.eventos_turno = [{'tipo': 'mover', 'fila': 2, 'col': 2}]
modelo.nivel_gas[2, 3] = TOXICO
memoria.solicitar_ventilacion((2, 3))
memoria.sincronizar()
assert memoria.revisadas[2, 2] and memoria.solicitudes[2, 3]
modelo.nivel_gas[2, 3] = 0
memoria.sincronizar()
assert not memoria.solicitudes[2, 3]
print('[OK] memoria de visitas y solicitudes de ventilacion')

if '--solo-algoritmo' not in sys.argv:
    from modelo_rescate import BancoModel
    ruta = str(Path(__file__).resolve().with_name('final.txt'))
    banco = BancoModel(ruta, estrategia='coordinada', seed=42)
    asignados = [banco.memoria.objetivo(o) for o in banco.oficiales]
    assert len([p for p in asignados if p is not None]) == 3
    assert len(set(p for p in asignados if p is not None)) == 3
    for oficial, objetivo in zip(banco.oficiales, asignados):
        print(oficial.color, banco.memoria.roles[oficial.unique_id], objetivo)
    banco.step()
    assert banco.turno == 1
    print('[OK] memoria integrada al modelo real de Mesa')

    # comprobamos que la partida aleatoria conocida no se haya modificado
    banco = BancoModel(ruta, estrategia='aleatoria', seed=42)
    assert banco.memoria is None
    while not banco.terminado and banco.turno < 3000:
        banco.step()
    assert (banco.turno, banco.rescatados, banco.perdidos, banco.dano_total) == (35, 0, 4, 15.625)
    print('[OK] estrategia aleatoria conserva el resultado de la semilla 42')

print('Todas las pruebas de memoria y subastas pasaron')
