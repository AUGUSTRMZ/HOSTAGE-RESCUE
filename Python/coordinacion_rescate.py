# usamos las rutas de dijkstra y las mismas acciones del agente original
from math import inf
from rutas_rescate import dijkstra
from rescate_constantes import FILAS_TOTALES, COLUMNAS_TOTALES, NUBE, TOXICO, DIRECCIONES
from plano_banco import borde, es_interior


# actualizamos los equipos segun las tareas disponibles
# mantenemos a los responsables y a los policias que llevan un rehen

def coordinar(modelo):
    memoria = modelo.memoria
    for oficial in modelo.oficiales:
        if oficial.lleva_rehen:
            memoria.roles[oficial.unique_id] = 'rescate'

    # primero participan los rescatistas que ya pertenecen al equipo
    memoria.subastar()

    # si quedan objetivos sin dueño buscamos apoyo del equipo de contencion
    for objetivo in sorted(modelo.marcadores_pdi):
        if memoria.responsables[objetivo] != 0:
            continue
        # conservamos por lo menos dos policias para controlar el gas
        if sum(rol == 'rescate' for rol in memoria.roles.values()) >= len(modelo.oficiales) - 2:
            break
        ofertas = []
        for oficial in modelo.oficiales:
            if memoria.roles[oficial.unique_id] != 'contencion' or oficial.lleva_rehen:
                continue
            costo, _ = dijkstra(modelo, oficial.pos, {objetivo})
            if costo != inf:
                ofertas.append((costo, oficial.unique_id))
        # si hay un candidato cambiamos su rol y repetimos la subasta
        if ofertas:
            _, ganador = min(ofertas)
            memoria.roles[ganador] = 'rescate'
            memoria.subastar()

    # si un rescatista se queda sin trabajo entonces apoya al equipo de contencion
    for oficial in modelo.oficiales:
        if not oficial.lleva_rehen and memoria.objetivo(oficial) is None:
            memoria.roles[oficial.unique_id] = 'contencion'


# regresamos la primera accion de la ruta si el policia la puede realizar
# nunca entramos al gas toxico con los ultimos puntos de accion

def accion_de_ruta(oficial, ruta, opciones):
    if not ruta:
        return None
    accion = ruta[0]
    nombre, destino, costo = accion
    if nombre == 'mover' and oficial.model.nivel_gas_en(destino) == TOXICO:
        if oficial.pa <= costo:
            return accion_de_gas(destino, opciones)
    if accion in opciones:
        return accion
    return None


# quitamos todo el gas cuando alcanza y si no lo reducimos a nube

def accion_de_gas(casilla, opciones):
    for nombre in ('ventilar', 'quitar_nube', 'reducir_gas'):
        for accion in opciones:
            if accion[0] == nombre and accion[1] == casilla:
                return accion
    return None


# identificamos el gas que amenaza los puntos de interes y los rehenes visibles
# no leemos el tipo oculto de ningun marcador

def gas_urgente(modelo):
    objetivos = set(modelo.marcadores_pdi)
    objetivos.update(o.pos for o in modelo.oficiales if o.lleva_rehen)
    urgentes = set()
    for casilla in objetivos:
        for vecina in [casilla] + modelo.vecinas_conectadas(casilla):
            if modelo.nivel_gas_en(vecina) == TOXICO:
                urgentes.add(vecina)
    return urgentes


# si estamos escoltando buscamos una ruta segura hacia cualquier casilla de la calle

def escoltar(oficial, opciones):
    modelo = oficial.model
    salidas = {(f, c) for f in range(FILAS_TOTALES) for c in range(COLUMNAS_TOTALES)
               if not es_interior((f, c))}
    costo, ruta = dijkstra(modelo, oficial.pos, salidas, True)
    if costo != inf:
        return accion_de_ruta(oficial, ruta, opciones)

    # si no existe una ruta segura buscamos una ruta normal para localizar el gas
    # pedimos apoyo a contencion y nunca movemos al rehen hacia gas toxico
    costo, ruta = dijkstra(modelo, oficial.pos, salidas)
    if costo == inf:
        return None
    for nombre, casilla, _ in ruta:
        if nombre == 'mover' and modelo.nivel_gas_en(casilla) == TOXICO:
            modelo.memoria.solicitar_ventilacion(casilla)
    if not ruta:
        return None
    nombre, casilla, _ = ruta[0]
    if nombre == 'mover':
        if modelo.nivel_gas_en(casilla) == TOXICO:
            return accion_de_gas(casilla, opciones)
        # el desplazamiento con rehen cuesta dos aunque la ruta normal diga uno
        return accion_de_ruta(oficial, [('mover', casilla, 2)], opciones)
    return accion_de_ruta(oficial, ruta, opciones)


# buscamos el mejor lugar desde donde se puede quitar el gas

def plan_gas(oficial, objetivo, opciones):
    modelo = oficial.model
    directa = accion_de_gas(objetivo, opciones)
    if directa is not None:
        return directa[2], directa
    # si una puerta cerrada impide ventilar desde nuestra posicion la abrimos
    if ('abrir_puerta', objetivo, 1) in opciones:
        return 1, ('abrir_puerta', objetivo, 1)
    # preferimos llegar a una casilla segura junto al gas
    destinos = {p for p in modelo.vecinas_conectadas(objetivo)
                if modelo.nivel_gas_en(p) != TOXICO}
    # si no hay una casilla segura podemos acercarnos al gas directamente
    if not destinos:
        destinos = {objetivo}
    costo, ruta = dijkstra(modelo, oficial.pos, destinos)
    accion = accion_de_ruta(oficial, ruta, opciones)
    if accion is None:
        return inf, None
    return costo + 2, accion


# esta es la lista de prioridades de los agentes de contencion

def contener(oficial, opciones):
    modelo = oficial.model
    memoria = modelo.memoria
    urgentes = gas_urgente(modelo)
    planes = []
    for f in range(FILAS_TOTALES):
        for c in range(COLUMNAS_TOTALES):
            casilla = (f, c)
            nivel = modelo.nivel_gas_en(casilla)
            if nivel not in (NUBE, TOXICO):
                continue
            vecinas = modelo.vecinas_conectadas(casilla)
            cantidad = sum(modelo.nivel_gas_en(p) != 0 for p in vecinas)
            # atendemos primero las solicitudes y el gas cercano a los rehenes
            if nivel == TOXICO and memoria.solicitudes[casilla]:
                prioridad = 0
            elif nivel == TOXICO and casilla in urgentes:
                prioridad = 1
            # despues quitamos las nubes que se pueden volver toxicas
            elif nivel == NUBE and any(modelo.nivel_gas_en(p) == TOXICO for p in vecinas):
                prioridad = 2
            # al final buscamos el gas toxico con mas vecinos con gas
            elif nivel == TOXICO:
                prioridad = 3
            else:
                continue
            costo, accion = plan_gas(oficial, casilla, opciones)
            if accion is not None:
                riesgo = -cantidad if prioridad == 3 else 0
                planes.append((prioridad, riesgo, costo, casilla, accion))
    # si no hay una accion util guardamos los puntos de accion
    return min(planes)[-1] if planes else None


# esta es la lista de prioridades del equipo de rescate

def rescatar(oficial, opciones):
    modelo = oficial.model
    memoria = modelo.memoria
    # si llevamos un rehen entonces lo llevamos a la calle
    if oficial.lleva_rehen:
        return escoltar(oficial, opciones)
    # si hay gas que amenaza a un punto de interes cercano entonces lo quitamos
    for casilla in sorted(gas_urgente(modelo)):
        accion = accion_de_gas(casilla, opciones)
        if accion is not None:
            return accion
    objetivo = memoria.objetivo(oficial)
    # si tenemos una tarea asignada entonces avanzamos por la ruta mas barata
    if objetivo is not None:
        if oficial.pos == objetivo:
            # si llegamos al objetivo lo revelamos sin gastar puntos
            modelo.revelar_pdi(objetivo)
            accion = ('cargar_rehen', objetivo, 0)
            if accion in oficial.opciones_validas():
                return accion
            return None
        _, ruta = dijkstra(modelo, oficial.pos, {objetivo})
        return accion_de_ruta(oficial, ruta, opciones)
    return None


# el agente consulta sus opciones antes de tomar cada decision

def turno_coordinado(oficial):
    modelo = oficial.model
    while not modelo.terminado:
        # actualizamos los objetivos cuando una accion los cambia
        coordinar(modelo)
        opciones = oficial.opciones_validas()
        if oficial.pa == 0:
            # cargar a un rehen no consume puntos y se puede hacer al llegar al objetivo
            if (modelo.memoria.objetivo(oficial) == oficial.pos
                    and modelo.nivel_gas_en(oficial.pos) != TOXICO):
                accion = ('cargar_rehen', oficial.pos, 0)
                if accion in opciones:
                    oficial.ejecutar(accion)
                    coordinar(modelo)
            break
        # si estamos en gas toxico primero nos ponemos a salvo
        if modelo.nivel_gas_en(oficial.pos) == TOXICO:
            accion = accion_de_gas(oficial.pos, opciones)
        elif modelo.memoria.roles[oficial.unique_id] == 'rescate':
            accion = rescatar(oficial, opciones)
        else:
            accion = contener(oficial, opciones)
        # si no hay accion util entonces terminamos y guardamos los puntos
        if accion is None or accion not in oficial.opciones_validas():
            break
        oficial.ejecutar(accion)
        # revisamos el final sin esperar a que se gasten todos los puntos
        modelo.revisar_fin()
