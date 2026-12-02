# Plan — lote autónomo 2 (17-nov-2026)

Todo lo pedido en los tres mensajes acumulados. Se ejecuta en orden, se
compila y se simula cada punto. Las dudas se resuelven con criterio propio y
quedan anotadas como **Decisión**.

Estado: `[ ]` pendiente · `[x]` hecho

---

## G. Correcciones de bugs

- [x] G.1 **Inmunidad de respawn que no protege.** Dos síntomas:
  (a) llega daño mientras el jugador todavía parpadea semitransparente;
  (b) si la bajada del respawn coincide con una Grieta, la Grieta lo
  electrocuta igual. Buscar la causa real (¿la inmunidad se activa tarde?
  ¿hay fuentes de daño que no preguntan por `RespawnImmunity`?) y cubrir
  TODOS los canales de daño, no solo el que se vio fallar.
- [x] G.2 **Escarabajos invisibles para las habilidades.** Orbes orbitales y
  habilidades especiales en general no los detectan como enemigos. Arreglar
  en el embudo compartido (`EnemyTargeting`), no habilidad por habilidad.
- [x] G.3 **Spikes del Centro sobre los libros de minijuego.** La lluvia de
  pinchos no debe caer encima de un `KnowledgeBookPickup`.

## H. Ajustes de juego

- [x] H.1 **Minijuego 3 con gravedad lunar.** No da tiempo a pensar la
  operación: pisos más altos y gravedad tipo luna (rebote y caída más
  lentos). Re-verificar alcanzabilidad con `sim_torre.py`.
- [x] H.2 **El doble de espejos**, en todas las dificultades.
- [x] H.3 **Vórtices que se fusionan.** Al colisionar dos vórtices se funden
  en uno 1.3× más grande en el punto de colisión, con la vida reiniciada y
  mayor que la de un vórtice normal.
- [x] H.4 **Slimes que roban loot.** Al pasar por encima de monedas/energía
  las absorben; el loot se dibuja chiquito y amontonado en su estómago para
  que se vea QUÉ slime lo tiene. Matarlo lo devuelve; si vuelve a la Grieta
  o muere en lava, se pierde.

## I. Interfaz

- [x] I.1 **Cursor propio**, grande y de colores llamativos: el blanco del
  sistema se pierde en el caos.
- [x] I.2 **Objetivos del nivel** visibles: 3 libros + 3 minijuegos,
  3 portales destruidos, las llaves de los candados. Agregar los que
  falten si identifico otros.
- [x] I.3 **ESC cierra todo**: tiendas (la del cañón incluida), el menú de
  resumen y el de Game Over.
- [x] I.4 **Tecla E para los minijuegos**, sin anunciarlo en la GUI: la E
  pasa a ser el botón de acción general, con el Centro dentro o fuera.
- [x] I.5 **Maldiciones con ventana persistente**: no se va hasta que la
  maldición termina, con una barra de progreso INVERSA que muestre sin
  texto cuánto le queda.
- [x] I.6 **Ventanas que no se encimen.** Dos o más avisos disparados a la
  vez quedan uno encima de otro. Solución: una cola/pila que las reparta.

## J. Araña: dos ataques nuevos

- [x] J.1 **Telaraña con hilo (arpón).** La araña se queda quieta, PREDICE
  dónde estará el jugador y lanza una telaraña que queda conectada a ella.
  Si acierta, el jugador queda atrapado sin poder liberarse hasta que la
  araña lo jala hasta sí y le da el primer golpe; ahí se deshace. Solo
  afecta al jugador (o a un aliado), nunca a enemigos.
- [x] J.2 **Telaraña móvil (plataforma).** Como una telaraña grande pero que
  empuja con fuerza hacia su centro: quieto, te arrastra; moviéndote, te
  safás con mucha resistencia. El efecto tiene que VERSE animado.

## K. Dagas

- [x] K.1 **Daga de clic derecho con sprite**, parecida a la del minijuego 1,
  en vez de puras partículas: que se vea la daga dando el dagazo.
- [x] K.2 **Throwing daggers con el mismo diseño**: daga alargada, no la
  forma de "C" actual.

## L. Cierre

- [x] L.1 Compilación limpia tras cada punto y al final.
- [x] L.2 Barrido completo de simuladores.
- [x] L.3 Anotar aquí toda **Decisión** tomada sin consulta.

---

### Decisiones tomadas sin consulta

- **G.1**: la causa real eran DOS cosas. (a) `Health.Kill()` no consultaba
  `IsInvulnerable`, así que todo lo que mata de golpe —la electrocución de la
  Grieta, el hueco, el Vórtice— atravesaba la gracia; ahora la respeta, y las
  muertes que son REGLAS del juego (Game Over por el Centro, Ronda de Jefes,
  limpieza de un atascado) piden permiso explícito. (b) la gracia empezaba al
  aterrizar, con la premisa falsa de que durante el descenso "nadie lo podía
  tocar" — el cuerpo SÍ está en el mundo esos 1.3 s. Se agregó un escudo de
  viaje que no gasta los tres segundos.
- **H.1**: gravedad 16 → 5 y pisos de 3.0 → 4.2. Medido: el vuelo entre pisos
  pasa de 1.25 s a 2.47 s.
- **H.2**: se dobló el rango BASE (2-4 → 4-8), no el multiplicador, para que
  el aumento valga en las tres dificultades.
- **H.4**: lo tragado se guarda como el OBJETO del pickup apagado y colgado
  de la panza, no como un número: lo devuelto es exactamente lo que se robó.
- **I.2**: se agregaron los gatitos como quinto objetivo (opcional); panel
  plegable con TAB para no tapar la pantalla.
- **I.5**: la ventana vive arriba a la derecha y la barra no muestra números,
  tal como se pidió.
- **I.6**: dos piezas — una COLA en `AbilityUnlockBanner` (antes el segundo
  aviso borraba el primero) y CARRILES compartidos (`BannerStack`) para que
  ventanas de distinto tipo no caigan a la misma altura.
- **K**: la daga vieja salía de `maxHalfWidth * sin(PI*frac)`, más ancha en el
  medio que en las puntas — de ahí la forma de "C". Ahora el ancho es
  constante y solo se afila en la punta: 3.6 veces más larga que ancha
  (antes 1.9).
- **J.2**: los números de la telaraña móvil salieron de medir, no de tantear:
  la primera versión inmovilizaba (el jugador caminaba a 1.35 contra un tirón
  de hasta 3.4). Ahora salir del centro cuesta ~3.8 s de caminar contra la
  corriente.
