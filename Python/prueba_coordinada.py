# comprobamos las coaliciones y las decisiones con el modelo real de mesa
from pathlib import Path
from modelo_rescate import BancoModel
from coordinacion_rescate import coordinar
from rescate_constantes import TOXICO

ruta = str(Path(__file__).resolve().with_name('final.txt'))


def banco_controlado():
    banco = BancoModel(ruta, estrategia='coordinada', seed=42)
    banco.nivel_gas.fill(0)
    banco.marcadores_pdi.clear()
    banco.memoria.responsables.fill(0)
    banco.memoria.solicitudes.fill(False)
    return banco


# al iniciar tenemos tres rescatistas y tres agentes de contencion
banco = BancoModel(ruta, estrategia='coordinada', seed=42)
assert list(banco.memoria.roles.values()).count('rescate') == 3
assert list(banco.memoria.roles.values()).count('contencion') == 3

# si no quedan objetivos los rescatistas libres apoyan la contencion
banco = banco_controlado()
coordinar(banco)
assert all(rol == 'contencion' for rol in banco.memoria.roles.values())

# si aparece un objetivo un agente vuelve al equipo de rescate
banco.marcadores_pdi[1, 2] = {'tipo': 'rehen', 'revelado': False}
coordinar(banco)
responsable = banco.oficiales[0]
assert banco.memoria.roles[responsable.unique_id] == 'rescate'
assert banco.memoria.objetivo(responsable) == (1, 2)
assert banco.memoria.roles[banco.oficiales[3].unique_id] == 'contencion'
print('[OK] coaliciones dinamicas segun los objetivos disponibles')

# el agente asignado llega al objetivo y saca al rehen por la entrada
responsable.step()
assert banco.rescatados == 1 and not responsable.lleva_rehen
assert banco.memoria.objetivo(responsable) is None
assert any(e['tipo'] == 'cargar_rehen' for e in banco.eventos_turno)
assert any(e['tipo'] == 'rescatado' for e in banco.eventos_turno)
print('[OK] ruta revelacion carga y rescate autonomo')

# los agentes de contencion atienden las solicitudes de ventilacion
banco = banco_controlado()
banco.nivel_gas[1, 2] = TOXICO
banco.memoria.solicitar_ventilacion((1, 2))
coordinar(banco)
banco.oficiales[0].step()
assert banco.nivel_gas[1, 2] == 0
assert not banco.memoria.solicitudes[1, 2]
print('[OK] contencion atiende las solicitudes de ventilacion')

# un agente que empieza en gas toxico no termina voluntariamente ahi
banco = banco_controlado()
oficial = banco.oficiales[0]
banco.grid.move_agent(oficial, (1, 2))
banco.nivel_gas[1, 2] = TOXICO
oficial.step()
assert banco.nivel_gas_en(oficial.pos) != TOXICO
print('[OK] prioridad de seguridad del agente')

# ejecutamos partidas completas y revisamos la seguridad antes del avance del gas
for semilla in (42, 7, 123):
    banco = BancoModel(ruta, estrategia='coordinada', seed=semilla)
    for oficial in banco.oficiales:
        paso_original = oficial.step
        def paso_verificado(o=oficial, paso=paso_original):
            paso()
            assert o.model.nivel_gas_en(o.pos) != TOXICO
        oficial.step = paso_verificado
    while not banco.terminado and banco.turno < 3000:
        banco.step()
        asignaciones = [banco.memoria.objetivo(o) for o in banco.oficiales]
        asignaciones = [p for p in asignaciones if p is not None]
        assert len(asignaciones) == len(set(asignaciones))
        assert all(o.pa_guardados <= 4 for o in banco.oficiales)
    assert banco.terminado, 'la partida no termino en 3000 turnos'
    assert all(o['rol'] in ('rescate', 'contencion') for o in banco.estado_json()['oficiales'])
    print('Semilla:', semilla, '| Resultado:', banco.resultado,
          '| Turnos:', banco.turno, '| Rescatados:', banco.rescatados,
          '| Perdidos:', banco.perdidos, '| Dano:', banco.dano_total)
print('[OK] partidas coordinadas completas y roles en la api')

# verificamos que el modo original siga dando el resultado que ya comprobamos
banco = BancoModel(ruta, estrategia='aleatoria', seed=42)
while not banco.terminado and banco.turno < 3000:
    banco.step()
assert (banco.turno, banco.rescatados, banco.perdidos, banco.dano_total) == (35, 0, 4, 15.625)
print('[OK] estrategia aleatoria sin cambios')
print('Todas las pruebas de la estrategia coordinada pasaron')
