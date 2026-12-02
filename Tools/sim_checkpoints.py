# -*- coding: utf-8 -*-
"""
Tarea 2 — simula las reglas de los checkpoints y de la ayuda por intentos
(`MiniGameCheckpoints` y `MiniGameAttempts`).

QUE COMPRUEBA
  1. La cantidad de checkpoints por dificultad: 1 en Dificil, 3 en Normal,
     4 en Facil.
  2. Su reparto a lo largo del recorrido: el de Dificil en la mitad justa, los
     de Normal en los tercios, los de Facil repartidos.
  3. Que el costo SIEMPRE crezca con la distancia, en las tres dificultades.
  4. Que el metodo de pago se fije una sola vez y no se pueda alternar.
  5. Que el camino NO se hunda: encender una vela deja el piso entero.
  6. Que no quede codigo muerto del hundido, ni falte nada del resto.
  7. Que la ayuda salga en el intento 10, 20, 30... y no antes ni dos veces.

LA VELA (agregado al convertir el atajo en checkpoint fisico)
  8. Que encender la vela y activar el checkpoint sean dos cosas distintas, y
     que haga falta la primera para la segunda: no se puede pagar un
     checkpoint al que no se llego.
  9. Que el punto de retorno al caerse sea la vela ACTIVADA mas adelantada, y
     la largada mientras no haya ninguna. Era el agujero de verdad del diseño
     viejo: activar un checkpoint no cambiaba donde reaparecias.
 10. Que una vela encendida y no pagada NO sirva de punto de retorno.

EL MENU Y LOS ESTADOS (agregado despues del reporte de bugs)
 11. Que la llama de la vela dependa UNICAMENTE del pago. Intentar comprar
     sin energia no puede dejarla encendida.
 12. Que una opcion bloqueada no cierre el cartel, no toque el progreso y
     diga por que.
 13. Que "volver al juego" no reinicie, no mueva la bola y no cambie nada.
 14. Que la congelacion se cuente, para que dos clientes superpuestos no se
     descongelen uno al otro.

LA SECUENCIA DE LA FLECHA DE LUZ (agregado al rehacer la activacion)
 15. Que el empujon del meteorito nunca deje al jugador sobre un hueco, y que
     se corte antes del primer pozo del camino de atras.
 16. Que durante TODA la secuencia el minijuego este congelado, asi la bola no
     puede rodar, caerse ni reaparecer en la largada.
 17. (retirado: el camino ya no se hunde)
 18. Que el camino de adelante y la celda de la vela se conserven.
 19. Que morir despues devuelva al checkpoint y no rehaga el piso de atras.

Los controles usan las versiones equivocadas de cada cosa y tienen que fallar.
"""
import sys

FACIL, NORMAL, DIFICIL = 0, 1, 2
NOMBRE = {FACIL: "Facil", NORMAL: "Normal", DIFICIL: "Dificil"}

MINIMUM_COST = 40
HELP_EVERY = 10
STRANDED_MARGIN = 0.02

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def count_for(level):
    if level == DIFICIL:
        return 1
    if level == FACIL:
        return 4
    return 3


def top_cost_for(level):
    if level == DIFICIL:
        return 900
    if level == FACIL:
        return 220
    return 450


def plan(level, costos_planos=False):
    """`MiniGameCheckpoints.Plan`."""
    n = count_for(level)
    top = top_cost_for(level)

    spots = []
    for i in range(n):
        fraction = (i + 1) / float(n + 1)
        if costos_planos:
            cost = top          # el control: todos cuestan lo mismo
        else:
            cost = max(MINIMUM_COST, int(round(top * fraction)))
        spots.append((fraction, cost))
    return spots


class Estado(object):
    """`MiniGameCheckpoints`, la parte con memoria."""

    def __init__(self):
        self.chosen = {}
        self.sunk = {}

    def method_of(self, floor, game, index):
        return self.chosen.get((floor, game, index), "None")

    def choose(self, floor, game, index, method):
        key = (floor, game, index)
        if key in self.chosen:
            return False
        self.chosen[key] = method
        return True

    def sunk_up_to(self, floor, game):
        return self.sunk.get((floor, game), 0.0)

    def sink(self, floor, game, fraction):
        key = (floor, game)
        if key in self.sunk and self.sunk[key] >= fraction:
            return
        self.sunk[key] = max(0.0, min(1.0, fraction))

    def clear(self, floor, game):
        self.sunk.pop((floor, game), None)
        for k in [k for k in self.chosen if k[0] == floor and k[1] == game]:
            del self.chosen[k]

    def is_stranded(self, floor, game, index, arrows, progress):
        if arrows > 0:
            return False
        if self.method_of(floor, game, index) != "FlechaDeLuz":
            return False
        return progress <= self.sunk_up_to(floor, game) + STRANDED_MARGIN


print("=" * 74)
print("Tarea 2 — checkpoints y ayuda por intentos")
print("=" * 74)

# ===================================================================
# 1, 2 y 3. El plan de cada dificultad.
# ===================================================================
print("")
print("  %-9s %-9s %s" % ("dificultad", "cuantos", "posicion y costo"))

esperados = {DIFICIL: 1, NORMAL: 3, FACIL: 4}

for level in (DIFICIL, NORMAL, FACIL):
    spots = plan(level)

    detalle = "   ".join("%.0f%% -> %d" % (f * 100, c) for f, c in spots)
    print("  %-9s %-9d %s" % (NOMBRE[level], len(spots), detalle))

    chequear(len(spots) == esperados[level],
             "%s tiene %d checkpoints y deberia tener %d"
             % (NOMBRE[level], len(spots), esperados[level]))

    # Progresion del costo.
    for i in range(1, len(spots)):
        chequear(spots[i][1] > spots[i - 1][1],
                 "%s: el checkpoint %d cuesta %d y el anterior %d — el costo "
                 "no crece con la distancia"
                 % (NOMBRE[level], i, spots[i][1], spots[i - 1][1]))

    # Reparto: ninguno al principio ni al final, y ordenados.
    for i, (f, _) in enumerate(spots):
        chequear(0.0 < f < 1.0,
                 "%s: el checkpoint %d cae en %.2f, fuera del recorrido"
                 % (NOMBRE[level], i, f))
        if i:
            chequear(f > spots[i - 1][0],
                     "%s: los checkpoints no estan ordenados" % NOMBRE[level])

# El de Dificil, en la mitad justa.
chequear(abs(plan(DIFICIL)[0][0] - 0.5) < 1e-9,
         "el unico checkpoint de Dificil no esta en la mitad: %.3f"
         % plan(DIFICIL)[0][0])

# Los de Normal, en los tercios.
tercios = [f for f, _ in plan(NORMAL)]
chequear(all(abs(tercios[i] - (i + 1) / 4.0) < 1e-9 for i in range(3)),
         "los de Normal no caen en cuartos parejos: %s" % tercios)

print("")
print("   el de Dificil cae en la mitad justa; los demas repartidos parejo")

# ===================================================================
# 4. El metodo no se puede cambiar.
# ===================================================================
print("")
print("-" * 74)
print("El metodo de pago")

e = Estado()

chequear(e.choose(1, 0, 0, "Energia"), "no se pudo elegir el primer metodo")
chequear(not e.choose(1, 0, 0, "FlechaDeLuz"),
         "se pudo cambiar de energia a flechas: el metodo tiene que quedar "
         "fijo")
chequear(e.method_of(1, 0, 0) == "Energia",
         "el metodo cambio pese a que la segunda eleccion fue rechazada")

# Y otro checkpoint del mismo minijuego si puede elegir distinto.
chequear(e.choose(1, 0, 1, "FlechaDeLuz"),
         "el segundo checkpoint no pudo elegir su propio metodo")

# Y otro minijuego no hereda nada.
chequear(e.method_of(1, 1, 0) == "None",
         "el minijuego 1 heredo el metodo del minijuego 0")
chequear(e.method_of(2, 0, 0) == "None",
         "el piso 2 heredo el metodo del piso 1")

print("   fijado una vez, no se alterna   OK")
print("   cada checkpoint, minijuego y piso lleva el suyo   OK")

# ===================================================================
# 5 y 6. EL CAMINO YA NO SE HUNDE.
# ===================================================================
print("")
print("-" * 74)
print("El camino entero")

# Aqui se probaban dos cosas que ya no existen:
#
#   - Que la frontera de lo hundido solo avanzara, nunca retrocediera.
#   - Que el "sin salida" (sin flechas Y camino cortado) necesitara las DOS
#     condiciones.
#
# Encender una vela ya no quema el puente detras: el piso queda entero y el
# jugador puede volver por donde vino. Lo que la vela compra es un punto de
# retorno, no un camino de ida.
#
# Con el camino siempre entero, quedarse encerrado dejo de ser posible — asi
# que `IsStranded` y toda la frontera salieron de `MiniGameCheckpoints`. Lo que
# se comprueba ahora es que NO quede nada de eso: codigo muerto que diga que el
# piso se hunde es peor que ninguno, porque la proxima persona lo creera.

import io as _io
import os as _os

_RAIZ = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))
_FUENTE = _os.path.join(_RAIZ, 'Assets', 'Scripts', 'MiniGameCheckpoints.cs')

_cs = _io.open(_FUENTE, encoding='utf-8', errors='replace').read()


def _codigo(texto):
    """Sin comentarios: este proyecto documenta lo que se quito tanto como lo
    que quedo, asi que buscar el nombre a secas encuentra la explicacion."""
    vivas = []
    for linea in texto.split(chr(10)):
        recortada = linea.strip()
        if recortada.startswith('//'):
            continue
        vivas.append(linea)
    return chr(10).join(vivas)


_vivo = _codigo(_cs)

for muerto in ('sunkUpTo', 'IsStranded', 'StrandedMargin', 'void Sink('):
    chequear(muerto not in _vivo,
             "`%s` sigue vivo en MiniGameCheckpoints: el hundido tenia que "
             "salir entero" % muerto)

# Y lo que SI tiene que seguir estando, para que el borrado no se haya llevado
# nada por delante.
for vivo in ('struct Spot', 'enum Method', 'Spot[] Plan', 'MethodOf',
             'bool Choose', 'WasReached', 'MarkReached', 'RespawnFraction'):
    chequear(vivo in _vivo,
             "`%s` desaparecio de MiniGameCheckpoints: el borrado se llevo "
             "algo que hacia falta" % vivo)

print("   el hundido salio entero y el resto de la clase quedo intacto   OK")

# ===================================================================
# 7. La ayuda, cada diez.
# ===================================================================
print("")
print("-" * 74)
print("La ayuda por intentos")

contador = {}


def register_failure(floor, game):
    key = (floor, game)
    contador[key] = contador.get(key, 0) + 1
    return contador[key] % HELP_EVERY == 0


ofrecida_en = [i for i in range(1, 46) if register_failure(1, 0)]

print("   en 45 intentos perdidos, la ayuda salio en: %s" % ofrecida_en)

chequear(ofrecida_en == [10, 20, 30, 40],
         "la ayuda salio en %s y deberia salir cada %d" % (ofrecida_en, HELP_EVERY))

# Cada minijuego lleva su cuenta.
contador.clear()
for _ in range(9):
    register_failure(1, 0)
salio_otro = register_failure(1, 1)

chequear(not salio_otro,
         "el minijuego 1 heredo los 9 fallos del minijuego 0")

print("   cada minijuego lleva su propia cuenta   OK")

# ===================================================================
# Dientes: costos planos.
# ===================================================================
print("")
print("-" * 74)
print("Control: costos planos")

rotos = 0
for level in (DIFICIL, NORMAL, FACIL):
    spots = plan(level, costos_planos=True)
    for i in range(1, len(spots)):
        if not spots[i][1] > spots[i - 1][1]:
            rotos += 1

print("   pares de checkpoints que no progresan: %d  %s"
      % (rotos, "(como se esperaba)" if rotos else "<-- no detecta nada"))

chequear(rotos > 0,
         "el control no reproduce el problema: la prueba de progresion no "
         "estaria probando nada")

# ===================================================================
# 8, 9 y 10. La vela: llegar, pagar, y volver.
# ===================================================================
print("")
print("-" * 74)
print("La vela de checkpoint")


class Velas(object):
    """Espejo de la parte nueva de `MiniGameCheckpoints`."""

    def __init__(self, nivel):
        self.nivel = nivel
        self.encendidas = set()
        self.metodo = {}

    def llegar(self, i):
        """`Light`: devuelve True solo la primera vez."""
        if i in self.encendidas:
            return False
        self.encendidas.add(i)
        return True

    def esta_encendida(self, i):
        return i in self.encendidas

    def activar(self, i, metodo):
        """Espejo de lo que hace `ShowCheckpointMenu` + `Choose`: no se puede
        pagar lo que no se encendio, y el metodo se fija una sola vez."""
        if not self.esta_encendida(i):
            return False
        if i in self.metodo:
            return False
        self.metodo[i] = metodo
        return True

    def esta_activa(self, i):
        return i in self.metodo

    def punto_de_retorno(self):
        """`RespawnFraction`: la fraccion de la activada mas adelantada, o -1."""
        mejor = -1.0
        for i, spot in enumerate(plan(self.nivel)):
            if i not in self.metodo:
                continue
            if spot[0] > mejor:
                mejor = spot[0]
        return mejor


# 8. No se puede pagar un checkpoint al que no se llego.
v = Velas(NORMAL)
chequear(not v.activar(1, "energia"),
         "se pudo activar un checkpoint sin haber llegado a su vela")
chequear(v.punto_de_retorno() == -1.0,
         "sin llegar a ninguna vela ya habia punto de retorno")

chequear(v.llegar(1), "llegar por primera vez no encendio la vela")
chequear(not v.llegar(1), "volver a pasar por la vela la conto como nueva")

# Encendida pero sin pagar: todavia no es punto de retorno (prueba 10).
chequear(v.esta_encendida(1), "la vela no quedo encendida")
chequear(not v.esta_activa(1), "la vela quedo activa sin haberla pagado")
chequear(v.punto_de_retorno() == -1.0,
         "una vela encendida y sin pagar ya servia de punto de retorno")

# Ahora si: pagada.
chequear(v.activar(1, "energia"), "no se pudo activar una vela encendida")
chequear(v.esta_activa(1), "la vela pagada no quedo activa")

# Y el metodo sigue sin poder cambiarse, igual que antes.
chequear(not v.activar(1, "flecha"), "se pudo cambiar el metodo de pago")

# 9. El punto de retorno es la activada MAS ADELANTADA.
esperado = plan(NORMAL)[1][0]
chequear(abs(v.punto_de_retorno() - esperado) < 1e-6,
         "el punto de retorno dio %.3f y la vela activada esta en %.3f"
         % (v.punto_de_retorno(), esperado))

# Activar una de ATRAS despues no puede retroceder el punto de retorno.
v.llegar(0)
v.activar(0, "energia")
chequear(abs(v.punto_de_retorno() - esperado) < 1e-6,
         "activar una vela de atras retrocedio el punto de retorno a %.3f"
         % v.punto_de_retorno())

# Y activar una de adelante si lo adelanta.
v.llegar(2)
v.activar(2, "energia")
esperado2 = plan(NORMAL)[2][0]
chequear(abs(v.punto_de_retorno() - esperado2) < 1e-6,
         "activar la vela de adelante no movio el punto de retorno")

print("   llegar y pagar son dos pasos, y el retorno sigue a la mas adelantada   OK")

# En las tres dificultades, el punto de retorno siempre es una de las
# fracciones del plan y nunca algo inventado.
for nivel in (FACIL, NORMAL, DIFICIL):
    v = Velas(nivel)
    fracciones = [sp[0] for sp in plan(nivel)]

    for i in range(len(fracciones)):
        v.llegar(i)
        v.activar(i, "energia")
        chequear(abs(v.punto_de_retorno() - max(fracciones[:i + 1])) < 1e-6,
                 "en %s con %d velas activas el retorno no es la mas adelantada"
                 % (NOMBRE[nivel], i + 1))

# ===================================================================
# Dientes de la vela.
# ===================================================================
print("")
print("-" * 74)
print("Controles de la vela")


class VelasSinLlegar(Velas):
    """El control del boton viejo: se podia activar desde cualquier lado, sin
    haber llegado. Es literalmente el diseño que se vino a corregir."""

    def activar(self, i, metodo):
        if i in self.metodo:
            return False
        self.metodo[i] = metodo
        return True


c = VelasSinLlegar(NORMAL)
chequear(c.activar(2, "energia"),
         "el control no reproduce el boton viejo: tendria que dejar activar "
         "sin haber llegado")
print("   el boton viejo activaba sin llegar   OK (control reproduce el bug)")


class VelasSinRetorno(Velas):
    """El control del comportamiento viejo: caerse devolvia SIEMPRE a la
    largada, por mas checkpoints pagados que hubiera."""

    def punto_de_retorno(self):
        return -1.0


c = VelasSinRetorno(NORMAL)
c.llegar(1)
c.activar(1, "energia")
chequear(c.punto_de_retorno() == -1.0,
         "el control no reproduce el bug: con el codigo viejo el checkpoint "
         "pagado tendria que seguir devolviendo a la largada")
print("   el checkpoint viejo no cambiaba donde reaparecias   OK (control reproduce el bug)")

# Y el control tiene que DIFERIR del bueno: si los dos dieran lo mismo, la
# prueba 9 no estaria probando nada.
bueno = Velas(NORMAL)
bueno.llegar(1)
bueno.activar(1, "energia")
chequear(bueno.punto_de_retorno() != c.punto_de_retorno(),
         "el arreglo del punto de retorno da lo mismo que el bug: no se "
         "estaria probando nada")

# ===================================================================
# 11 a 14. El menu y los estados.
# ===================================================================
print("")
print("-" * 74)
print("El menu de la vela y los estados")


class Juego(object):
    """Espejo del minijuego en lo que hace al cartel: donde esta la bola, que
    velas se alcanzaron, cuales se pagaron, y si esta congelado."""

    def __init__(self, nivel, energia, flechas):
        self.nivel = nivel
        self.energia = energia
        self.flechas = flechas
        self.alcanzadas = set()
        self.metodo = {}
        self.holds = 0
        self.menu_hold = False
        self.bola = 0.0
        self.reinicios = 0

    # ---- la congelacion, contada ----
    @property
    def congelado(self):
        return self.holds > 0

    def tomar_hold(self):
        self.holds += 1

    def soltar_hold(self):
        self.holds = max(0, self.holds - 1)

    def congelar_menu(self):
        if self.menu_hold:
            return
        self.menu_hold = True
        self.tomar_hold()

    def descongelar_menu(self):
        if not self.menu_hold:
            return
        self.menu_hold = False
        self.soltar_hold()

    # ---- la vela ----
    def llegar(self, i):
        if self.congelado:
            return False          # con un cartel abierto no se mide nada
        self.alcanzadas.add(i)
        return True

    def encendida(self, i):
        """Lo que se DIBUJA. Solo el pago."""
        return i in self.metodo

    def abrir_cartel(self, i):
        """Devuelve las opciones, cada una con si esta bloqueada."""
        if i not in self.alcanzadas:
            return None

        self.congelar_menu()

        costo = plan(self.nivel)[i][1]

        return {
            "energia": {"bloqueada": self.energia < costo, "costo": costo},
            "flecha": {"bloqueada": self.flechas <= 0},
        }

    def pulsar(self, i, opcion, opciones):
        """Aprieta un boton. Devuelve (cartel_sigue_abierto, aviso)."""
        if opciones[opcion]["bloqueada"]:
            # NO cierra, NO paga, NO toca nada.
            return True, "bloqueada"

        self.descongelar_menu()

        if opcion == "energia":
            self.energia -= opciones[opcion]["costo"]
            self.metodo[i] = "energia"
        else:
            self.flechas -= 1
            self.metodo[i] = "flecha"

        return False, None

    def volver_al_juego(self):
        """El boton de volver: se va el cartel y nada mas."""
        self.descongelar_menu()
        return False


# ---- 11. La llama es el pago ----
j = Juego(NORMAL, energia=10, flechas=0)     # pobrisimo a proposito
j.llegar(1)

chequear(not j.encendida(1), "la vela se encendio solo por llegar")

ops = j.abrir_cartel(1)
chequear(ops is not None, "no se pudo abrir el cartel de una vela alcanzada")
chequear(ops["energia"]["bloqueada"], "con 10 de energia la opcion no salio bloqueada")

abierto, aviso = j.pulsar(1, "energia", ops)
chequear(abierto, "apretar una opcion bloqueada cerro el cartel")
chequear(aviso == "bloqueada", "apretar una opcion bloqueada no dio aviso")
chequear(not j.encendida(1),
         "la vela quedo ENCENDIDA despues de intentar comprarla sin energia")
chequear(j.energia == 10, "intentar comprar sin energia igual cobro algo")
chequear(1 not in j.metodo, "intentar comprar sin energia fijo un metodo de pago")

print("   intentar comprar sin energia deja la vela apagada y no cobra   OK")

# Y con energia de sobra si se enciende.
j2 = Juego(NORMAL, energia=5000, flechas=0)
j2.llegar(1)
ops2 = j2.abrir_cartel(1)
chequear(not ops2["energia"]["bloqueada"], "con 5000 de energia salio bloqueada igual")

abierto2, _ = j2.pulsar(1, "energia", ops2)
chequear(not abierto2, "pagar no cerro el cartel")
chequear(j2.encendida(1), "pagar no encendio la vela")
print("   pagando si se enciende   OK")

# ---- 12. La flecha, igual ----
j3 = Juego(NORMAL, energia=0, flechas=0)
j3.llegar(0)
ops3 = j3.abrir_cartel(0)
chequear(ops3["flecha"]["bloqueada"], "sin flechas la opcion no salio bloqueada")

abierto3, _ = j3.pulsar(0, "flecha", ops3)
chequear(abierto3, "apretar la flecha bloqueada cerro el cartel")
chequear(j3.flechas == 0, "apretar la flecha bloqueada gasto una flecha")
chequear(not j3.encendida(0), "apretar la flecha bloqueada encendio la vela")
print("   la flecha bloqueada tampoco gasta ni cierra   OK")

# ---- 13. Volver al juego no toca nada ----
j4 = Juego(NORMAL, energia=5000, flechas=3)
j4.bola = 0.42
j4.llegar(1)
antes = (j4.energia, j4.flechas, j4.bola, j4.reinicios, dict(j4.metodo))

j4.abrir_cartel(1)
chequear(j4.congelado, "abrir el cartel no congelo el minijuego")

j4.volver_al_juego()

chequear(not j4.congelado, "volver al juego no descongelo")
despues = (j4.energia, j4.flechas, j4.bola, j4.reinicios, dict(j4.metodo))
chequear(antes == despues,
         "volver al juego cambio algo: antes %s, despues %s" % (antes, despues))
print("   volver al juego descongela y no toca nada mas   OK")

# ---- 14. La congelacion se cuenta ----
j5 = Juego(NORMAL, energia=5000, flechas=0)
j5.tomar_hold()                       # el respiro de arranque
j5.llegar(1)                          # congelado: no se mide
chequear(1 not in j5.alcanzadas, "congelado, igual se conto que llego a la vela")

j5.soltar_hold()
j5.llegar(1)
j5.abrir_cartel(1)
chequear(j5.congelado, "el cartel no congelo")

# Y un segundo cliente superpuesto no se pisa con el del cartel.
j5.tomar_hold()
j5.descongelar_menu()
chequear(j5.congelado,
         "cerrar el cartel descongelo el minijuego pese a que otra cosa "
         "todavia lo tenia tomado")
j5.soltar_hold()
chequear(not j5.congelado, "soltar el ultimo hold no descongelo")

# Cerrar dos veces no deja la cuenta en negativo ni roba el hold de otro.
j5.tomar_hold()
j5.descongelar_menu()
j5.descongelar_menu()
chequear(j5.congelado, "cerrar el cartel dos veces le robo el hold al otro cliente")
print("   la congelacion se cuenta y los clientes no se pisan   OK")

# ===================================================================
# Dientes del menu.
# ===================================================================
print("")
print("-" * 74)
print("Controles del menu")


class JuegoVelaAlLlegar(Juego):
    """EL CONTROL del bug reportado: la llama se encendia al llegar."""

    def encendida(self, i):
        return i in self.alcanzadas or i in self.metodo


c = JuegoVelaAlLlegar(NORMAL, energia=10, flechas=0)
c.llegar(1)
ops_c = c.abrir_cartel(1)
c.pulsar(1, "energia", ops_c)
chequear(c.encendida(1),
         "el control no reproduce el bug: con la llama atada a 'llegue', la "
         "vela tendria que quedar encendida tras el intento fallido")
print("   con la llama atada a 'llegue', quedaba encendida sin pagar   OK (control)")


class JuegoAccionNula(Juego):
    """EL CONTROL del boton sin accion: `Run` descarta el cartel ANTES de
    ejecutar, asi que una opcion sin accion cierra y no hace nada."""

    def pulsar(self, i, opcion, opciones):
        self.descongelar_menu()
        if opciones[opcion]["bloqueada"]:
            return False, None        # cerro, sin avisar nada
        return False, None


c2 = JuegoAccionNula(NORMAL, energia=10, flechas=0)
c2.llegar(1)
ops_c2 = c2.abrir_cartel(1)
abierto_c2, aviso_c2 = c2.pulsar(1, "energia", ops_c2)
chequear(not abierto_c2 and aviso_c2 is None,
         "el control no reproduce el bug: la opcion sin accion tendria que "
         "cerrar el cartel sin decir nada")
print("   la opcion sin accion cerraba el cartel en silencio   OK (control)")


class JuegoCongelaBool(Juego):
    """EL CONTROL de la congelacion como bool: el primero que suelta
    descongela por todos."""

    def tomar_hold(self):
        self.holds = 1

    def soltar_hold(self):
        self.holds = 0


c3 = JuegoCongelaBool(NORMAL, energia=5000, flechas=0)
c3.tomar_hold()                 # el respiro
c3.alcanzadas.add(1)
c3.abrir_cartel(1)
c3.descongelar_menu()           # se cierra el cartel
chequear(not c3.congelado,
         "el control no reproduce el problema: con un bool, cerrar el cartel "
         "tendria que descongelar pese al respiro todavia activo")
print("   con un bool, cerrar el cartel descongelaba el respiro ajeno   OK (control)")

# ===================================================================
# 15 a 19. La secuencia de la flecha de luz.
# ===================================================================
print("")
print("-" * 74)
print("La secuencia de la flecha de luz")

LARGO = 61                      # losas del recorrido
PASO = 1.0 / (LARGO - 1)
EMPUJON = 4                     # KnockbackCells


class Camino(object):
    """El piso del minijuego: una losa por celda, con o sin hueco."""

    def __init__(self):
        self.huecos = set()

    def es_hueco(self, i):
        return i in self.huecos

    def cavar(self, i):
        if 0 <= i < LARGO:
            self.huecos.add(i)

    def restaurar(self, i):
        self.huecos.discard(i)

    def frac(self, i):
        return i * PASO

    def celda(self, f):
        return int(round(f / PASO))


def empujon(camino, vela):
    """`BalanceMiniGame.KnockbackSpot`: hacia atras, parandose antes del
    primer hueco."""
    mejor = vela

    for i in range(1, EMPUJON + 1):
        at = vela - i
        if at < 0:
            break
        if camino.es_hueco(at):
            break
        mejor = at

    return mejor


def hundir_todo_atras(camino, vela):
    """`SinkEverythingBehind`: todo lo de atras, y la celda de la vela se
    conserva."""
    for i in range(0, vela):
        camino.cavar(i)

    camino.restaurar(vela)
    return vela - 1                      # la frontera que se guarda


def hundir_viejo(camino, vela, losas):
    """EL CONTROL: la version vieja, que hundia solo unas pocas losas."""
    for i in range(1, losas + 1):
        at = vela - i
        if at >= 0:
            camino.cavar(at)

    return vela - 1                      # pero guardaba la MISMA frontera


def reconstruir(frontera):
    """`RestoreSunkPath`: al morir se rehace el mapa y se vuelve a hundir
    todo hasta la frontera guardada."""
    camino = Camino()
    for i in range(0, frontera + 1):
        camino.cavar(i)
    return camino


# ---- 15. El empujon nunca te deja en un pozo ----
malos = 0
for vela in range(1, LARGO):
    for hueco_en in range(0, vela):
        c = Camino()
        c.cavar(hueco_en)

        donde = empujon(c, vela)
        if c.es_hueco(donde):
            malos += 1

chequear(malos == 0, "%d empujones terminaron sobre un hueco" % malos)

# Y se corta ANTES del hueco, no lo saltea.
c = Camino()
c.cavar(30)                      # un pozo a dos casillas por detras de la 32
chequear(empujon(c, 32) == 31,
         "el empujon salteo el pozo: termino en %d y deberia frenar en 31" % empujon(c, 32))

# Sin pozos, empuja las cuatro completas.
c = Camino()
chequear(empujon(c, 40) == 36, "sin pozos el empujon no llego a 4 casillas")

# Y cerca de la largada no se pasa del borde.
c = Camino()
chequear(empujon(c, 2) == 0, "cerca de la largada el empujon se salio del mapa")
print("   el empujon frena antes del primer pozo y nunca cae en uno   OK")


class EmpujonCiego(object):
    """EL CONTROL: empujar las cuatro casillas sin mirar si hay pozos."""

    @staticmethod
    def donde(camino, vela):
        return max(0, vela - EMPUJON)


# EL POZO VA EN LA CELDA DE ATERRIZAJE (32 - 4 = 28) y no en una del medio.
# Mi primer control lo puso en la 30 y no mordia: empujando a ciegas se pasa
# POR ENCIMA de esa casilla y aterriza en la 28, que estaba firme. Lo que hay
# que reproducir es caer en el pozo, no sobrevolarlo.
c = Camino()
c.cavar(28)

chequear(not c.es_hueco(empujon(c, 32)),
         "el empujon bueno termino en un pozo: %d" % empujon(c, 32))
chequear(c.es_hueco(EmpujonCiego.donde(c, 32)),
         "el control no reproduce el problema: empujando a ciegas tendria que "
         "caer en el pozo de la 28")
print("   empujando a ciegas caia en el pozo   OK (control)")

# ---- 16. Congelado toda la secuencia ----
class Secuencia(object):
    """Las etapas de la activacion, contando los holds de congelacion."""

    def __init__(self, congela_toda):
        self.congela_toda = congela_toda
        self.holds = 0
        self.rodo = False
        self.reapariciones_en_largada = 0

    @property
    def congelado(self):
        return self.holds > 0

    def correr(self):
        # El cartel estaba congelando mientras se leia...
        self.holds += 1
        # ...y `Run` lo descarta antes de llamar a la accion: se descongela.
        self.holds -= 1

        if self.congela_toda:
            self.holds += 1          # la corrutina vuelve a congelar

        # Las etapas, cada una con su tiempo de espera.
        for etapa in ("meteorito", "impulso", "apuntado", "disparo",
                      "espera3s", "iman", "hundido"):
            if not self.congelado:
                # Sin congelar, la bola retoma su velocidad y rueda.
                self.rodo = True
                if etapa in ("apuntado", "espera3s"):
                    self.reapariciones_en_largada += 1

        if self.congela_toda:
            self.holds -= 1

        return self


buena = Secuencia(congela_toda=True).correr()
chequear(buena.congelado is False, "la secuencia termino sin descongelar")
chequear(not buena.rodo, "la bola rodo sola durante la secuencia")
chequear(buena.reapariciones_en_largada == 0,
         "hubo %d reapariciones durante la secuencia" % buena.reapariciones_en_largada)
print("   congelada de punta a punta: la bola no rueda ni reaparece   OK")

mala = Secuencia(congela_toda=False).correr()
chequear_control = chequear
chequear(mala.rodo and mala.reapariciones_en_largada > 0,
         "el control no reproduce el bug: sin volver a congelar, la bola "
         "tendria que rodar y reaparecer")
print("   sin volver a congelar, rodaba y reaparecia   OK (control)")

# ---- 17 y 18: RETIRADOS. El camino ya no se hunde ----
#
# Probaban que al activar quedara hundido TODO el camino de atras y que eso
# coincidiera con lo que se reconstruye al morir. Encender una vela ya no
# quema el puente: el piso queda entero, asi que no hay nada que coincida.

# ---- 19. Morir devuelve al checkpoint ----
#
# Esta parte SI sigue valiendo, y es la que de verdad importaba: lo que la
# vela compra es el punto de retorno. Lo que se quito fue el castigo que
# venia de regalo (quemar el camino), no la recompensa.
v = Velas(NORMAL)
v.llegar(1)
v.activar(1, "flecha")

retorno = v.punto_de_retorno()
chequear(retorno > 0, "tras activar con flecha no hay punto de retorno")

# Y con dos activadas, al mas adelantado.
v.llegar(2)
v.activar(2, "energia")
chequear(v.punto_de_retorno() > retorno,
         "activar una vela mas adelante no movio el punto de retorno")

print("   morir devuelve al checkpoint mas adelantado   OK")

print("")
print("=" * 74)
if fallos:
    print("FALLOS: %d" % len(fallos))
    for f in fallos:
        print("  - %s" % f)
    sys.exit(1)

print("TODO OK - reglas, cartel, vela, y la secuencia de la flecha de luz")
