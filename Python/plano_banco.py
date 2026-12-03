
# aqui leemos el archivo del tablero que nos dio el profe que se llama final.txt
# tambien estan dos funciones chiquitas que usan los demas archivos
# una para saber cual es la linea entre dos casillas y otra para saber si una casilla es del banco o de la calle

# asi viene el archivo del profe y las filas y columnas empiezan en 1
# 6 renglones con 8 codigos de 4 numeros que dicen donde hay muro
# los 4 numeros son arriba izquierda abajo y derecha y el 1 quiere decir que si hay muro
# 3 renglones de puntos de interes con fila columna y v si es rehen o f si es falsa alarma
# 10 renglones de casillas que empiezan con gas toxico que en flash point es el fuego
# los renglones de cuatro numeros son puertas entre dos casillas
# los renglones de dos numeros al final son entradas al banco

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
    archivo = open(ruta, encoding="utf-8-sig")
    # leemos renglon por renglon
    for linea in archivo:
        # si el renglon no esta vacio
        if linea.strip() and not linea.strip().startswith(("#", "(")):
            # lo partimos por espacios y lo guardamos
            lineas.append(linea.split())
    # cerramos el archivo porque ya no lo ocupamos
    archivo.close()

    # aqui vamos a ir acomodando cada cosa del tablero
    plano = {"muros": [], "pdi": [], "gas": [], "puertas": [], "entradas": []}

    # comprobamos que el archivo tenga las casillas los pdi y el gas inicial
    if len(lineas) < FILAS_BANCO + 3 + 10:
        raise ValueError("El archivo del tablero esta incompleto")

    # los primeros 6 renglones son los muros de cada casilla
    for fila in range(FILAS_BANCO):
        # y cada renglon tiene 8 codigos uno por columna
        if len(lineas[fila]) != COLUMNAS_BANCO or any(
            len(codigo) != 4 or any(n not in "01" for n in codigo)
            for codigo in lineas[fila]
        ):
            raise ValueError(f"Codigos de muros invalidos en fila {fila + 1}")
        for col in range(COLUMNAS_BANCO):
            # guardamos la casilla con su codigo y le sumamos 1 porque el archivo empieza en 1
            plano["muros"].append(((fila + 1, col + 1), lineas[fila][col]))

    # despues de los muros siguen los puntos de interes
    renglon = FILAS_BANCO
    # son 3 puntos de interes
    for i in range(3):
        # sacamos la fila la columna y si es rehen o falsa alarma
        f, c, tipo = lineas[renglon + i]
        if tipo not in ("v", "f") or not es_interior((int(f), int(c))):
            raise ValueError("Punto de interes invalido")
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
        if not es_interior((int(f), int(c))):
            raise ValueError("Gas fuera del banco")
        plano["gas"].append((int(f), int(c)))
    # nos brincamos esos 10 renglones
    renglon += 10

    # leemos las puertas y entradas sin exigir cantidades fijas
    leyendo_entradas = False
    for datos in lineas[renglon:]:
        if len(datos) == 4 and not leyendo_entradas:
            f1, c1, f2, c2 = map(int, datos)
            a, b = (f1, c1), (f2, c2)
            if (not es_interior(a) or not es_interior(b) or
                abs(f1 - f2) + abs(c1 - c2) != 1):
                raise ValueError("Puerta invalida")
            plano["puertas"].append(borde(a, b))
        elif len(datos) == 2:
            leyendo_entradas = True
            f, c = map(int, datos)
            if not es_interior((f, c)) or not (
                f in (1, FILAS_BANCO) or c in (1, COLUMNAS_BANCO)
            ):
                raise ValueError("Entrada fuera del perimetro")
            plano["entradas"].append((f, c))
        else:
            raise ValueError("Renglon de puerta o entrada invalido")
    if not plano["entradas"]:
        raise ValueError("El banco no tiene entradas")
    for nombre in ("puertas", "entradas", "gas"):
        if len(set(plano[nombre])) != len(plano[nombre]):
            raise ValueError(f"Datos repetidos en {nombre}")
    if len({casilla for casilla, _ in plano["pdi"]}) != len(plano["pdi"]):
        raise ValueError("Puntos de interes repetidos")

    # regresamos todo el tablero ya acomodado
    return plano


# leemos la geometria del txt y usamos el json solo para identificar objetos de unity
# si el tablero es diferente se puede simular en mesa sin usar la escena fija

def leer_plano(ruta):
    ruta = Path(ruta)
    if not ruta.is_absolute() and not ruta.exists():
        ruta = Path(__file__).resolve().parent / ruta
    plano = leer_plano_original(ruta)

    # convertimos los codigos del txt en bordes del tablero
    muros = set()
    for (f, c), codigo in plano["muros"]:
        for i, (df, dc) in enumerate(DIRECCIONES):
            if codigo[i] == "1":
                muros.add(borde((f, c), (f + df, c + dc)))

    # las puertas del txt sustituyen los muros que esten en esos bordes
    muros.difference_update(plano["puertas"])

    # calculamos los accesos con las coordenadas que vienen en el txt
    accesos = {}
    for f, c in plano["entradas"]:
        # conservamos el orden de preferencia del lector original en las esquinas
        if f == 1:
            exterior = (0, c)
        elif f == FILAS_BANCO:
            exterior = (FILAS_BANCO + 1, c)
        elif c == 1:
            exterior = (f, 0)
        else:
            exterior = (f, COLUMNAS_BANCO + 1)
        accesos[(f, c)] = exterior
        muros.discard(borde((f, c), exterior))
    plano["accesos"] = accesos

    # un tablero sin metadatos usa muros destructibles como el modelo original
    # mantenemos el limite de dano y su calculo actual en el modelo
    plano["muros_permanentes"] = set()
    plano["ids_muros"] = {linea: i for i, linea in enumerate(sorted(muros))}
    plano["ids_puertas"] = {linea: i for i, linea in enumerate(plano["puertas"])}
    plano["bombas_fijas"] = []

    # el json es opcional y no puede sustituir la geometria del archivo de texto
    ruta_unity = ruta.with_name("mapa_banco_unity.json")
    if not ruta_unity.exists():
        return plano
    with ruta_unity.open(encoding="utf-8-sig") as archivo:
        mapa = json.load(archivo)

    def linea(item):
        return borde(tuple(item["a"]), tuple(item["b"]))

    permanentes = {linea(item) for item in mapa["muros_permanentes"]}
    destructibles = {linea(item): item["id"] for item in mapa["muros_destructibles"]}
    puertas = {linea(item): item["id"] for item in mapa["puertas"]}
    accesos_unity = {tuple(item["interior"]): tuple(item["exterior"])
                     for item in mapa["entradas"]}

    # solo aplicamos los metadatos si describen exactamente el tablero del txt
    if (muros != permanentes | set(destructibles) or
        set(plano["puertas"]) != set(puertas) or accesos != accesos_unity):
        return plano

    if (permanentes & set(destructibles) or
        sorted(destructibles.values()) != list(range(len(destructibles))) or
        sorted(puertas.values()) != list(range(len(puertas)))):
        raise ValueError("Metadatos de unity invalidos")

    # conservamos los identificadores y los tipos de muro de la escena fija
    plano["muros_permanentes"] = permanentes
    plano["ids_muros"] = destructibles
    plano["ids_puertas"] = puertas
    plano["bombas_fijas"] = [{"id": item["id"], "casilla": tuple(item["casilla"])}
                            for item in mapa["bombas_fijas"]]
    return plano
