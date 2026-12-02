# Plan de desarrollo — lote autónomo (13-nov-2026)

Agrupa: lo que quedó interrumpido del lote anterior + los dos ajustes del
mensaje con la captura + los siete puntos del request final. Se ejecuta en
orden, compilando y simulando cada punto antes de pasar al siguiente. Las
dudas se resuelven con criterio propio y quedan anotadas aquí como
**Decisión** para revisarse después.

Estado: `[ ]` pendiente · `[x]` hecho · `[~]` en curso

---

## A. Cierre del lote anterior (interrumpido)

- [x] A.1 Verificar los 3 simuladores que excedieron el tiempo del barrido
  (`sim_parvada.py`, `sim_pausa.py`, `sim_slots.py`): correr con más tiempo;
  si son lentos pero pasan, no se toca nada; si fallan, arreglar.
  **Resultado:** los tres pasan (53 s, 23 s y 27 s); lentos, no rotos. Sin cambios.

## B. Ajustes del mensaje con la captura

- [x] B.1 **Espejos chicos y pegados a la pared.** El espejo debe medir una
  sola cuadrícula y colocarse como parte de una pared (no en el piso en medio
  del cuarto). Redibujar el sprite como espejo de pared y hacer que el
  generador los ancle a celdas de piso adyacentes a pared, orientados hacia
  el cuarto.
- [x] B.2 **Reparar el espejo con botón de GUI, no con texto.** Al acercarse
  al espejo roto debe aparecer un botón en pantalla (como el de interactuar
  con el libro), no un cartel de texto flotante. Reusar el patrón de botón de
  `KnowledgeBookPickup` / interacción existente.
- [x] B.3 **Orientar el librero según la pared.** Como en la captura: si la
  pared está abajo, arriba, a la izquierda o a la derecha, el mueble debe
  dibujarse de modo que se lea apoyado contra esa pared y no montado encima.
  Dar al factory variantes por orientación (o espejado/ajuste del sprite) y
  que el colocador elija según la pared adyacente.
  **Decisión:** perfiles laterales dibujados (vista de canto) para pared
  izquierda/derecha; para pared abajo se baja el plinto y se recorta la
  cornisa para que el frente se lea de pie sobre el piso.

## C. Request final (en orden de ejecución)

- [x] C.1 **Sombra del espejo roto — arreglo integral.**
  - Spawnear LEJOS del jugador (fuera de un radio mínimo, p. ej. 4–6 celdas)
    y visible: escala igual a la del jugador, no diminuta.
  - Velocidad al 75% de la del jugador (constante única, leída de la
    velocidad real del jugador).
  - La sombra vive mientras el espejo esté roto: aparece al romperse y solo
    desaparece al repararlo (ya no por tiempo aleatorio).
  - Duplicar la cantidad de espejos (rango aleatorio) por dificultad:
    Fácil ×1, Normal ×2, Difícil ×4 sobre el rango base. **Decisión:**
    "duplicarse en cada dificultad" se interpreta como progresión geométrica
    por nivel de dificultad.
- [x] C.2 **Centro 2 — la Luna.**
  - Quitar el sprite de tierra (el centro 2 ya no usa la bola terrosa).
    **Decisión:** el centro 2 pasa a dibujarse como luna (cráteres, gris
    azulado frío) en su factory.
  - Habilidad pasiva/cercana: **lluvia de rocas** alrededor del centro que
    daña y aturde; cada impacto lanza esquirlas en direcciones aleatorias
    (360°) que golpean con menos daño y menos aturdimiento.
  - Nueva habilidad especial comprable para este centro bajo el mismo
    concepto lunar. **Decisión:** "Eclipse" — zona de gravedad lunar que
    ralentiza y atrae enemigos hacia su centro unos segundos (continuando el
    concepto de rocas/gravedad), con costo y cooldown en la misma tabla que
    las demás habilidades compradas.
- [x] C.3 **6.1 Flechas de telaraña adhesiva.**
  - Nueva flecha que atrapa al objetivo en una telaraña amplia, reduciendo
    mucho su movilidad 10–15 s; puede terminar antes si el atrapado recibe
    suficiente daño (regla clara). **Decisión:** el daño recibido acorta la
    duración proporcionalmente.
  - No atrapa al tirador ni a aliados; no deja entidades bloqueadas para
    siempre (siempre hay expiración).
  - Feedback: sprite de telaraña encima del atrapado + sacudidas.
- [x] C.4 **6.3 Minimapa ampliable con zonas oscuras.**
  - Permitir ampliar el minimapa (tecla/toggle) y marcar distinto las
    habitaciones oscuras o pendientes de iluminar.
  - Solo muestra lo conocido (niebla sobre lo no visitado); no revela
    geometría oculta.
- [x] C.5 **2.8 Rediseño de la serpiente cobra.**
  - Escala y estilo de las serpientes enemigas normales, con cabeza/capucha
    distintiva.
  - Ataque de veneno a distancia en vez de melee; proyectil legible.
- [x] C.6 **Cofres mal orientados contra la pared.**
  - Diagnóstico y arreglo: hay cofres "volteando" a un lado cuya pared está
    en otra dirección. La espalda del cofre debe quedar contra la pared que
    realmente tiene al lado.
- [x] C.7 **Minijuego 3: ascenso de plataformas con operaciones.**
  - Plataformas en grupos irregulares de 3 por piso, desalineadas a
    propósito; el centro de energía rebota hacia arriba.
  - Al llegar a un piso nuevo: operación matemática rápida; hay que caer en
    la plataforma con la respuesta correcta; las incorrectas parecen sólidas
    pero no lo son (pierdes el intento).
  - Rebotes por dificultad: Fácil 3, Normal 2, Difícil 1.
  - Sin saltos imposibles: la generación garantiza alcanzabilidad.

## E. Correcciones agregadas después del lote

- [x] E.1 **Sombra del espejo — segunda pasada.** Ya no atraviesa paredes
  (cada paso se valida contra los tilemaps de obstáculos, con deslizamiento
  por ejes para doblar esquinas); pelea como un jugador — dagazos a corta
  distancia y flechazos con proyectil real que las paredes frenan — en vez
  de daño por contacto; velocidad al 60% del jugador (pedido).
- [x] E.2 **Escarabajos atorados en esquinas.** En `RiftScarab.FollowSwarmRoute`,
  cuando el zigzag, la recta y el otro costado caían todos en pared, el
  escarabajo hacía return sin moverse y quedaba clavado. Ahora se desliza
  por el eje libre (siempre hay uno en una esquina interior) y, si tras
  0.5 s ni eso abre paso, da por visto ese punto de ruta y apunta al
  siguiente.

## F. Enemigo nuevo

- [x] F.1 **El Esqueleto.** Caminante de hueso dibujado por código
  (`SkeletonSpriteFactory`, homologado al resto: silueta en bandas de filas,
  contorno de 1px, 4 cuadros por orientación + muerte) con ataque especial
  cada 7–12 s sorteados: una rueda de 8 huesos en 360°, calcada de la
  "Ráfaga de Huesos" del jugador (`BoneBurstAbility`) y con el mismo dibujo
  de hueso, pero viajando por `EnemyProjectile` para que dañe al jugador y
  no a los goblins. Aviso de 0.9 s plantado y con las cuencas encendidas
  antes de soltar. Se viste sobre un clon del goblin (patrón Araña/Slime) y
  sale de las escaleras desde la ronda 2, máximo 2 vivos.
  **Decisión:** más lento (×0.72) y más duro (×1.6) que un goblin — un
  enemigo que llena la pantalla de huesos no puede además alcanzarte
  caminando.

## D. Cierre

(Barrido final: todo pasa; `sim_parvada`, `sim_pausa` y `sim_slots` solo
exceden el timeout corto del barrido — pasan con tiempo de sobra, ver A.1.)

- [x] D.1 Compilación limpia (`Tools/compile.sh`) tras cada punto y al final.
- [x] D.2 Barrido completo de simuladores al final del lote.
- [x] D.3 Anotar aquí toda **Decisión** tomada sin consulta, para revisión.

---

### Decisiones tomadas sin consulta (resumen vivo)

- B.3: orientación del librero por pared adyacente con variantes de dibujo
  (frente para pared arriba, frente "de pie" para pared abajo, perfil para
  paredes laterales).
- C.1: el multiplicador de espejos por dificultad es ×1/×2/×4.
- C.2: el centro 2 se dibuja como luna; la habilidad comprable es "Eclipse"
  (atracción + lentitud en área). Valores de daño/aturdido conservadores y
  anotados como knobs en el código.
- C.3: el daño recibido por el atrapado acorta la telaraña; 12 s base.
- C.6: la raíz era un override de escena que metía el arte de costado
  (Chest2_S) en el array del arte de frente del cofre plantilla: todo clon
  orientado Abajo/Arriba se dibujaba mirando a la derecha. Se quitó el
  override (vuelve el default del prefab) y además el generador ya no elige
  orientaciones sin arte propio (Arriba queda fuera hasta que se rebane
  Chest2_U en el Editor) y los cofres ocupan su celda para que espejos y
  decorado no se les monten.
- C.7: operaciones de suma/resta/multiplicación de un dígito según piso;
  3 respuestas (1 correcta) para casar con los grupos de 3 plataformas.
  El minijuego se llama "La torre de los números" (AscentMiniGame.cs),
  vista de costado con física de bote propia; altura de torre 6/8/10 pisos
  por dificultad; cada intento sortea cuentas nuevas (no se memoriza);
  botar de más en la misma plataforma también la rompe. La geometría del
  salto se midió con sim_torre.py — la primera versión tenía cruces
  imposibles (6.6 contra 4.2 de alcance) y se corrigió a 4.8 contra 5.9.
- C.2 (alcance): la lluvia de rocas es la habilidad PROPIA del centro lunar
  (gratuita, como el hielo del centro 1); "Eclipse" es la comprable.
