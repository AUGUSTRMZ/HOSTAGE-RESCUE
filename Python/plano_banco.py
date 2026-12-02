
# aqui leemos el archivo del tablero que nos dio el profe que se llama final.txt
# tambien estan dos funciones chiquitas que usan los demas archivos
# una para saber cual es la linea entre dos casillas y otra para saber si una casilla es del banco o de la calle

# asi viene el archivo del profe y las filas y columnas empiezan en 1
# 6 renglones con 8 codigos de 4 numeros que dicen donde hay muro
# los 4 numeros son arriba izquierda abajo y derecha y el 1 quiere decir que si hay muro
# 3 renglones de puntos de interes con fila columna y v si es rehen o f si es falsa alarma
# 10 renglones de casillas que empiezan con gas toxico que en flash point es el fuego
# 8 renglones de puertas con fila1 columna1 fila2 columna2 porque cada puerta esta entre dos casillas
# 4 renglones de entradas al banco con fila y columna

# traemos el tamaño del banco de nuestro archivo de constantes
import json
from pathlib import Path

from rescate_constantes import FILAS_BANCO, COLUMNAS_BANCO, DIRECCIONES


# esta funcion nos da la linea que separa dos casillas que estan juntas
# ahi es donde puede haber un muro o una puerta
def borde(casilla_a, casilla_b):
    # la guardamos siempre en el mismo orden para que a con b y b con a sean la misma linea
    if casilla_a < casilla_b:
        # si a va primero la regresamos asi
        return (casilla_a, casilla_b)
    # si no la regresamos al reves
    return (casilla_b, casilla_a)


# esta funcion nos dice si una casilla es de adentro del banco
def es_interior(casilla):
    # sacamos la fila y la columna de la casilla
    (fila, col) = casilla
    # el banco va de la fila 1 a la 6 y de la columna 1 a la 8 y lo demas es la calle
    return 1 <= fila <= FILAS_BANCO and 1 <= col <= COLUMNAS_BANCO


# esta funcion lee el archivo del tablero y nos regresa todo ordenadito en un diccionario
def leer_plano_original(ruta):
    # aqui vamos a guardar los renglones del archivo
    lineas = []
    # abrimos el archivo
    archivo = open(ruta)
    # leemos renglon por renglon
    for linea in archivo:
        # si el renglon no esta vacio
        if linea.strip() != "":
            # lo partimos por espacios y lo guardamos
            lineas.append(linea.split())
    # cerramos el archivo porque ya no lo ocupamos
    archivo.close()

    # aqui vamos a ir acomodando cada cosa del tablero
    plano = {"muros": [], "pdi": [], "gas": [], "puertas": [], "entradas": []}

    # los primeros 6 renglones son los muros de cada casilla
    for fila in range(FILAS_BANCO):
        # y cada renglon tiene 8 codigos uno por columna
        for col in range(COLUMNAS_BANCO):
            # guardamos la casilla con su codigo y le sumamos 1 porque el archivo empieza en 1
            plano["muros"].append(((fila + 1, col + 1), lineas[fila][col]))

    # despues de los muros siguen los puntos de interes
    renglon = FILAS_BANCO
    # son 3 puntos de interes
    for i in range(3):
        # sacamos la fila la columna y si es rehen o falsa alarma
        f, c, tipo = lineas[renglon + i]
        # si dice v es un rehen
        if tipo == "v":
            # lo guardamos como rehen
            plano["pdi"].append(((int(f), int(c)), "rehen"))
        # si no es una falsa alarma
        else:
            # la guardamos como falsa
            plano["pdi"].append(((int(f), int(c)), "falsa"))
    # nos brincamos esos 3 renglones
    renglon += 3

    # luego siguen las 10 casillas que empiezan con gas toxico
    for i in range(10):
        # sacamos la fila y la columna
        f, c = lineas[renglon + i]
        # y la guardamos
        plano["gas"].append((int(f), int(c)))
    # nos brincamos esos 10 renglones
    renglon += 10

    # luego siguen las 8 puertas
    for i in range(8):
        # sacamos las dos casillas que separa la puerta
        f1, c1, f2, c2 = lineas[renglon + i]
        # y las guardamos juntas
        plano["puertas"].append(((int(f1), int(c1)), (int(f2), int(c2))))
    # nos brincamos esos 8 renglones
    renglon += 8

    # al final siguen las 4 entradas al banco
    for i in range(4):
        # sacamos la fila y la columna
        f, c = lineas[renglon + i]
        # y la guardamos
        plano["entradas"].append((int(f), int(c)))

    # si el archivo trae algo mas al final como el comentario que trae el del profe no lo leemos
    # regresamos todo el tablero ya acomodado
    return plano


# leemos el mapa de unity y conservamos los puntos de interes y el gas inicial del profe
# el archivo original no se modifica

def leer_plano(ruta):
    ruta = Path(ruta)
    if not ruta.is_absolute() and not ruta.exists():
        ruta = Path(__file__).resolve().parent / ruta
    plano = leer_plano_original(ruta)
    ruta_unity = ruta.with_name("mapa_banco_unity.json")
    with ruta_unity.open(encoding="utf-8-sig") as archivo:
        mapa = json.load(archivo)

    # verificamos que las dimensiones coincidan con mesa
    cuadricula = mapa["cuadricula"]
    if (cuadricula["filas_interiores"], cuadricula["columnas_interiores"],
        cuadricula["filas_totales"], cuadricula["columnas_totales"]) != (
            FILAS_BANCO, COLUMNAS_BANCO, FILAS_BANCO + 2, COLUMNAS_BANCO + 2):
        raise ValueError("Dimensiones del mapa incorrectas")

    # verificamos que cada coordenada exista en el tablero
    def celda(valor):
        if (not isinstance(valor, list) or len(valor) != 2 or
            any(type(n) is not int for n in valor) or
            not (0 <= valor[0] <= FILAS_BANCO + 1 and
                 0 <= valor[1] <= COLUMNAS_BANCO + 1)):
            raise ValueError(f"Casilla invalida: {valor}")
        return tuple(valor)

    # verificamos que cada borde separe dos casillas vecinas
    def linea(item):
        a, b = celda(item["a"]), celda(item["b"])
        if (abs(a[0] - b[0]) + abs(a[1] - b[1]) != 1 or
            not (es_interior(a) or es_interior(b))):
            raise ValueError(f"Borde invalido: {a} {b}")
        return borde(a, b)

    # guardamos los bordes permanentes y los elementos con id de unity
    permanentes = [linea(item) for item in mapa["muros_permanentes"]]
    destructibles = {linea(item): item["id"] for item in mapa["muros_destructibles"]}
    puertas = {linea(item): item["id"] for item in mapa["puertas"]}
    bombas = [{"id": item["id"], "casilla": celda(item["casilla"])}
              for item in mapa["bombas_fijas"]]
    todos = permanentes + list(destructibles) + list(puertas)
    if len(todos) != len(set(todos)) or len(destructibles) != len(mapa["muros_destructibles"]) or len(puertas) != len(mapa["puertas"]):
        raise ValueError("Existen bordes duplicados en el mapa")
    for nombre, ids, cantidad in (
        ("muros destructibles", list(destructibles.values()), 8),
        ("puertas", list(puertas.values()), 4),
        ("bombas", [item["id"] for item in bombas], 5)):
        if sorted(ids) != list(range(cantidad)):
            raise ValueError(f"IDs incorrectos en {nombre}: {ids}")
    if any(not es_interior(item["casilla"]) for item in bombas):
        raise ValueError("Hay bombas fuera del banco")

    # conservamos los accesos exactos que tiene unity
    accesos = {}
    for item in mapa["entradas"]:
        interior, exterior = celda(item["interior"]), celda(item["exterior"])
        if (not es_interior(interior) or es_interior(exterior) or
            abs(interior[0] - exterior[0]) + abs(interior[1] - exterior[1]) != 1 or
            borde(interior, exterior) in todos or interior in accesos):
            raise ValueError(f"Entrada invalida: {interior} {exterior}")
        accesos[interior] = exterior
    if not accesos:
        raise ValueError("El banco no tiene entradas")

    # comprobamos que todos los pasos entre el banco y la calle esten registrados
    abiertos = set()
    for f in range(1, FILAS_BANCO + 1):
        for c in range(1, COLUMNAS_BANCO + 1):
            for df, dc in DIRECCIONES:
                vecina = (f + df, c + dc)
                if not es_interior(vecina) and borde((f, c), vecina) not in todos:
                    abiertos.add(((f, c), vecina))
    if abiertos != set(accesos.items()):
        raise ValueError("Los accesos no coinciden con los bordes exteriores")

    # generamos los codigos de muros desde los bordes y no desde una copia escrita a mano
    muros = set(permanentes) | set(destructibles)
    plano["muros"] = []
    for f in range(1, FILAS_BANCO + 1):
        for c in range(1, COLUMNAS_BANCO + 1):
            codigo = "".join("1" if borde((f, c), (f + df, c + dc)) in muros else "0"
                             for df, dc in DIRECCIONES)
            plano["muros"].append(((f, c), codigo))
    plano["muros_permanentes"] = set(permanentes)
    plano["ids_muros"] = destructibles
    plano["ids_puertas"] = puertas
    plano["puertas"] = list(puertas)
    plano["entradas"] = list(accesos)
    plano["accesos"] = accesos
    plano["bombas_fijas"] = bombas
    return plano
