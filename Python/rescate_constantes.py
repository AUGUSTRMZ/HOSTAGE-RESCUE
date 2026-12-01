# constantes_rescate.py
# aqui guardamos todos los numeros del juego en un solo lugar
# si el profe nos cambia una regla nada mas la cambiamos aqui y todos los demas archivos la agarran
# a un lado de cada numero dice de donde lo sacamos
#   [RETO] es del documento del reto que nos dio el profe
#   [FP] es de las reglas de flash point en el modo familiar
# en nuestro juego el bombero es el policia el humo es la nube de gas
# el fuego es el gas toxico la explosion es el estallido de la bomba
# la victima es el rehen y el bombero derribado es el policia intoxicado

# ----- tamaño del tablero -----

# el banco tiene 6 filas [RETO]
FILAS_BANCO = 6

# el banco tiene 8 columnas [RETO]
COLUMNAS_BANCO = 8

# le sumamos 2 porque alrededor del banco hay una fila de calle arriba y otra abajo [FP]
FILAS_TOTALES = FILAS_BANCO + 2

# le sumamos 2 porque tambien hay una columna de calle a la izquierda y otra a la derecha [FP]
COLUMNAS_TOTALES = COLUMNAS_BANCO + 2

# ----- piezas del juego -----

# son 6 policias [RETO]
TOTAL_OFICIALES = 6

# en la bolsa hay 10 rehenes [RETO]
REHENES_EN_BOLSA = 10

# y 5 falsas alarmas [RETO]
FALSAS_EN_BOLSA = 5

# siempre tiene que haber 3 puntos de interes en el tablero [FP]
PDI_EN_TABLERO = 3

# ----- puntos de accion -----

# cada policia recibe 4 puntos de accion en su turno [FP]
PA_POR_TURNO = 4

# y puede guardar hasta 4 para el siguiente turno [FP]
PA_MAXIMOS_GUARDADOS = 4

# ----- como se gana y como se pierde -----

# ganan si rescatan 7 rehenes [RETO]
META_RESCATADOS = 7

# pierden si se pierden 4 rehenes [RETO]
LIMITE_PERDIDOS = 4

# pierden si el banco se derrumba con este daño [RETO]
LIMITE_DANO = 25

# ----- niveles de gas que puede tener una casilla -----

# la casilla esta limpia
LIMPIO = 0

# la casilla tiene nube de gas que en flash point es el humo
NUBE = 1

# la casilla tiene gas toxico que en flash point es el fuego
TOXICO = 2

# ----- direcciones -----

# arriba izquierda abajo y derecha en el mismo orden que los 4 numeros del archivo del profe
DIRECCIONES = [(-1, 0), (0, -1), (1, 0), (0, 1)]

# ----- colores de los policias -----

# los colores de los 6 policias en el mismo orden que los modelos de augusto en unity
COLORES_OFICIALES = ["azul", "rojo", "verde", "amarillo", "naranja", "morado"]
