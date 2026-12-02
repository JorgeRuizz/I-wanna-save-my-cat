# -*- coding: utf-8 -*-
"""Comprueba el sorteo de frases del gato al reaparecer.

DOS COSAS DISTINTAS SE COMPRUEBAN ACA, y las dos fallan en silencio:

1. EL TEXTO. "Se conservan todas las frases proporcionadas, sin alteraciones"
   es un criterio que no se puede revisar leyendo: una tilde cambiada, un
   puntos suspensivos escrito con tres puntos en vez del caracter unico, una
   coma de mas. Este script lee las frases DEL ARCHIVO C# y las compara, letra
   por letra, con las que se pidieron.

2. EL SORTEO. Las reglas son de probabilidad y de secuencia —20% de
   activacion, universales despues de cualquier causa, especificas solo en la
   suya, nunca dos iguales seguidas— y ninguna se ve en una partida. Aca se
   simulan decenas de miles de reapariciones.

Mirror de RespawnCatSpecialPhrases.TryPick / TryPickFor.
"""
import io
import random
import re
import sys

SRC = "Assets/Scripts/RespawnCatSpecialPhrases.cs"

CHANCE = 0.2
CAUSES = ["Hueco", "CentroEnergia", "EnemigoNormal", "Jefe", "Grieta", "Desconocida"]


# ===================================================== lo que se pidio

EXPECTED = {
    "Hueco": [
        u"Mira por dónde caminas, ¿sí? No quiero tener que recogerte del fondo de todos los agujeros del mundo.",
        u"No todo lo que está debajo de tus pies merece convertirse en tu destino. Mira bien dónde das el siguiente paso.",
        u"Las escaleras existen por algo. Bueno, no hay escaleras… ¡pero tampoco tenías que probar si podías volar!",
        u"A veces no nos vence el enemigo, sino el suelo que dejamos de mirar.",
        u"¡Arriba! Esta vez, observa el camino antes de correr. Puedes hacerlo mejor.",
        u"Hasta los héroes caen de los precipicios. La diferencia está en que vuelven a levantarse.",
    ],
    "CentroEnergia": [
        u"No pudiste salvarlo esta vez… pero su luz no tiene por qué apagarse dentro de ti.",
        u"Una pequeña estrella ha dejado de brillar. No dejes que su oscuridad te impida encontrar las demás.",
        u"No olvides proteger tu centro. Puedes esquivar muchos golpes, pero no puedes estar en todas partes a la vez.",
        u"Ser fuerte no significa soportarlo todo. A veces significa aprender qué debes proteger primero.",
        u"Todavía quedan luces por despertar. No permitas que una pérdida decida el final de tu historia.",
        u"¿Y quién se supone que va a cuidar de ti si dejas que tus amigos se conviertan en chispitas? ¡Concéntrate!",
    ],
    "EnemigoNormal": [
        u"Ya conoces sus garras. La próxima vez, haz que conozca tu puntería.",
        u"Cada herida dibuja un mapa. Aprende a leerlo y encontrarás el camino hacia la victoria.",
        u"No ataques por atacar. Observa cuándo se acerca, encuentra su momento de debilidad y golpea.",
        u"¡Vaya! Parece que ese monstruo sí estudió para el examen. ¿Qué tal si tú también practicas un poquito?",
        u"Repetir el mismo combate esperando otro resultado no es valentía. Cambiar tu estrategia, sí.",
        u"Un enemigo más no es el final del camino. Es otra sombra que tendrás que atravesar.",
    ],
    "Jefe": [
        u"No tienes que vencerlo hoy. Mejora tus habilidades, fortalece tu cuerpo y vuelve cuando estés preparado.",
        u"Ese monstruo no va a hacerse más pequeño. Quizá sea hora de mejorar tu daño, tu velocidad o tu resistencia antes de volver.",
        u"Los gigantes parecen invencibles hasta que alguien se niega a seguir siendo pequeño.",
        u"No confundas una puerta cerrada con el final del viaje. A veces necesitas forjar una llave más fuerte.",
        u"¿Intentaste vencer a esa montaña con una cucharita? Te quiero mucho, pero vamos a mejorar esas estadísticas.",
        u"Ahora conoce tu debilidad. Aprovecha el tiempo que te ha dado la muerte para descubrir la suya.",
        u"Puedes volver a intentarlo ahora… o regresar convertido en algo que ese monstruo jamás debió despertar.",
    ],
    "Grieta": [
        u"Hay cosas que no deberían cruzar de un lado al otro. La próxima vez, no te acerques tanto a lo imposible.",
        u"La grieta no te odia. Ni siquiera sabe que existes. Eso es lo que debería darte miedo de su poder.",
        u"¡No todo lo que brilla es energía para ti! Mantén la distancia cuando la grieta empiece a deformar el mundo.",
        u"No puedes luchar contra algo que todavía no comprendes. Primero aprende a reconocer sus señales.",
        u"Por un instante, dejaste de existir aquí. Espero que aquello que te devolvió no haya venido contigo.",
        u"Incluso una realidad rota puede tener un camino de regreso. Encuentra el tuyo.",
    ],
    "Universal": [
        u"Descansa un momento. Yo sigo aquí, esperándote.",
        u"Hasta la noche más larga termina cediendo ante una pequeña luz que se niega a apagarse.",
        u"Vamos otra vez. Ya sabes un poco más que antes.",
        u"Quizá no puedas elegir cuántas veces caerás, pero todavía puedes elegir qué hacer con cada regreso.",
        u"Tienes nueve vidas, ¿no? Ah, espera… ese soy yo. Bueno, tendremos que improvisar.",
        u"La torre todavía está en pie y tu destino sigue esperando. ¡Levántate!",
        u"No necesito que seas invencible. Solo necesito que no olvides por qué empezaste.",
    ],
}


def read_arrays():
    """Lee los arreglos de frases del archivo C#, tal como estan escritos."""
    text = io.open(SRC, encoding="utf-8-sig").read()
    found = {}

    for name in EXPECTED:
        m = re.search(r"string\[\]\s+" + name + r"\s*=\s*\{(.*?)\n\s*\};",
                      text, re.S)
        if not m:
            found[name] = None
            continue

        found[name] = re.findall(r'^\s*"(.*)",\s*$', m.group(1), re.M)

    return found


def check_text():
    """Letra por letra, contra lo que se pidio."""
    found = read_arrays()
    problems = []

    for name, wanted in EXPECTED.items():
        got = found.get(name)

        if got is None:
            problems.append("falta el arreglo %s" % name)
            continue

        if len(got) != len(wanted):
            problems.append("%s: %d frases, se pidieron %d" % (name, len(got), len(wanted)))

        for i, (a, b) in enumerate(zip(got, wanted)):
            if a != b:
                problems.append("%s[%d] NO coincide:\n    archivo: %s\n    pedido:  %s" % (name, i, a, b))

    return found, problems


# ===================================================== el sorteo

class Cat(object):
    def __init__(self, bank):
        self.bank = bank
        self.last = None

    def pool_for(self, cause):
        out = list(self.bank.get(cause) or [])
        out += self.bank["Universal"]
        return out

    def pick_for(self, cause):
        pool = self.pool_for(cause)
        if not pool:
            return None
        if len(pool) > 1 and self.last in pool:
            pool.remove(self.last)
        phrase = pool[random.randrange(len(pool))]
        self.last = phrase
        return phrase

    def respawn(self, cause):
        """Una reaparicion: el 20% habla, el resto no."""
        if random.random() > CHANCE:
            return None
        return self.pick_for(cause)


def main():
    print("frases especiales del gato al reaparecer")
    print()

    bank, problems = check_text()

    if problems:
        print("EL TEXTO NO COINCIDE:")
        for p in problems:
            print("  - %s" % p)
        return 1

    total = sum(len(v) for v in bank.values())
    print("texto verificado contra lo pedido: %d frases, todas identicas" % total)
    for name in ("Hueco", "CentroEnergia", "EnemigoNormal", "Jefe", "Grieta", "Universal"):
        print("  %-15s %d" % (name, len(bank[name])))
    print()

    random.seed(7)

    # ---------------------------------------------- 1) la probabilidad
    runs = 200000
    cat = Cat(bank)
    spoke = sum(1 for _ in range(runs) if cat.respawn(random.choice(CAUSES)) is not None)
    rate = spoke / float(runs)

    print("activacion sobre %d reapariciones: %.2f%% (se pidio 20%%)" % (runs, rate * 100))

    rate_ok = abs(rate - CHANCE) < 0.005

    # -------------------------------- 2) cada frase, solo donde corresponde
    specific_leak = 0
    universal_seen = {}
    unknown_only_universal = True

    for cause in CAUSES:
        cat = Cat(bank)
        seen = set()
        for _ in range(20000):
            p = cat.pick_for(cause)
            seen.add(p)

        allowed = set(bank.get(cause) or []) | set(bank["Universal"])
        if not seen <= allowed:
            specific_leak += 1

        # Las universales tienen que poder salir despues de CUALQUIER causa.
        universal_seen[cause] = len(seen & set(bank["Universal"]))

        if cause == "Desconocida" and not seen <= set(bank["Universal"]):
            unknown_only_universal = False

    # --------------------------------------- 3) nunca dos iguales seguidas
    cat = Cat(bank)
    repeats = 0
    prev = None
    for _ in range(100000):
        p = cat.pick_for(random.choice(CAUSES))
        if p is not None and p == prev:
            repeats += 1
        prev = p

    print("frases especificas fuera de su causa: %d" % specific_leak)
    print("universales vistas por causa:         %s"
          % ", ".join("%s %d/7" % (c[:4], universal_seen[c]) for c in CAUSES))
    print("repeticiones consecutivas:            %d de 100000" % repeats)
    print()

    rows = [
        ("solo el 20% de las reapariciones habla", rate_ok),
        ("las especificas solo salen en su causa", specific_leak == 0),
        ("las universales salen despues de cualquier causa",
         all(universal_seen[c] == len(bank["Universal"]) for c in CAUSES)),
        ("causa desconocida: solo universales", unknown_only_universal),
        ("nunca repite la frase anterior", repeats == 0),
    ]

    ok = True
    for label, passed in rows:
        print("  [%s] %s" % ("OK" if passed else "FALLA", label))
        ok = ok and passed

    print()
    print("RESULTADO: " + ("OK" if ok else "FALLA"))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
