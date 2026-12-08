# -*- coding: utf-8 -*-
"""Que textos del juego se quedan en espaniol con el idioma en ingles.

Junta TODO lo que el jugador puede llegar a leer:

  * los `Text` estaticos de `SampleScene.unity` (los rotulos de las ventanas:
    la tienda, el resumen de la partida, el HUD),
  * los literales que el codigo escribe en un `.text`,
  * y los que pasa a las fabricas de botones y carteles.

Los corre por un port de `GameLanguage.Translate` —diccionario, prefijos
dinamicos y el salvavidas de palabras— y lista lo que sigue sonando a
espaniol.

    python Tools/idioma_cobertura.py          lo que falta
    python Tools/idioma_cobertura.py --todo   tambien lo que ya esta
"""
import io
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')
SRC = os.path.join(RAIZ, 'Assets', 'Scripts')
ESCENA = os.path.join(RAIZ, 'Assets', 'Scenes', 'SampleScene.unity')


def read(ruta):
    return io.open(ruta, encoding='utf-8').read()


# ======================================================================
# El traductor, portado de GameLanguage.cs
# ======================================================================
LITERALES = ('"((?:[^"' + chr(92) + chr(92) + ']|' + chr(92) + chr(92) + '.)*)"')


def _desescapar(texto):
    return (texto.replace(chr(92) + 'n', chr(10))
            .replace(chr(92) + '"', '"')
            .replace(chr(92) + chr(92), chr(92)))


class Traductor(object):
    """`GameLanguage.Translate`, leido del codigo.

    Se construye con el TEXTO de `GameLanguage.cs` y no con su ruta, para
    poder comparar dos versiones: la de ahora contra la que haya en el git.
    """

    def __init__(self, fuente):
        self.fuente = fuente
        self.dicc = self._diccionario()
        self.prefijos = self._prefijos()
        self.sufijos = self._lista('TranslateDynamicSuffix(string value)',
                                   'return value;', 'value',
                                   'ReplaceIgnoreCase')
        inicio = ('private static string Salvage(string translated)'
                  if 'private static string Salvage(string translated)' in fuente
                  else '// Salvavidas')
        self.frases = self._lista(inicio, 'return translated;', 'translated',
                                  'ReplaceIgnoreCase')
        self.palabras = self._lista(inicio, 'return translated;', 'translated',
                                    'ReplaceWord')

    # ---- las tablas ----
    def _diccionario(self):
        """`BuildDictionary`: pares planos en `Add(map, "es", "en", ...)`, y el
        mapa es `OrdinalIgnoreCase`."""
        pares = {}

        for llamada in re.findall(r'Add\(map,(.*?)\);', self.fuente, re.S):
            planos = [_desescapar(x) for x in re.findall(LITERALES, llamada)]

            # Un numero impar desalinearia TODO el diccionario: mejor que
            # reviente a que mida cualquier cosa.
            assert len(planos) % 2 == 0, ('Add(map, ...) con %d literales'
                                          % len(planos))

            for i in range(0, len(planos), 2):
                pares[planos[i].lower()] = planos[i + 1]

        return pares

    def _prefijos(self):
        """En el orden de la tabla: `TranslateDynamic` devuelve el PRIMERO que
        calce, no el mas largo."""
        tabla = self.fuente[self.fuente.index('DynamicPrefixes = {'):]
        tabla = tabla[:tabla.index('};')]

        return [(_desescapar(a), _desescapar(b)) for a, b in
                re.findall(r'\{\s*' + LITERALES + r'\s*,\s*' + LITERALES
                           + r'\s*\}', tabla)]

    def _lista(self, desde, hasta, variable, funcion):
        cuerpo = self.fuente[self.fuente.index(desde):]
        cuerpo = cuerpo[:cuerpo.index(hasta)]

        return [(_desescapar(a), _desescapar(b)) for a, b in
                re.findall(funcion + r'\(' + variable + r',\s*' + LITERALES
                           + r',\s*' + LITERALES + r'\)', cuerpo)]

    # ---- el traductor ----
    @staticmethod
    def _reemplazar(texto, viejo, nuevo):
        """Espejo de `ReplaceIgnoreCase`."""
        return re.sub(re.escape(viejo), lambda m: nuevo, texto, flags=re.I)

    @staticmethod
    def _reemplazar_palabra(texto, viejo, nuevo):
        """Espejo de `ReplaceWord`: solo si no hay letra ni digito al lado."""
        return re.sub(r'(?<![0-9A-Za-z])' + re.escape(viejo)
                      + r'(?![0-9A-Za-z])', lambda m: nuevo, texto, flags=re.I)

    @staticmethod
    def preservar(fuente, traducido):
        """Espejo de `PreserveCapitalization`."""
        recortado = fuente.strip()

        if len(recortado) > 1 and recortado == recortado.upper():
            return traducido.upper()

        return traducido

    def dinamico(self, valor):
        """Espejo de `TranslateDynamic` + `TranslateDynamicSuffix`."""
        for es, en in self.prefijos:
            if valor.lower().startswith(es.lower()):
                salida = en + valor[len(es):]

                for a, b in self.sufijos:
                    salida = self._reemplazar(salida, a, b)

                return salida

        return valor

    def salvavidas(self, texto):
        for a, b in self.frases:
            texto = self._reemplazar(texto, a, b)
        for a, b in self.palabras:
            texto = self._reemplazar_palabra(texto, a, b)

        return texto

    def traducir(self, fuente, sin_arreglo=False):
        """Espejo de `GameLanguage.Translate`.

        `sin_arreglo=True` reproduce como estaba antes: el prefijo retornaba
        solo —asi que el salvavidas no corria sobre lo que dejo a medias— y el
        salvavidas devolvia el texto sin conservar mayusculas, asi que un
        rotulo en mayusculas salia mezclado ("RESPAWNEAR round 5").
        """
        if not fuente:
            return fuente

        clave = fuente.strip()

        if clave.lower() in self.dicc:
            return self.preservar(fuente, self.dicc[clave.lower()])

        if sin_arreglo:
            dinamico = self.dinamico(clave)
            if dinamico != clave:
                return self.preservar(fuente, dinamico)

            return self.salvavidas(clave)

        return self.preservar(fuente, self.salvavidas(self.dinamico(clave)))


IDIOMA = read(os.path.join(SRC, 'GameLanguage.cs'))
TRADUCTOR = Traductor(IDIOMA)


def traducir(fuente, sin_arreglo=False):
    return TRADUCTOR.traducir(fuente, sin_arreglo=sin_arreglo)


# ======================================================================
# Que suena a espaniol
# ======================================================================
#
# No alcanza con buscar tildes: "monedas", "daga" o "salir" no llevan ninguna.
# Se mira palabra por palabra contra una lista de marcas del idioma — y la
# lista se arma de lo que el juego de verdad escribe, no de un diccionario
# general.
MARCAS = set("""
abierta abierto abre abrir acerca acercate agarra agarrar al algo alguna
apunta aqui arriba atras aun ayuda bajo bien bloqueada bloqueado bola bolas
boton buscar cada caja cajas cae caer camina caminar cambia cambiar cantidad
carga casa centro centros cerca cerrar cifras clave cofre cofres comienza
como compra comprar con congelado contra corre correr costo criticos cual
cuando cuesta curar daga damos dano danio darle de deja dejar del derrota
desbloquea desbloquear descansa despues destruye dificultad dinero dio
disparar distancia dobla doble donde dos duerme ekis elegir eliminados
ellos empezar empieza en encontradas enemiga enemigo enemigos energia entra
entrar es esa ese eso esta estan este esto fiesta flecha flechas fuera
ganar gato goblins golpe golpes gracias grande guardar hab hablar hacer
hacia hasta hay hielo huecos huevo huevos intenta intento ir izquierda
jugador jugar juntar la las le lento levanta libro listo llave llegar
llenar lleva llevar lo los luz maldicion mas mata matar mejor mejora
mejorar mejoras menos meta mide mientras monedas moneda mover muerte muere
mundo nada nadie necesitas nivel niveles no nueva nuevo nunca objetivo
objetivos otra otro para partida pasa paso pedazo pedazos pega pegar
perdiste pierde piso pisos poco poder por porque precio primera primero
proxima pronto puede puedes puerta puertas queda quedan quieres quita
quitar recoge recoger recompensa reloj rondas ronda rota roto salir salta
saltar se seguir segundos sigue siguiente sin sobrevivido sola solo son
sube subir suelo suerte suma tambien te tenes tenes tiempo tienda tiene
tienes tira tirar toca tocar toda todas todo todos torre trampa trampas
tras tu turno un una unico usa usar vacia vacio vamos velocidad ven vence
vencer venciste ver verde veces vez vida viene vuelve y ya zona
""".split())

# Palabras que se escriben igual en los dos idiomas: no son marca de nada.
# "goblins" es el caso que importa: estaba dando por sin traducir rotulos que
# SI estaban traducidos ("Goblins killed:").
NEUTRAS = set("""
no la el a ya se de en es un una y por con lo los las le te tu su
goblins meta fiesta normal
""".split())

MARCAS -= NEUTRAS


def sin_tildes(palabra):
    tabla = {u'á': 'a', u'é': 'e', u'í': 'i', u'ó': 'o', u'ú': 'u',
             u'ü': 'u', u'ñ': 'n', u'Á': 'a', u'É': 'e', u'Í': 'i',
             u'Ó': 'o', u'Ú': 'u', u'Ñ': 'n'}

    return ''.join(tabla.get(c, c) for c in palabra).lower()


def suena_espaniol(texto):
    """Las palabras en espaniol que quedaron."""
    quedan = []

    for palabra in re.findall(r"[0-9A-Za-zÁÉÍÓÚÜÑáéíóúüñ']+", texto):
        plano = sin_tildes(palabra).strip("'")
        if len(plano) < 2:
            continue
        if plano in MARCAS:
            quedan.append(palabra)

    return quedan


# ======================================================================
# De donde salen los textos
# ======================================================================
def textos_de_la_escena():
    """Los `m_Text` de los `Text` de la escena, desarmando el YAML."""
    salida = []

    for linea in re.findall(r'^\s*m_Text: (.*)$', read(ESCENA), re.M):
        valor = linea.strip()

        if valor.startswith('"') and valor.endswith('"') and len(valor) > 1:
            valor = valor[1:-1]
            valor = re.sub(r'\\x([0-9A-Fa-f]{2})',
                           lambda m: chr(int(m.group(1), 16)), valor)
            valor = re.sub(r'\\U([0-9A-Fa-f]{8})',
                           lambda m: chr(int(m.group(1), 16)), valor)
        elif valor.startswith("'"):
            valor = valor.strip("'")

        valor = valor.strip()
        if valor:
            salida.append(('escena', valor))

    return salida


# Lo que el codigo escribe. Se parte el archivo en SENTENCIAS y se mira la
# que escribe un `.text` entera, no la linea: asi entran los ternarios y los
# interpolados —`$"RESPAWNEAR RONDA {n}"`— que son justo los que no pueden
# tener entrada de diccionario y necesitan prefijo.
DESTINOS = (
    r'\.text\s*=',
    r'(?:Label|Banner|Button|Say|Show|Prompt|Title|Line|Pill|Caption)\s*\(',
    # Los objetivos no pasan por un `.text`: se le dan por nombre al panel,
    # que los arma. Ahi vivian los del tutorial que seguian en espaniol.
    r'(?:BeginTutorialObjectives|LineRaw|AddObjective|SetObjective)\s*\(',
)

# Lo que NO es para el jugador: mensajes de consola, atributos del editor y
# los nombres internos que usa el codigo como clave (la fuente de un dano,
# por ejemplo) — traducir esos romperia comparaciones.
IGNORAR = (
    r'Debug\.(?:Log|LogWarning|LogError)',
    r'\[(?:Header|Tooltip|SerializeField|Range)',
    r'nameof',
    r'(?:SourceName|sourceName|CauseName|cause|Key|key|name)\s*[=:]\s*"',
    r'GameObject\s*\(',
    r'\.name\s*=',
    r'(?:Find|GetComponent|AddComponent)\s*[(<]',
)

LITERAL = ('[$]?"((?:[^"' + chr(92) + chr(92) + ']|'
           + chr(92) + chr(92) + '.)*)"')


def textos_del_codigo():
    salida = []

    for nombre in sorted(os.listdir(SRC)):
        if not nombre.endswith('.cs') or nombre == 'GameLanguage.cs':
            continue

        cuerpo = read(os.path.join(SRC, nombre))
        cuerpo = chr(10).join(l for l in cuerpo.splitlines()
                              if not l.strip().startswith(('///', '//')))

        for sentencia in cuerpo.split(';'):
            if not any(re.search(d, sentencia) for d in DESTINOS):
                continue
            if any(re.search(i, sentencia) for i in IGNORAR):
                continue

            # ====================== SE ARMA LA SENTENCIA ======================
            #
            # El juego casi nunca muestra un literal pelado: lo concatena.
            # `"Resultado: " + n + "/3 cifras"` llega al traductor como una
            # sola cadena, y ahi SI calza el prefijo "Resultado: ". Juzgar los
            # pedazos por separado daba por faltante lo que ya estaba.
            #
            # Un ternario es la excepcion: sus dos ramas son textos distintos
            # y no van pegados, asi que se corta por `?` y `:`. Pero el corte
            # va sobre la sentencia ENMASCARADA —los literales cambiados por
            # una marca— porque si no, un dos puntos adentro del texto
            # ("Resultado: ") partiria el literal al medio y se perderia.
            piezas = [_desescapar(x) for x in re.findall(LITERAL, sentencia)]
            if not piezas:
                continue

            mascara = re.sub(LITERAL, lambda m: chr(0), sentencia)

            # Se recorren las marcas en orden y se corta donde haya un `?` o
            # un `:` entre dos de ellas.
            # SOLO `+` PEGA. Entre dos literales puede haber un `+` (se
            # concatenan y el jugador los lee juntos), una coma (son dos
            # argumentos distintos: los siete objetivos del tutorial se pasan
            # asi) o un `?`/`:` (las dos ramas de un ternario, que nunca se
            # muestran juntas). Solo el primero arma una frase — y el `+`
            # tiene que ser el unico signo: en `cond ? "A" : Nombre + "B"` el
            # `+` esta del otro lado del `:` y no pega nada con "A".
            grupos = []
            actual = []
            partes = mascara.split(chr(0))
            for i, pieza in enumerate(piezas):
                separador = partes[i]
                corta = any(ch in separador for ch in ',?:;')
                if actual and (corta or '+' not in separador):
                    grupos.append(actual)
                    actual = []
                actual.append(pieza)
            if actual:
                grupos.append(actual)

            for grupo in grupos:
                # El hueco entre pedazos es un numero: es lo que el juego mete
                # ahi (una cuenta, un porcentaje, un nivel).
                armada = '7'.join(grupo)

                # SOLO la armada. Un pedazo que de verdad se muestre solo ya
                # aparece como su propia sentencia en otro lado; juzgarlo
                # aparte aca seria inventarle una pantalla que no existe.
                if armada.strip():
                    salida.append((nombre, armada))

    return salida


# ======================================================================
# El informe
# ======================================================================
def interesante(texto):
    """Descarta lo que no es prosa: numeros, emoji, marcadores."""
    if len(texto) < 3:
        return False
    if texto in ('New Text', 'Text'):
        return False
    if re.match(r'^[\d\s:.,%+\-/x]+$', texto):
        return False
    if not re.search(r'[A-Za-zÁÉÍÓÚÜÑáéíóúüñ]{2,}', texto):
        return False

    return True


def main():
    todo = '--todo' in sys.argv

    fuentes = textos_de_la_escena() + textos_del_codigo()

    vistos = {}
    for origen, texto in fuentes:
        if not interesante(texto):
            continue
        vistos.setdefault(texto, set()).add(origen)

    faltan = []
    cubiertos = 0

    for texto in sorted(vistos):
        # ====================== UN FRAGMENTO SE JUZGA ARMADO ======================
        #
        # `"La torre vuelve en "` suelto no calza con nada, pero el juego
        # nunca lo muestra suelto: le pega los segundos. Y con el numero
        # pegado SI calza el prefijo. Juzgarlo pelado daba falsos positivos.
        formas = [texto]
        if texto != texto.rstrip() or texto.rstrip().endswith((':', '·')):
            formas.append(texto + '7')

        # Y al reves: uno que empieza con espacio es la COLA de una frase, y
        # `Translate` recorta antes de buscar — asi que suelto nunca calza su
        # entrada. Se le pone algo delante, que es como lo ve el juego.
        if texto != texto.lstrip():
            formas.append('7' + texto)

        traducido = traducir(formas[-1])
        restos = suena_espaniol(traducido)

        for forma in formas:
            otro = traducir(forma)
            if not suena_espaniol(otro):
                traducido, restos = otro, []
                break

        if not restos:
            cubiertos += 1
            if todo:
                print('   ok   %-52s -> %s' % (texto[:52], traducido[:52]))
            continue

        faltan.append((texto, traducido, restos, sorted(vistos[texto])))

    print('')
    print('TEXTOS UNICOS: %d    traducidos: %d    quedan en espaniol: %d  (%.0f%%)'
          % (len(vistos), cubiertos, len(faltan),
             100.0 * cubiertos / max(1, len(vistos))))
    print('')

    por_origen = {}
    for texto, traducido, restos, origenes in faltan:
        por_origen.setdefault(origenes[0], []).append((texto, restos))

    for origen in sorted(por_origen, key=lambda o: -len(por_origen[o])):
        print('--- %s (%d) ---' % (origen, len(por_origen[origen])))
        for texto, restos in sorted(por_origen[origen]):
            print('    %-58s  [%s]' % (texto[:58].replace(chr(10), ' | '),
                                       ', '.join(restos[:4])))
        print('')


if __name__ == '__main__':
    main()
