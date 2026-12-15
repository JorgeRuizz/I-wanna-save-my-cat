# -*- coding: utf-8 -*-
"""
Los tres sonidos nuevos del arco: impacto en carne, impacto en madera y el
tiron del arco.

EL PEDIDO

  "1.- Efecto de sonido al impactar flecha con enemigos, anteriormente es un
  sonido muy seco generado por claude tambien -
  freesound_community-062709_arrow_hits_targetwav-39975.mp3
   2.- Arrow hit in wood para cuando se disparan hacia cajas, este efecto es
  de arrow golpeando madera - dennish18-arrow-wood-impact-146418.mp3
   3.- Arco siendo cargado hasta el tope - u_2c8g87fmmx-bow-sound-596323.mp3
  (usa efecto de reproducir en velocidad rapida si player mejora su velocidad
  de carga), este efecto dura 1 segundo solamente, el resto del mp3 es la
  flecha impactada pero para eso usamos otro efecto en otra parte del codigo,
  deberas recortar el 1er segundo y ajustar a la velocidad de carga maxima
  del player y si player interrumpe la carga y lanza flecha, tambien el
  efecto de sonido pues es solo de carga del arco hasta su maxima potencia."

QUE SE REVISA

  1. Que los tres clips existan en `Resources`, con su `.meta`.
  2. Que el impacto en carne sea UN solo flechazo y empiece en seguida.
  3. Que el impacto en madera empiece en seguida: la grabacion original trae
     el vuelo de la flecha antes del golpe.
  4. Que el clip del arco sea solo el tiron, sin el impacto que viene detras.
  5. Que el tiron termine EXACTAMENTE con la carga, con el arco sin mejoras y
     con el arco mejorado hasta el piso.
  6. Que una flecha suene distinto segun pegue en carne o en madera.
  7. Que el sonido del arco se corte si la carga se interrumpe.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Las grabaciones sin recortar, tal como vinieron.
  B. El tiron a velocidad fija, sin seguir la carga.
  C. No cortar el tiron cuando el jugador suelta antes de tiempo.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
RAIZ = os.path.dirname(AQUI)
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')
RES = os.path.join(RAIZ, 'Assets', 'Resources')
CRUDO = os.path.join(RAIZ, 'Assets', 'audio')

sys.path.insert(0, AQUI)
from mp3_envelope import ficha, golpes, tramos


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


def numero(texto, patron, nombre):
    m = re.search(patron, texto)
    if m is None:
        print("FALLA: no se pudo leer %s del codigo" % nombre)
        sys.exit(1)
    return float(m.group(1))


GOLPE = leer('HitSound.cs')
ARCO = leer('BowDrawSound.cs')
ATAQUE = leer('PlayerAttack.cs')
FLECHA = leer('Arrow.cs')
TIENDA = leer('Shop.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


# ====================================================================
# Los archivos
# ====================================================================
CARNE = os.path.join(RES, 'arrow-hit-enemy.mp3')
MADERA = os.path.join(RES, 'arrow-hit-wood.mp3')
TIRON = os.path.join(RES, 'bow-draw.mp3')

ORIG_CARNE = os.path.join(
    CRUDO, 'freesound_community-062709_arrow_hits_targetwav-39975.mp3')
ORIG_MADERA = os.path.join(CRUDO, 'dennish18-arrow-wood-impact-146418.mp3')
ORIG_TIRON = os.path.join(CRUDO, 'u_2c8g87fmmx-bow-sound-596323.mp3')

print("=" * 74)
print("Los sonidos del arco")
print("=" * 74)
print("")

for ruta in (CARNE, MADERA, TIRON, ORIG_CARNE, ORIG_MADERA, ORIG_TIRON):
    if not os.path.exists(ruta):
        print("FALLA: falta %s" % ruta)
        sys.exit(1)

for ruta in (CARNE, MADERA, TIRON):
    chequear(os.path.exists(ruta + '.meta'),
             "%s no tiene .meta: Unity lo importaria con un guid nuevo cada "
             "vez" % os.path.basename(ruta))

print("   %-22s %8s %9s %8s" % ("clip", "dura", "muestreo", "canales"))
for ruta in (CARNE, MADERA, TIRON):
    f = ficha(ruta)
    print("   %-22s %6.3f s %7d Hz %8d"
          % (os.path.basename(ruta), f['duracion'], f['muestreo'], f['canales']))


# ====================================================================
# 1. El impacto en carne: un solo flechazo
# ====================================================================
print("")
print("-" * 74)
print("1. El impacto en enemigos")
print("")

golpes_carne = golpes(CARNE)
golpes_orig = golpes(ORIG_CARNE)

print("   la grabacion original dura %.2f s y trae %d flechazos:"
      % (ficha(ORIG_CARNE)['duracion'], len(golpes_orig)))
for a, b in golpes_orig:
    print("      %5.2f s a %5.2f s" % (a, b))

print("   el recorte dura %.3f s y trae %d:"
      % (ficha(CARNE)['duracion'], len(golpes_carne)))
for a, b in golpes_carne:
    print("      %5.3f s a %5.3f s" % (a, b))

chequear(len(golpes_carne) == 1,
         "el clip de carne trae %d flechazos y tiene que traer uno"
         % len(golpes_carne))

# SIN RETRASO. Un impacto que suena una decima despues del impacto deja de
# leerse como el impacto.
RETRASO_MAXIMO = 0.06
if golpes_carne:
    chequear(golpes_carne[0][0] <= RETRASO_MAXIMO,
             "el flechazo empieza a los %.0f ms del clip y el tope es %.0f"
             % (golpes_carne[0][0] * 1000, RETRASO_MAXIMO * 1000))

# Y CORTO. Con el arco disparando seguido, un clip largo se amontona consigo
# mismo: diez flechas serian diez colas sonando a la vez.
LARGO_MAXIMO = 0.7
chequear(ficha(CARNE)['duracion'] <= LARGO_MAXIMO,
         "el clip de carne dura %.2f s; con tiro rapido se amontona"
         % ficha(CARNE)['duracion'])

print("")
print("   un flechazo, empieza a los %.0f ms, dura %.0f ms   OK"
      % (golpes_carne[0][0] * 1000, ficha(CARNE)['duracion'] * 1000))


# ====================================================================
# 2. El impacto en madera
# ====================================================================
print("")
print("-" * 74)
print("2. El impacto en cajas")
print("")

golpes_madera = golpes(MADERA)
golpes_madera_orig = golpes(ORIG_MADERA)

print("   la grabacion original trae el vuelo de la flecha y despues el golpe:")
for a, b in golpes_madera_orig:
    print("      %5.3f s a %5.3f s" % (a, b))

# El golpe es el tramo mas fuerte, que en la original es el segundo.
inicio_orig = golpes_madera_orig[-1][0] if golpes_madera_orig else 0.0
inicio = golpes_madera[0][0] if golpes_madera else 0.0

print("   el golpe empezaba a los %.0f ms y ahora empieza a los %.0f"
      % (inicio_orig * 1000, inicio * 1000))

chequear(inicio <= RETRASO_MAXIMO,
         "el golpe en madera empieza a los %.0f ms del clip y el tope es %.0f"
         % (inicio * 1000, RETRASO_MAXIMO * 1000))
chequear(ficha(MADERA)['duracion'] <= LARGO_MAXIMO,
         "el clip de madera dura %.2f s" % ficha(MADERA)['duracion'])

print("   empieza a los %.0f ms, dura %.0f ms   OK"
      % (inicio * 1000, ficha(MADERA)['duracion'] * 1000))


# ====================================================================
# 3. El tiron del arco, sin el impacto de atras
# ====================================================================
print("")
print("-" * 74)
print("3. El clip del arco")
print("")

tramos_orig = tramos(ORIG_TIRON)
tramos_tiron = tramos(TIRON)

print("   la grabacion original dura %.2f s y trae %d sonidos separados por "
      "silencio:" % (ficha(ORIG_TIRON)['duracion'], len(tramos_orig)))
for a, b in tramos_orig:
    print("      %5.2f s a %5.2f s" % (a, b))
print("   el recorte trae %d:" % len(tramos_tiron))
for a, b in tramos_tiron:
    print("      %5.3f s a %5.3f s" % (a, b))

chequear(len(tramos_orig) >= 2,
         "la grabacion original ya traia un solo sonido: habria que revisar "
         "de donde salio la idea de recortarla")
chequear(len(tramos_tiron) == 1,
         "el clip del arco trae %d sonidos y tiene que traer solo el tiron"
         % len(tramos_tiron))

LARGO_TIRON = ficha(TIRON)['duracion']
print("")
print("   solo el tiron, %.3f s   OK" % LARGO_TIRON)


# ====================================================================
# 4. El tiron termina con la carga
# ====================================================================
print("")
print("-" * 74)
print("4. El tono, contra la velocidad de carga")
print("")

CARGA_BASE = numero(ATAQUE, r'maxChargeTime = ([\d.]+)f', 'el tiempo de carga')
PISO = numero(ATAQUE, r'maxChargeTime = Mathf.Max\(([\d.]+)f',
              'el piso del tiempo de carga')
PASO = numero(TIENDA, r'chargeSpeedIncrease = ([\d.]+)f',
              'lo que resta cada compra')
TOPE_TONO = numero(ARCO, r'MaxPitch = ([\d.]+)f', 'el tope del tono')

print("   carga sin mejoras: %.2f s" % CARGA_BASE)
print("   cada compra resta: %.2f s     piso: %.2f s" % (PASO, PISO))
print("   el clip dura:      %.3f s" % LARGO_TIRON)
print("")
print("   %-8s %-8s %-8s %-10s %-10s" % ("carga", "tono", "entra en",
                                         "se oye", "del tiron"))


def plan(carga):
    """La misma cuenta que hace `BowDrawSound.Begin`."""
    seconds = max(0.05, carga)
    tono = min(max(LARGO_TIRON / seconds, 1.0), TOPE_TONO)
    entra = max(0.0, LARGO_TIRON - seconds * tono)
    suena = (LARGO_TIRON - entra) / tono
    return tono, entra, suena


cargas = []
c = CARGA_BASE
while c > PISO - 1e-6:
    cargas.append(round(c, 2))
    c -= PASO

for carga in cargas:
    tono, entra, suena = plan(carga)
    print("   %6.2f s %7.2fx %7.3f s %8.3f s %8.0f%%"
          % (carga, tono, entra, suena, 100.0 * (LARGO_TIRON - entra) / LARGO_TIRON))

    chequear(abs(suena - carga) < 0.002,
             "con la carga en %.2f s el tiron suena %.3f s: no termina con "
             "ella" % (carga, suena))
    chequear(tono <= TOPE_TONO + 1e-6,
             "con la carga en %.2f s haria falta un tono de %.2f y Unity "
             "corta en %.1f" % (carga, tono, TOPE_TONO))

print("")
print("   el tiron termina con la carga en los %d escalones   OK" % len(cargas))

# Y SUENA MAS RAPIDO CUANTO MAS RAPIDO CARGA, que es lo que se pidio.
tono_lento = plan(cargas[0])[0]
tono_rapido = plan(cargas[-1])[0]
chequear(tono_rapido > tono_lento,
         "el arco mejorado no suena mas rapido que el de fabrica")
print("   y el tono sube de %.2fx a %.2fx con el arco mejorado   OK"
      % (tono_lento, tono_rapido))


# ====================================================================
# Control A: las grabaciones sin recortar
# ====================================================================
print("")
print("-" * 74)
print("Control A: usar las grabaciones tal como vinieron")
print("")

problemas = []
if len(golpes_orig) > 1:
    problemas.append("la de carne dispara %d flechazos de una" % len(golpes_orig))
if inicio_orig > RETRASO_MAXIMO:
    problemas.append("la de madera suena %.0f ms despues del impacto"
                     % (inicio_orig * 1000))
if len(tramos_orig) > 1:
    problemas.append("la del arco mete el impacto de la flecha al final")

for p in problemas:
    print("   - %s" % p)

if len(problemas) < 3:
    fallos.append("EL CONTROL A NO FALLO: las grabaciones crudas servian tal "
                  "cual en %d de los 3 casos" % (3 - len(problemas)))
else:
    print("")
    print("   CONTROL OK: los tres archivos crudos fallan, cada uno a su modo")


# ====================================================================
# Control B: el tiron a velocidad fija
# ====================================================================
print("")
print("-" * 74)
print("Control B: el tiron siempre a la misma velocidad")
print("")
print("   %-8s %-12s %s" % ("carga", "se oye", "sobra"))

peor = 0.0
for carga in cargas:
    sobra = LARGO_TIRON - carga
    peor = max(peor, sobra)
    print("   %6.2f s %10.3f s %+9.3f s" % (carga, LARGO_TIRON, sobra))

if peor <= 0.05:
    fallos.append("EL CONTROL B NO FALLO: a velocidad fija el tiron ya "
                  "terminaba con la carga")
else:
    print("")
    print("   CONTROL OK: con el arco al tope de mejoras el tiron seguiria")
    print("   sonando %.0f ms despues de que la flecha salio — el oido" % (peor * 1000))
    print("   aprenderia que el tiron no dice cuando esta listo.")


# ====================================================================
# Control C: no cortar al soltar antes de tiempo
# ====================================================================
print("")
print("-" * 74)
print("Control C: dejar que el tiron termine aunque se dispare antes")
print("")

print("   %-10s %-12s %s" % ("se suelta a", "ya sono", "seguiria sonando"))
peor_cola = 0.0
for fraccion in (0.2, 0.4, 0.6, 0.8):
    tono, entra, suena = plan(CARGA_BASE)
    oido = CARGA_BASE * fraccion
    cola = suena - oido
    peor_cola = max(peor_cola, cola)
    print("   %7.0f%% %10.3f s %13.3f s" % (fraccion * 100, oido, cola))

if peor_cola <= 0.05:
    fallos.append("EL CONTROL C NO FALLO: soltar antes de tiempo no dejaba "
                  "cola de sonido")
else:
    print("")
    print("   CONTROL OK: un tiro a media carga dejaria hasta %.0f ms de arco"
          % (peor_cola * 1000))
    print("   tensandose despues de que la flecha ya salio volando.")


# ====================================================================
# 5. El cableado
# ====================================================================
print("")
print("-" * 74)
print("5. Como queda cableado")

# Una flecha suena segun lo que golpea, y lo decide un solo lado.
chequear('HitSound.PlayArrowHit(impactStrength, health.gameObject)' in FLECHA,
         "la flecha no le dice a `HitSound` que fue lo que golpeo")
chequear('private static bool SurfaceOf(GameObject target)' in GOLPE,
         "nadie decide de que esta hecho el blanco")

for madera in ('BreakableCrate', 'Bookshelf', 'Barricade'):
    chequear('GetComponent<%s>()' % madera in GOLPE,
             "`%s` es de madera y `SurfaceOf` no lo mira" % madera)

chequear('arrow-hit-enemy' in GOLPE and 'arrow-hit-wood' in GOLPE,
         "`HitSound` no carga los dos clips nuevos")

# El clip seco de antes ya no lo carga nadie.
chequear('Resources.Load<AudioClip>("arrow-hit")' not in GOLPE,
         "todavia se carga el clip seco viejo")

# El arco se sigue por cuadro, no con un Stop en cada salida.
chequear('BowDrawSound.Follow(' in ATAQUE,
         "`PlayerAttack` no le cuenta al sonido como va la carga")
chequear('private void LateUpdate()' in ATAQUE,
         "la llamada no esta en LateUpdate: las salidas tempranas de Update "
         "se la saltarian")
chequear('chargeTimer > lastChargeTimer' in ATAQUE,
         "el sonido mira la bandera y no el reloj: con un porton que se va "
         "de Update sin cancelar, el arco se oiria tensandose solo")

# Y se puede parar: `PlayOneShot` no se para.
chequear('speaker.Play()' in ARCO and 'source.Stop()' in ARCO,
         "el tiron no se puede cortar")
chequear('.PlayOneShot(' not in ARCO,
         "el tiron usa PlayOneShot, que no se puede parar a mitad de camino")

print("   la flecha avisa que golpeo, `HitSound` elige el clip y el arco")
print("   sigue a la carga por cuadro   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - carne y madera suenan distinto, y el arco termina de")
print("tensarse justo cuando la flecha esta lista")
