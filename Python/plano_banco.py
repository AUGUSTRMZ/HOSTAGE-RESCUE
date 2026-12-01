# plano_banco.py
# aqui leemos el archivo del tablero que nos dio el profe que se llama final.txt
# tambien estan dos funciones chiquitas que usan los demas archivos
# una para saber cual es la linea entre dos casillas y otra para saber si una casilla es del banco o de la calle

# asi viene el archivo del profe y las filas y columnas empiezan en 1
#   6 renglones con 8 codigos de 4 numeros que dicen donde hay muro
#      los 4 numeros son arriba izquierda abajo y derecha y el 1 quiere decir que si hay muro
#   3 renglones de puntos de interes con fila columna y v si es rehen o f si es falsa alarma
#   10 renglones de casillas que empiezan con gas toxico que en flash point es el fuego
#   8 renglones de puertas con fila1 columna1 fila2 columna2 porque cada puerta esta entre dos casillas
#   4 renglones de entradas al banco con fila y columna

# traemos el tamaño del banco de nuestro archivo de constantes
from rescate_constantes import FILAS_BANCO, COLUMNAS_BANCO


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
def leer_plano(ruta):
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
