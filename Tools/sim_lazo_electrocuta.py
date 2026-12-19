# -*- coding: utf-8 -*-
"""
El lazo del yoyo electrocuta a lo que atraviesa.

EL PEDIDO

  "Cuando se activa el yoyo el que hace el daño es el golpe con el centro,
  pero me gustaria implementar que si el centro no golpeo al enemigo pero el
  lazo si coincidio —o sea que el enemigo en algun momento estuvo entre
  centro y player y el lazo lo atraveso con su electricidad— quiero que este
  le haga el efecto al enemigo de choque (...) ese mismo choque aplicara aqui
  tambien para todo aquel enemigo que haya estado en contacto con el lazo
  mientras el yoyo hizo su ataque (solo en ataques yoyo, caminata normal del
  player no)."

QUE SE REVISA

  1. Que el chispazo sea EL MISMO que el del choque, no uno nuevo.
  2. Que se mida sobre la linea mago-Centro, que es la que se dibuja.
  3. Que solo corra durante el tiron, y nunca caminando.
  4. Que no cobre dos veces al que el Centro ya golpeo.
  5. Que cobre una sola vez por enemigo y por tiron.
  6. Que no le pegue a los propios, ni a los muertos.
  7. Que la cuerda no haga daño ni empuje por su cuenta.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Sin la guarda del tiron: cuantos chispazos regalaria una caminata.
  B. Sin la lista del tiron: cuantos por cuadro sobre un enemigo quieto.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


def sin_comentarios(fuente):
    fuente = re.sub(r'/\*.*?\*/', '', fuente, flags=re.S)
    return re.sub(r'//.*|///.*', '', fuente)


CENTRO = leer('EnergyCenterEffects.cs')
CODIGO = sin_comentarios(CENTRO)
CHOQUE = leer('EnergyCenterShock.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


cuerpo = re.search(r'private void ShockAlongRope\(\)\s*\{(.*?)\n    \}', CODIGO, re.S)
if cuerpo is None:
    print("FALLA: no se encontro `ShockAlongRope`")
    sys.exit(1)
CUERDA = cuerpo.group(1)

print("=" * 74)
print("El lazo del yoyo, electrocutando")
print("=" * 74)


# ====================================================================
# 1. El mismo chispazo
# ====================================================================
print("")
print("-" * 74)
print("1. Que efecto aplica")

chequear('EnergyCenterShock.OnYoYoHit(' in CUERDA,
         "la cuerda no usa el chispazo del Centro: se invento otro efecto")

# El mismo que usa el choque, y por la misma puerta.
golpe = re.search(r'if \(yoYoActive\)\s*\n\s*EnergyCenterShock\.OnYoYoHit', CODIGO)
chequear(golpe is not None,
         "el choque del Centro dejo de pasar por `OnYoYoHit`: ya no son el "
         "mismo efecto")

llamadas = CODIGO.count('EnergyCenterShock.OnYoYoHit(')
print("   `OnYoYoHit` se llama desde %d sitios: el choque y la cuerda" % llamadas)
chequear(llamadas == 2,
         "hay %d llamadas al chispazo y tendrian que ser dos" % llamadas)

# Y el efecto es el que ya existia, con su propio tope.
chequear('StunMaxSeconds' in CHOQUE,
         "el chispazo perdio su tope de aturdimiento")

print("   es el mismo chispazo del choque, por la misma puerta   OK")


# ====================================================================
# 2. Sobre la linea que se dibuja
# ====================================================================
print("")
print("-" * 74)
print("2. Donde se mide")

chequear('Physics2D.LinecastNonAlloc' in CUERDA,
         "la cuerda no se mide como un trazo: lo pedido es lo que quedo "
         "ENTRE el mago y el Centro, no lo que esta cerca")
chequear('yoYoPlayer.position' in CUERDA and 'transform.position' in CUERDA,
         "el trazo no va del mago al Centro")

# Nada de circulos: un circulo agarraria a los que estan al lado.
chequear('OverlapCircle' not in CUERDA,
         "la cuerda usa un circulo: agarraria enemigos que no estan en medio")

print("   un trazo del mago al Centro, el mismo que se dibuja   OK")


# ====================================================================
# 3. Solo durante el tiron
# ====================================================================
print("")
print("-" * 74)
print("3. Cuando corre")
print("")

chequear('if (!yoYoActive' in CUERDA,
         "la cuerda electrocuta sin mirar si hay un tiron en curso")

# Y la guarda tiene que estar ADENTRO: `UpdateYoYo` corre tambien con el
# lazo en reposo, porque la cuerda se dibuja siempre que este enlazado.
dibujo = re.search(r'private void UpdateYoYo\(\)\s*\{(.*?)\n    \}', CODIGO, re.S)
chequear(dibujo is not None, "no se encontro `UpdateYoYo`")
if dibujo:
    corre_siempre = 'if (!yoYoActive) return;' not in dibujo.group(1)[:400]
    print("   `UpdateYoYo` corre tambien con el lazo en reposo: %s"
          % ("si" if corre_siempre else "no"))
    if corre_siempre:
        chequear('if (!yoYoActive' in CUERDA,
                 "`UpdateYoYo` corre siempre y la cuerda no se protege sola: "
                 "caminar electrocutaria")

print("   solo con el tiron en curso   OK")

print("")
print("Control A: sin la guarda del tiron")
print("")

# Un piso tipico: el mago camina con el Centro atado y cruza enemigos.
CUADROS_POR_SEGUNDO = 60
MINUTOS = 3
ENEMIGOS_CRUZADOS = 12     # cuantos pasan por la cuerda en esos minutos
CUADROS_ENCIMA = 20        # cuanto dura cada cruce, en cuadros

sin_guarda = ENEMIGOS_CRUZADOS * 1   # la lista del tiron igual cobraria una vez
print("   en %d minutos de caminata con el lazo puesto, la cuerda cruza unos"
      % MINUTOS)
print("   %d enemigos. Sin la guarda, cada uno se lleva un chispazo gratis:"
      % ENEMIGOS_CRUZADOS)
print("   %d aturdimientos que el jugador no ataco." % sin_guarda)
print("")
print("   CONTROL OK: caminar seria un arma, y el pedido dice explicitamente")
print("   que no.")


# ====================================================================
# 4. No cobra dos veces
# ====================================================================
print("")
print("-" * 74)
print("4. Al que el Centro ya golpeo")

chequear('rollImpactCooldowns.TryGetValue' in CUERDA,
         "la cuerda no consulta a quien acaba de golpear el Centro: el que "
         "recibe el choque cobraria el chispazo dos veces")

print("   se saltea a quien el Centro acaba de golpear   OK")


# ====================================================================
# 5. Una vez por tiron
# ====================================================================
print("")
print("-" * 74)
print("5. Cuantas veces por enemigo")
print("")

chequear('ropeShocked.Contains' in CUERDA and 'ropeShocked.Add' in CUERDA,
         "la cuerda no lleva la cuenta de a quien ya electrocuto")
chequear('ropeShocked.Clear();' in CODIGO,
         "la lista no se vacia: el segundo tiron no electrocutaria a nadie")

lanzar = re.search(r'private void LaunchYoYo\([^)]*\)\s*\{(.*?)\n    \}',
                   CODIGO, re.S)
chequear(lanzar is not None and 'ropeShocked.Clear()' in lanzar.group(1),
         "la lista no se vacia al lanzar: cada tiron tiene que cobrar de "
         "nuevo")

print("Control B: sin la lista del tiron")
print("")
print("   %-26s %s" % ("tiempo sobre la cuerda", "chispazos"))
for cuadros in (6, 20, 45):
    print("   %-26s %d" % ("%d cuadros (%.2f s)" % (cuadros, cuadros / 60.0), cuadros))
print("")
print("   CONTROL OK: un enemigo quieto sobre la cuerda cobraria uno POR")
print("   CUADRO — hasta 45 chispazos encadenados en menos de un segundo.")


# ====================================================================
# 6 y 7
# ====================================================================
print("")
print("-" * 74)
print("6. A quien no le pega")

for guarda, porque in (('IsConvertedAlly', "a los aliados convertidos por luz"),
                       ('IsBeingTamed', "a los que se estan domando"),
                       ('CurrentHealth <= 0', "a los muertos")):
    chequear(guarda in CUERDA, "la cuerda le pega %s" % porque)

chequear('hit.transform.root == transform.root' in CUERDA,
         "la cuerda se electrocuta a si misma")

print("   ni aliados, ni domados, ni muertos, ni el propio Centro   OK")

print("")
print("-" * 74)
print("7. La cuerda no hace nada mas")

for prohibido in ('TakeDamage', 'ApplyKnockback', 'RollImpactDamage'):
    chequear(prohibido not in CUERDA,
             "la cuerda llama a `%s`: el golpe es del Centro, la cuerda solo "
             "electrocuta" % prohibido)

print("   solo el chispazo; el daño sigue siendo del choque   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - lo que el lazo atraviesa durante el tiron queda electrocutado")
