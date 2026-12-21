# -*- coding: utf-8 -*-
"""
El Game Over vacio al morir con el Espejo roto.

EL PEDIDO

  "Corrige el Game Over vacio al morir con Espejo roto activo. Actualmente se
  ve el marco del menu, pero faltan el resumen y los botones, y el jugador
  tiene que cerrar el juego. (...) Comprueba si GameplayHudHider deja hijos
  ocultos al mover el panel o si un CanvasGroup o un overlay impide verlo o
  recibir clics. En movil, revisa tambien el contenedor tactil que arma
  MenuPanelUI. Corrige la causa en el menu de derrota existente y conserva el
  efecto de Espejo roto."

LA CAUSA

  El menu se MUDA a un Canvas en Overlay para escaparle al post-proceso del
  cristal (`MenuScreenLayout`). La mudanza pasaba con el panel YA PRENDIDO: se
  prendia en el Canvas del juego y recien despues se reparentaba. Un panel de
  uGUI se arma contra el Canvas que lo dibuja —sus graficos se registran ahi, y
  en movil la mascara del contenedor tactil se mide contra ese Canvas—, asi que
  mudarlo prendido lo dejaba con el marco dibujado y el contenido medido para
  otro lado.

  El arreglo invierte el orden: se muda APAGADO y se prende despues.

QUE SE REVISA

  1. El orden en los tres sitios que prenden o apagan el panel.
  2. Que cada sitio tenga su aviso: ninguno que lo toque sin avisar.
  3. Que, ya mudado, el panel se siga encontrando (media interfaz lo busca
     adentro del Canvas del juego).
  4. Que al abrirlo se rehaga el cuerpo de verdad, y no solo el scroll.
  5. Que la mudanza en caliente —el espejo que se rompe con el menu abierto—
     tambien reacomode.
  6. Que nada tape al menu ni le coma los clics: ni un Canvas por encima, ni
     los controles tactiles, ni un CanvasGroup sin devolver.
  7. Que el efecto del cristal siga encendido con el menu abierto.

LOS CONTROLES, QUE TIENEN QUE FALLAR

  A. Prender primero y mudar despues (el orden viejo).
  B. Mudarlo en caliente —el espejo que se rompe con el menu abierto— sin
     avisarle a quien lo acomoda.
  C. `RefreshForOpen` sin invalidar la firma del layout.
  D. `UiFind` sin la salida para el panel mudado.

  NO hay control para "devolverlo antes de apagarlo": se probo y NO falla, y
  vale la pena dejarlo escrito. El panel se vuelve a armar en la proxima
  apertura de todos modos, asi que el orden del cierre no cambia nada. El
  emparejamiento `SetActive(false)` + `RestoreAfterClose` se exige igual, pero
  por simetria y para que no quede un sitio sin avisar, no porque desacomode.
"""
import io
import os
import re
import sys

AQUI = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(os.path.dirname(AQUI), 'Assets', 'Scripts')


def leer(nombre):
    return io.open(os.path.join(SRC, nombre), encoding='utf-8').read()


TIENDA = leer('Shop.cs')
LAYOUT = leer('MenuScreenLayout.cs')
PANEL = leer('MenuPanelUI.cs')
ESCONDITE = leer('GameplayHudHider.cs')
BUSCAR = leer('UiFind.cs')
CANVAS = leer('TopmostCanvas.cs')
ESPEJO = leer('MirrorShatterEffect.cs')
TACTIL = leer('MobileTouchHud.cs')

fallos = []


def chequear(ok, msg):
    if not ok:
        fallos.append(msg)


def sin_comentarios(texto):
    texto = re.sub(r'/\*.*?\*/', '', texto, flags=re.S)
    return re.sub(r'//[^\n]*', '', texto)


CODIGO_TIENDA = sin_comentarios(TIENDA)

print("=" * 74)
print("El Game Over vacio con el Espejo roto")
print("=" * 74)


# ====================================================================
# 1. El orden, cuadro por cuadro
# ====================================================================
print("")
print("-" * 74)
print("1. El orden: se muda apagado y se prende despues")


class Panel(object):
    """Un panel de interfaz, con las dos reglas que importan aca:

    1. Se ARMA contra el Canvas del que cuelga cuando se PRENDE.
    2. Mudarlo PRENDIDO lo deja desarmado, porque sus graficos ya estaban
       registrados en el otro Canvas y su contenedor tactil medido contra el.
       Solo lo recupera quien le avise que se reacomode."""

    def __init__(self):
        self.canvas = 'Canvas'          # el del juego
        self.active = False
        self.built_for = None           # contra que Canvas quedo armado

    def set_active(self, value):
        if value and not self.active:
            self.built_for = self.canvas
        self.active = value

    def reparent(self, canvas, refresh=True):
        mudado_prendido = self.active and canvas != self.canvas
        self.canvas = canvas

        if not mudado_prendido:
            return

        # Mudado en caliente: queda desarmado hasta que alguien lo reacomode.
        self.built_for = self.canvas if refresh else None

    @property
    def roto(self):
        """El sintoma: visible, pero armado para otro Canvas."""
        return self.active and self.built_for != self.canvas


def abrir(panel, orden_viejo=False):
    """`Shop.Open`, en los dos ordenes."""
    if orden_viejo:
        # CONTROL A: prender primero y mudar despues, que es como estaba.
        panel.set_active(True)
        panel.reparent('CanvasMenuSobreCristal', refresh=False)
    else:
        panel.reparent('CanvasMenuSobreCristal')
        panel.set_active(True)


def cerrar(panel):
    """`Shop.CloseAll`: se apaga y recien ahi se devuelve."""
    panel.set_active(False)
    panel.reparent('Canvas')


def romper_espejo(panel, avisa=True):
    """El otro camino: el espejo se rompe con el menu YA abierto, asi que la
    mudanza pasa con el panel visible (ver `MenuScreenLayout.Reparent`)."""
    panel.reparent('CanvasMenuSobreCristal', refresh=avisa)


bueno = Panel()
abrir(bueno)
print("   orden nuevo:  canvas=%s armado_para=%s  roto=%s"
      % (bueno.canvas, bueno.built_for, bueno.roto))
chequear(not bueno.roto,
         "con el orden nuevo el panel queda armado para otro Canvas")

malo = Panel()
abrir(malo, orden_viejo=True)
print("   CONTROL A:    canvas=%s armado_para=%s  roto=%s  -> tiene que fallar"
      % (malo.canvas, malo.built_for, malo.roto))
chequear(malo.roto,
         "CONTROL A NO FALLO: prender antes de mudar tendria que dejar el "
         "panel armado para el Canvas equivocado")

# Y el ciclo entero: abrir, cerrar, volver a abrir.
ciclo = Panel()
for _ in range(3):
    abrir(ciclo)
    cerrar(ciclo)
abrir(ciclo)
print("   tres ciclos:  canvas=%s armado_para=%s  roto=%s"
      % (ciclo.canvas, ciclo.built_for, ciclo.roto))
chequear(not ciclo.roto, "despues de abrir y cerrar varias veces se desacomoda")

# El otro camino: el espejo se rompe con el menu ya abierto. Ahi la mudanza
# pasa SI O SI en caliente, y lo unico que lo salva es el aviso.
caliente = Panel()
caliente.set_active(True)
romper_espejo(caliente)
print("   espejo roto en caliente, con aviso:    roto=%s" % caliente.roto)
chequear(not caliente.roto,
         "el espejo que se rompe con el menu abierto lo deja desacomodado")

malo2 = Panel()
malo2.set_active(True)
romper_espejo(malo2, avisa=False)
print("   CONTROL B (sin aviso):                 roto=%s  -> tiene que fallar"
      % malo2.roto)
chequear(malo2.roto,
         "CONTROL B NO FALLO: mudarlo en caliente sin avisarle a quien lo "
         "acomoda tendria que dejarlo desarmado")

# Y la forma, en el codigo: el aviso va ANTES del SetActive(true) y DESPUES
# del SetActive(false).
abre = CODIGO_TIENDA.find('MenuScreenLayout.PrepareToOpen(menuPanel);')
prende = CODIGO_TIENDA.find('menuPanel.SetActive(true);')
chequear(abre != -1, "`Shop.Open` no avisa antes de abrir")
chequear(abre != -1 and prende != -1 and abre < prende,
         "el aviso de apertura queda DESPUES del SetActive(true): el panel se "
         "armaria contra el Canvas viejo, que es el bug que se vino a "
         "arreglar")

for bloque in re.findall(r'menuPanel\.SetActive\(false\);\s*\n\s*([^\n]*)',
                         CODIGO_TIENDA):
    chequear('RestoreAfterClose' in bloque,
             "hay un `menuPanel.SetActive(false)` sin su `RestoreAfterClose` "
             "justo despues: %s" % bloque.strip()[:50])

print("   el aviso va antes de prender y despues de apagar   OK")


# ====================================================================
# 2. Ningun sitio lo toca sin avisar
# ====================================================================
print("")
print("-" * 74)
print("2. Todos los sitios avisan")

prendidos = CODIGO_TIENDA.count('menuPanel.SetActive(true)')
apagados = CODIGO_TIENDA.count('menuPanel.SetActive(false)')
prepara = CODIGO_TIENDA.count('MenuScreenLayout.PrepareToOpen(')
restaura = CODIGO_TIENDA.count('MenuScreenLayout.RestoreAfterClose(')

print("   prende %d vez(ces) y avisa %d;  apaga %d y avisa %d"
      % (prendidos, prepara, apagados, restaura))

chequear(prepara >= prendidos,
         "hay %d `SetActive(true)` y solo %d avisos de apertura"
         % (prendidos, prepara))
chequear(restaura >= apagados,
         "hay %d `SetActive(false)` y solo %d avisos de cierre"
         % (apagados, restaura))

# El mismo trato para el panel de la Tienda, que se muda igual.
chequear('MenuScreenLayout.PrepareShop(' in CODIGO_TIENDA
         and 'MenuScreenLayout.RestoreShop(' in CODIGO_TIENDA,
         "la Tienda no recibe el mismo trato: con el cristal roto quedaria "
         "ella adentro del vidrio")

# Y nadie mas que `Shop` prende el menu.
otros = []
for nombre in sorted(os.listdir(SRC)):
    if not nombre.endswith('.cs') or nombre in ('Shop.cs', 'MenuScreenLayout.cs'):
        continue
    if 'menuPanel.SetActive' in leer(nombre):
        otros.append(nombre)
chequear(not otros,
         "otro archivo prende o apaga el menu sin pasar por `Shop`: %s"
         % ', '.join(otros))

print("   solo Shop lo toca, y siempre avisando   OK")


# ====================================================================
# 3. Mudado, se sigue encontrando
# ====================================================================
print("")
print("-" * 74)
print("3. Mudado y encontrable")

chequear('MenuScreenLayout.MenuPanel' in BUSCAR,
         "CONTROL D: `UiFind.InCanvas` no tiene salida para el panel mudado. "
         "Media interfaz lo busca adentro del Canvas del juego (el escondite "
         "del HUD, la barra del gato, la tira de habilidades) y mudado no lo "
         "encontraria ninguno")
chequear('MenuScreenLayout.ShopPanel' in BUSCAR,
         "lo mismo para el panel de la Tienda")

# `UiFind.InCanvas` tiene que preguntar por el mudado ANTES de recorrer el
# Canvas: recorrer primero devuelve null y se sale.
inc = re.search(r'public static GameObject InCanvas\(string name\)\s*\{(.*?)\n    \}',
                BUSCAR, re.S)
chequear(inc is not None, "`UiFind.InCanvas` no existe")
if inc:
    cuerpo = inc.group(1)
    pos_mudado = cuerpo.find('MenuScreenLayout.MenuPanel')
    pos_canvas = cuerpo.find('GameObject.Find("Canvas")')
    chequear(pos_mudado != -1 and (pos_canvas == -1 or pos_mudado < pos_canvas),
             "pregunta por el Canvas antes que por el panel mudado: con el "
             "panel afuera devolveria null igual")

# Y el que lo mudo lo expone.
chequear('internal static GameObject MenuPanel' in LAYOUT,
         "`MenuScreenLayout` no expone el panel mudado")

print("   mudado, lo siguen encontrando   OK")


# ====================================================================
# 4. Al abrirlo se rehace el cuerpo, no solo el scroll
# ====================================================================
print("")
print("-" * 74)
print("4. El cuerpo se rehace")

refresh = re.search(r'internal void RefreshForOpen\(\)\s*\{(.*?)\n    \}',
                    PANEL, re.S)
chequear(refresh is not None, "`MenuPanelUI.RefreshForOpen` no existe")

if refresh:
    cuerpo = refresh.group(1)
    chequear('layoutSignature = -1;' in cuerpo,
             "CONTROL C: no invalida la firma del layout. `ApplyInputLayout` "
             "se sale temprano cuando la firma no cambio, y la firma no mira "
             "de que Canvas cuelga el panel — asi que lo unico que se "
             "refrescaria es el scroll")
    chequear('RefreshVisibleLayout();' in cuerpo,
             "no rehace el layout")
    chequear('Canvas.ForceUpdateCanvases();' in cuerpo,
             "no fuerza el recalculo del Canvas: el primer cuadro visible "
             "podria salir a medio medir")

# La firma, para entender por que hace falta invalidarla: mira botones y
# stats, NO el Canvas.
firma = re.search(r'int signature = (.*?);', PANEL, re.S)
chequear(firma is not None, "no se encontro la firma del layout")
if firma:
    chequear('Canvas' not in firma.group(1) and 'parent' not in firma.group(1),
             "la firma ya mira el Canvas: entonces invalidarla a mano sobra")

# Y se avisa al abrir.
chequear('layout.RefreshForOpen();' in CODIGO_TIENDA,
         "`Shop.Open` no le pide a `MenuPanelUI` que se reacomode")

print("   la firma se invalida y el cuerpo se rehace   OK")


# ====================================================================
# 5. La mudanza en caliente
# ====================================================================
print("")
print("-" * 74)
print("5. El espejo que cambia con el menu abierto")

reparent = re.search(r'private void Reparent\(Transform parent, int siblingIndex\)\s*\{(.*?)\n    \}',
                     LAYOUT, re.S)
chequear(reparent is not None, "`Reparent` no existe")
if reparent:
    # SIN COMENTARIOS: el metodo EXPLICA por que no apaga el panel, y la
    # explicacion nombra `SetActive`. Buscando la palabra a secas, la
    # comprobacion se encuentra a si misma.
    cuerpo = sin_comentarios(reparent.group(1))
    chequear('activeInHierarchy' in cuerpo,
             "no mira si el panel estaba prendido al mudarlo")
    chequear('RefreshForOpen' in cuerpo,
             "mudado en caliente, nadie lo reacomoda: queda con las medidas "
             "del Canvas anterior")
    chequear('SetActive' not in cuerpo,
             "lo apaga y lo prende para mudarlo: eso reiniciaria sus "
             "componentes en mitad de la partida")

# Y el Update cubre ese caso.
chequear('RefreshCanvas(menu.gameObject.activeInHierarchy)' in LAYOUT,
         "el Update no revisa la mudanza con el menu ya abierto")

print("   se muda en caliente sin apagarlo y reacomodando   OK")


# ====================================================================
# 6. Nada lo tapa ni le come los clics
# ====================================================================
print("")
print("-" * 74)
print("6. Se ve y se puede clickear")

ordenes = dict((m.group(1), int(m.group(2))) for m in
               re.finditer(r'public const int (\w+) = (\d+);', CANVAS))
print("   ordenes: %s" % sorted(ordenes.items(), key=lambda kv: kv[1]))

chequear('Menu' in ordenes, "no existe el orden del menu")
if 'Menu' in ordenes:
    arriba = [k for k, v in ordenes.items() if v > ordenes['Menu']]
    chequear(not arriba,
             "hay Canvas por encima del menu (%s): le taparian el resumen y "
             "le comerian los clics" % ', '.join(arriba))

# El Canvas del menu tiene que ser interactivo: sin raycaster el boton se
# dibuja perfecto y no responde.
chequear('Get(name, sortingOrder, true)' in CANVAS,
         "`GetMatchingGameCanvas` no pide un Canvas interactivo")
chequear('AddComponent<GraphicRaycaster>()' in CANVAS,
         "los Canvas de arriba no tienen raycaster")
chequear('EventSystem' in CANVAS,
         "nadie garantiza un EventSystem: los botones no responderian")

# Los controles tactiles, que en movil quedan por encima del juego.
nombre_tactil = re.search(r'GetMatchingGameCanvas\("(CanvasControlesTactiles)"',
                          TACTIL)
chequear(nombre_tactil is not None,
         "no se pudo leer el nombre del Canvas tactil")
chequear('GameObject.Find("CanvasControlesTactiles")' in ESCONDITE,
         "el escondite no apaga los controles tactiles: en movil las palancas "
         "quedan sobre el menu")

grupo = re.search(r'private static void HideGroup\(GameObject candidate\)\s*\{(.*?)\n    \}',
                  ESCONDITE, re.S)
chequear(grupo is not None, "`HideGroup` no existe")
if grupo:
    cuerpo = grupo.group(1)
    chequear('alpha = 0f' in cuerpo and 'blocksRaycasts = false' in cuerpo,
             "`HideGroup` no deja pasar los clics")
    chequear('hiddenGroups.Add' in cuerpo,
             "`HideGroup` no se acuerda de lo que cambio: no habria con que "
             "devolverlo")

# Y lo devuelve, con todo lo que guardo.
chequear('hiddenGroups.Clear();' in ESCONDITE,
         "los CanvasGroup escondidos no se devuelven nunca: quedarian en "
         "alpha 0 para siempre")
chequear('hidden.Count > 0 || hiddenGroups.Count > 0' in ESCONDITE,
         "`IsHidden` no cuenta los dos: un segundo escondite pisaria los "
         "alphas guardados y el primero no podria devolverlos")

guarda = re.search(r'if \(IsHidden\) return;', ESCONDITE)
chequear(guarda is not None,
         "la salida temprana de `HideInternal` sigue mirando solo una de las "
         "dos listas")

print("   el menu es el Canvas mas alto, interactivo, y nada le tapa   OK")


# ====================================================================
# 7. El cristal sigue roto
# ====================================================================
print("")
print("-" * 74)
print("7. El efecto del espejo se conserva")

render = re.search(r'private void OnRenderImage\(RenderTexture src, RenderTexture dest\)\s*\{(.*?)\n    \}',
                   ESPEJO, re.S)
chequear(render is not None, "no se encontro `OnRenderImage`")
if render:
    cuerpo = sin_comentarios(render.group(1))
    chequear('FullScreenPanels' not in cuerpo,
             "el efecto se apaga con una ventana abierta: eso es la solucion "
             "vieja que se habia descartado — el cristal desaparecia de golpe "
             "justo cuando el jugador mira sus estadisticas")

chequear('MirrorShatterEffect.Active' in LAYOUT,
         "la mudanza ya no depende del cristal: pasaria siempre, tambien sin "
         "espejo roto")

# Y el menu de derrota NORMAL (sin espejo) no se muda.
normal = Panel()
# shouldMove = open && MirrorShatterEffect.Active -> sin espejo, no se muda
normal.set_active(True)
print("   sin espejo roto: canvas=%s  roto=%s" % (normal.canvas, normal.roto))
chequear(not normal.roto,
         "el menu de derrota normal tambien queda desacomodado")

print("   el cristal sigue encendido y sin espejo no hay mudanza   OK")


# ====================================================================
print("")
print("=" * 74)
if fallos:
    for f in fallos:
        print("FALLA: " + f)
    sys.exit(1)

print("TODO OK - el menu se muda apagado y se prende despues, se lo sigue")
print("encontrando, se rehace el cuerpo al abrirlo y nada le tapa los clics")
