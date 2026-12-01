# servidor_rescate.py
# este es el servidor de la api osea el que esta en medio de unity y de mesa
# unity le pide cosas y el servidor le pregunta al modelo de mesa y le contesta a unity
# lo hicimos con base en la plantilla del profe tc2008B_server.py del repo Manchas2k4/tc2008b
# usamos lo mismo que el profe osea HTTPServer BaseHTTPRequestHandler json y el puerto 8585
# para prenderlo escribes en la terminal python servidor_rescate.py y para apagarlo ctrl + c

# las rutas que tiene nuestro servidor son estas
#   POST /partida               crea una partida nueva
#   POST /partida/p1/paso       avanza un turno de la partida p1
#   GET  /partida/p1            nada mas te dice como va la partida p1 sin avanzar
#   POST /partida/p1/completa   juega toda la partida de un jalon y te regresa todos los turnos

# traemos el servidor y la clase que atiende las peticiones igualito que en la plantilla del profe
from http.server import BaseHTTPRequestHandler, HTTPServer

# traemos json para poder pasar diccionarios a texto y texto a diccionarios
import json

# traemos os nada mas para saber en que carpeta esta este archivo
import os

# traemos nuestro modelo de mesa que es el banco con los policias
from modelo_rescate import BancoModel

# este es el puerto donde va a escuchar el servidor el mismo que usa el profe
PUERTO = 8585

# aqui sacamos la carpeta donde esta guardado este archivo
CARPETA = os.path.dirname(os.path.abspath(__file__))

# aqui armamos la ruta completa del tablero del profe que esta junto a este archivo
ARCHIVO_PLANO = os.path.join(CARPETA, "final.txt")

# esto es por si acaso para que ninguna partida se quede jugando para siempre
TURNOS_MAXIMOS = 3000

# aqui guardamos todas las partidas que se van creando mientras el servidor esta prendido
partidas_activas = {}

# aqui llevamos la cuenta de cuantas partidas llevamos para ponerles nombre
contador_partidas = [0]


# esta clase es la que atiende cada cosa que nos pide unity
class ManejadorRescate(BaseHTTPRequestHandler):

    # esta funcion nos ayuda a contestarle a unity
    def responder(self, codigo, datos):
        # pasamos el diccionario a texto json y luego a bytes para poder mandarlo
        texto = json.dumps(datos).encode("utf-8")
        # le decimos que salio bien con 200 o que no existe con 404
        self.send_response(codigo)
        # le avisamos que lo que le mandamos es json
        self.send_header("Content-Type", "application/json")
        # le decimos que tan largo es lo que le mandamos
        self.send_header("Content-Length", str(len(texto)))
        # aqui ya terminamos de mandar la informacion de arriba
        self.end_headers()
        # y aqui ya le mandamos la respuesta de verdad
        self.wfile.write(texto)

    # esta funcion lee lo que unity nos manda adentro de la peticion
    def leer_cuerpo(self):
        # primero vemos cuantos bytes nos mando
        largo = int(self.headers.get("Content-Length", 0))
        # si no nos mando nada
        if largo == 0:
            # regresamos un diccionario vacio y ya
            return {}
        # intentamos leerlo
        try:
            # leemos los bytes los pasamos a texto y luego a diccionario
            return json.loads(self.rfile.read(largo).decode("utf-8"))
        # si el json venia mal escrito
        except ValueError:
            # no tronamos nada mas regresamos un diccionario vacio
            return {}

    # esta funcion busca una partida por su nombre por ejemplo p1
    def buscar_partida(self, partes):
        # si no nos dijeron cual partida o esa partida no existe
        if len(partes) < 2 or partes[1] not in partidas_activas:
            # le contestamos a unity que no existe
            self.responder(404, {"error": "No existe esa partida"})
            # y regresamos nada
            return None
        # si si existe la regresamos
        return partidas_activas[partes[1]]

    # esta funcion se usa cuando unity nada mas quiere ver como va la partida
    def do_GET(self):
        # partimos la direccion en pedacitos por ejemplo /partida/p1 queda como partida y p1
        partes = self.path.strip("/").split("/")
        # si la direccion empieza con partida
        if partes[0] == "partida":
            # buscamos la partida
            modelo = self.buscar_partida(partes)
            # si si la encontramos
            if modelo is not None:
                # le mandamos como va sin avanzar ningun turno
                self.responder(200, modelo.estado_json())
        # si la direccion es otra cosa
        else:
            # le decimos que esa ruta no existe
            self.responder(404, {"error": "Ruta desconocida"})

    # esta funcion se usa cuando unity quiere crear una partida o avanzar
    def do_POST(self):
        # partimos la direccion en pedacitos
        partes = self.path.strip("/").split("/")
        # leemos lo que unity nos mando
        cuerpo = self.leer_cuerpo()

        # si unity quiere crear una partida nueva
        if partes == ["partida"]:
            # vemos que estrategia quiere y si no dice nada usamos la aleatoria
            estrategia = cuerpo.get("estrategia", "aleatoria")
            # vemos que semilla quiere y si no dice nada no usamos semilla
            semilla = cuerpo.get("semilla", None)
            # si unity manda menos uno es porque quiere una partida diferente cada vez
            if semilla is not None and semilla < 0:
                # entonces quitamos la semilla
                semilla = None
            # sumamos uno a la cuenta de partidas
            contador_partidas[0] += 1
            # le ponemos nombre a la partida como p1 p2 p3
            id_partida = "p" + str(contador_partidas[0])
            # aqui creamos el banco de mesa con los seis policias y lo guardamos
            partidas_activas[id_partida] = BancoModel(ARCHIVO_PLANO, estrategia=estrategia, seed=semilla)
            # sacamos la partida que acabamos de crear
            modelo = partidas_activas[id_partida]
            # lo escribimos en la terminal para saber que si se creo
            print("Nueva partida", id_partida, "estrategia:", estrategia, "semilla:", semilla)
            # le mandamos a unity el nombre el mapa y como empieza todo
            self.responder(200, {"id": id_partida, "mapa": modelo.mapa_json(), "estado": modelo.estado_json()})
            # y ya terminamos
            return

        # si unity quiere avanzar un turno
        if len(partes) == 3 and partes[0] == "partida" and partes[2] == "paso":
            # buscamos la partida
            modelo = self.buscar_partida(partes)
            # si no existe
            if modelo is None:
                # ya no hacemos nada
                return
            # vemos que version tiene unity osea el ultimo turno que vio
            version_cliente = cuerpo.get("version", modelo.version)
            # si unity va al dia y la partida no se ha acabado
            if version_cliente == modelo.version and not modelo.terminado:
                # avanzamos un turno osea juega un policia y avanza el gas
                modelo.step()
            # si unity repitio la peticion no avanzamos otra vez y nada mas le mandamos como va
            self.responder(200, modelo.estado_json())
            # y ya terminamos
            return

        # si unity quiere jugar toda la partida de un jalon
        if len(partes) == 3 and partes[0] == "partida" and partes[2] == "completa":
            # buscamos la partida
            modelo = self.buscar_partida(partes)
            # si no existe
            if modelo is None:
                # ya no hacemos nada
                return
            # aqui vamos guardando como quedo cada turno
            estados = []
            # mientras no se acabe y no pase del limite de turnos
            while not modelo.terminado and modelo.turno < TURNOS_MAXIMOS:
                # avanzamos un turno
                modelo.step()
                # y guardamos como quedo
                estados.append(modelo.estado_json())
            # le mandamos todos los turnos a unity
            self.responder(200, {"estados": estados})
            # y ya terminamos
            return

        # si la direccion no es ninguna de las de arriba le decimos que no existe
        self.responder(404, {"error": "Ruta desconocida"})

    # esta funcion es para que la terminal no se llene de texto
    def log_message(self, formato, *args):
        # nada mas escribimos que nos pidieron por ejemplo POST /partida/p1/paso
        print(self.command, self.path)


# esto nada mas pasa cuando corremos el archivo con python servidor_rescate.py
if __name__ == "__main__":
    # creamos el servidor en nuestra compu con el puerto 8585
    servidor = HTTPServer(("localhost", PUERTO), ManejadorRescate)
    # avisamos en la terminal que ya esta prendido
    print("Servidor de Rescate de Rehenes en http://localhost:" + str(PUERTO))
    # y le recordamos como se apaga
    print("Ctrl + C para detenerlo")
    # intentamos dejarlo prendido
    try:
        # aqui se queda escuchando todo el tiempo hasta que lo apaguemos
        servidor.serve_forever()
    # si alguien aprieta ctrl + c
    except KeyboardInterrupt:
        # avisamos que ya se apago
        print("\nServidor detenido")
        # y cerramos el servidor bien
        servidor.server_close()
