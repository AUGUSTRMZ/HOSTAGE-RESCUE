from pathlib import Path
from collections import deque
from plano_banco import borde, leer_plano
from rescate_constantes import LIMITE_DANO, DIRECCIONES

# usamos los archivos de la carpeta python sin importar desde donde ejecutamos el script
ruta = Path(__file__).resolve().with_name('final.txt')
plano = leer_plano(ruta)

# verificamos el mapa antes de importar mesa
assert len(plano['muros_permanentes']) == 33
assert len(plano['ids_muros']) == 8
assert len(plano['puertas']) == 4
assert len(plano['bombas_fijas']) == 5
assert len(plano['entradas']) == 3
assert len(plano['gas']) == 10
assert len(plano['pdi']) == 3
print('[OK] dimensiones y elementos del mapa')

# recorremos el tablero con las puertas cerradas y los muros intactos
bloqueados = plano['muros_permanentes'] | set(plano['ids_muros']) | set(plano['puertas'])
visitadas = {(0, 0)}
pendientes = deque(visitadas)
while pendientes:
    f, c = pendientes.popleft()
    for df, dc in DIRECCIONES:
        otra = (f + df, c + dc)
        if (0 <= otra[0] < 8 and 0 <= otra[1] < 10 and
            otra not in visitadas and borde((f, c), otra) not in bloqueados):
            visitadas.add(otra)
            pendientes.append(otra)
assert len(visitadas) == 80
print('[OK] las 80 casillas son alcanzables en el grafo')

# creamos una partida de prueba para comprobar las reglas reales de mesa
from modelo_rescate import BancoModel
model = BancoModel(str(ruta), estrategia='aleatoria', seed=42)
assert len(model.oficiales) == 6
assert len(model.muros) == 41
assert len(model.puertas) == 4

# verificamos que todos los bordes bloqueados impidan el movimiento en ambos sentidos
for a, b in bloqueados:
    assert model.bloqueado(borde(a, b))
    assert b not in model.vecinas_conectadas(a)
    assert a not in model.vecinas_conectadas(b)
print('[OK] muros y puertas cerradas bloquean el movimiento')

# verificamos que el ariete no aparezca como opcion contra muros permanentes
oficial = model.oficiales[0]
oficial.pa = 8
for a, b in plano['muros_permanentes']:
    for origen, destino in ((a, b), (b, a)):
        model.grid.move_agent(oficial, origen)
        assert not any(n == 'ariete' and c == destino for n, c, _ in oficial.opciones_validas())
    model.danar_muro(borde(a, b))
    assert model.muros[borde(a, b)] == 0
assert model.dano_total == 0
print('[OK] los muros permanentes no reciben dano ni permiten ariete')

# verificamos que cada muro destructible requiera dos impactos
for a, b in plano['ids_muros']:
    linea = borde(a, b)
    model.danar_muro(linea)
    assert model.bloqueado(linea)
    assert model.dano_total == LIMITE_DANO * sum(model.muros[b] for b in model.ids_muros) / (2 * len(model.ids_muros))
    model.danar_muro(linea)
    assert not model.bloqueado(linea)
    model.danar_muro(linea)
    assert model.muros[linea] == 2
assert model.dano_total == LIMITE_DANO
assert model.estado_json()["dano"] == LIMITE_DANO
assert model.estado_json()["danoExacto"] == LIMITE_DANO
model.revisar_fin()
assert model.terminado and model.resultado == "derrota_derrumbe"
print('[OK] ocho muros destructibles y derrumbe al alcanzar el limite de dano')

# verificamos que abrir y cerrar las puertas modifique las conexiones
for a, b in plano['puertas']:
    linea = borde(a, b)
    model.puertas[linea] = 'abierta'
    assert b in model.vecinas_conectadas(a)
    model.puertas[linea] = 'cerrada'
    assert b not in model.vecinas_conectadas(a)
    model.puertas[linea] = 'destruida'
    assert b in model.vecinas_conectadas(a)
print('[OK] estados de las cuatro puertas')

# usamos una partida nueva para probar el comportamiento aleatorio sin cambios manuales
model = BancoModel(str(ruta), estrategia='aleatoria', seed=42)
while not model.terminado and model.turno < 3000:
    model.step()
    assert all(model.muros[b] == 0 for b in plano['muros_permanentes'])
    assert 0 <= model.dano_total <= LIMITE_DANO
    assert model.rescatados + model.perdidos <= 10
print('[OK] prueba aleatoria ejecutada' if model.terminado else '[AVISO] limite de 3000 turnos alcanzado')
print('Resultado:', model.resultado)
print('Turnos:', model.turno)
print('Rescatados:', model.rescatados)
print('Perdidos:', model.perdidos)
print('Dano:', model.dano_total)
print('Limite de derrumbe:', LIMITE_DANO)
