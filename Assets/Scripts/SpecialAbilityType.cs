/// <summary>
/// Habilidades especiales que se desbloquean agarrando el item que sueltan
/// los cofres (mismo patrón que las flechas especiales). La mayoría son
/// PASIVAS — una vez desbloqueadas quedan activas para siempre, solas, sin
/// que el jugador tenga que hacer nada manualmente (ej. Daga Automática,
/// Boomerang) — pero también puede haber ACTIVAS, que el jugador dispara a
/// mano con una tecla propia y tienen su propio cooldown (ej. Lluvia de
/// Meteoros). Todas comparten el mismo desbloqueo/drop de cofre; lo único
/// que cambia es cómo se activan una vez desbloqueadas.
/// </summary>
public enum SpecialAbilityType
{
    DagaAutomatica = 0,
    Boomerang = 1,
    LluviaDeMeteoros = 2,
    MeteorosDirigidos = 3,
    HachaVoladora = 4,
    DagasArrojadizas = 5,
    DisparoTriple = 6,
    CrossbowAutomatico = 7,
    VentiscaHelada = 8,
    Dash = 9,
    HuesoRebotante = 10,
    RafagaDeHuesos = 11,
    TormentaElectrica = 12,
    AuraDeEspinas = 13,
    OrbeOrbital = 14,
    VampiroAcompanante = 15,
    /// <summary>Desbloqueo único, sin niveles — una vez agarrada, TODO el
    /// loot (monedas, flechas, habilidades) empieza a irse solo detrás del
    /// jugador desde cualquier distancia, apenas termina de dispersarse.
    /// Sin esto, el loot se queda quieto donde cayó — hay que caminarle
    /// encima como siempre (ver PickupBase).</summary>
    ImanDeLoot = 16,
    /// <summary>Pasiva — mientras esté desbloqueada, cada goblin muerto tiene
    /// una probabilidad de dejar una trampa tirada en el piso (por ahora solo
    /// de Pinchos, ver `GoblinAI.deathTrapPrefabs` — pensado para sumar más
    /// tipos ahí mismo el día que existan, sin tocar este enum).</summary>
    TrampasAlMorir = 17,
    /// <summary>Pasiva, sin niveles (ver AbilityUpgradeRegistry.HasUpgrade) —
    /// mientras esté desbloqueada, CUALQUIER flecha (normal o especial, ver
    /// Arrow.cs) sale más grande con forma de tridente, pega más fuerte,
    /// atraviesa a todo enemigo que cruce en su camino (como la flecha
    /// Perforante, incluso si ya era Perforante) y tiene más probabilidad de
    /// crítico.</summary>
    FlechasTridente = 18,
    /// <summary>Pasiva, con mejora propia de 5 niveles (ver
    /// FreezeOnHitSystem) — cualquier golpe con un arma/habilidad que pegue
    /// con un objeto físico (flechas, Daga Automática, Dagas Arrojadizas,
    /// Huesos, Boomerang, Hacha, Meteoros, Rayo, Vampiro Acompañante, Aura
    /// de Espinas) tiene una probabilidad de congelar al enemigo un
    /// instante.</summary>
    GolpeCongelante = 19,
    /// <summary>Habilidades de DEFENSA DEL CENTRO DE ENERGÍA (no del
    /// jugador) — comparten el mismo desbloqueo por cofre/caja/estante que
    /// el resto, pero agarrarlas prende un flag en `EnergyCenterProgress`
    /// en vez de `PlayerProgress` (ver `AbilityPickup.IsUnlocked`/
    /// `SetUnlocked`), y NO tienen mejora propia (ver
    /// `AbilityUpgradeRegistry.HasUpgrade`) — escalan solas con las mejoras
    /// generales de la daga del jugador, ver `EnergyCenterAutoDagger`/
    /// `EnergyCenterVampireGuard`/`EnergyCenterThornsBarrier`. También se
    /// pueden comprar directo con monedas en `EnergyCenterShop` — cualquiera
    /// de los dos caminos prende el mismo flag, así que conseguirla de una
    /// forma hace que la otra ya la muestre como "Comprado".</summary>
    CentroDagaAutomatica = 20,
    CentroVampiroGuardia = 21,
    CentroBarreraDeEspinas = 22,
    /// <summary>Golpe Congelante Propio del Centro (ver
    /// `EnergyCenterFreezeBurst`) — al recibir un golpe, congela en área a
    /// su alrededor. Mismas reglas que las demás habilidades del Centro
    /// (arriba): desbloqueo único, sin mejora propia, prende un flag de
    /// `EnergyCenterProgress`.</summary>
    CentroGolpeCongelante = 23,
    /// <summary>Contragolpe Eléctrico del Centro (ver
    /// `EnergyCenterElectricBurst`) — al recibir un golpe, daña en área a su
    /// alrededor con electricidad. Mismas reglas que las demás.</summary>
    CentroContragolpeElectrico = 24,
    /// <summary>Campo de Ralentización del Centro (ver
    /// `EnergyCenterSlowField`) — siempre activo mientras esté
    /// desbloqueado, ralentiza a cualquier goblin que entre en su radio
    /// (movimiento, cadencia de ataque, velocidad de proyectiles). Mismas
    /// reglas que las demás del Centro: desbloqueo único, sin mejora
    /// propia, prende un flag de `EnergyCenterProgress`.</summary>
    CentroCampoDeRalentizacion = 25,
    /// <summary>Pasiva "Sombra" (ver `ShadowCloneAbility`) — un clon negro
    /// tuyo que te sigue parado espalda con espalda y repite TODO lo que
    /// hagas (flechas, daga, Daga Automática, Boomerang, Dagas Arrojadizas,
    /// Meteoros Dirigidos, Huesos, Hachas) hacia el lado contrario y en
    /// versión oscura. Tiene mejora propia de 5 niveles, que sube cuánto pega
    /// la copia (50% → 100% de tu daño, ver `ShadowClone`).</summary>
    Sombra = 26,

    /// <summary>"Cobra" (ver `CobraAbility`) — encanta con musica a una
    /// serpiente ENEMIGA del mapa y la convierte en compañera: te sigue a
    /// saltos, escupe veneno a los enemigos y se esconde dentro tuyo a
    /// regenerarse cuando le queda poca vida. No se invoca de la nada: hay que
    /// ir a buscar una serpiente. Tiene mejora propia de 5 niveles (vida, daño
    /// y cadencia del veneno).</summary>
    Cobra = 27,

    /// <summary>"Desvío" (ver `DeflectAbility`) — la primera DEFENSIVA y la
    /// primera AUTOMÁTICA del juego: sin botón y sin cooldown, el arquero estira
    /// el brazo y devuelve el proyectil enemigo que le venía de frente, que
    /// además cambia de bando y pasa a dañar enemigos. No tiene mejora propia a
    /// propósito: lo único que la haría más fuerte sería ampliar el cono o el
    /// alcance, y las dos cosas la acercan al escudo permanente que su condición
    /// justamente evita.</summary>
    Desvio = 28,

    /// <summary>"Cetro Persuasivo" (ver `ScepterAbility`) — ACTIVA, con tecla y
    /// cooldown largo: convence a los enemigos de alrededor de volverse a su
    /// Grieta por unos segundos. Es el primer boton de "sali de encima mio" del
    /// juego: no mata, no convierte, te da AIRE. Sin mejora propia.</summary>
    Cetro = 29,
    /// <summary>Se prende y se apaga, como la Sombra: mientras está encendida,
    /// los Centros de Energía cercanos se vienen despacio detrás del jugador,
    /// y si se aleja de más los suelta donde quedaron. La mejora sube la fuerza
    /// y el rango, o sea cuántos alcanza a arrastrar a la vez (ver
    /// `StaticPullAbility`).</summary>
    EnergiaEstatica = 30,

    /// <summary>"Esquiva del Centro" (ver `EnergyCenterDodge`) — cuando al
    /// Centro de Energia lo estan moliendo a golpes, se aparta solo de un saque
    /// hacia piso libre de peligro. Es la unica defensa del Centro que lo SACA
    /// de donde esta: las otras cinco responden al golpe sin moverlo. Mismas
    /// reglas que las demas del Centro: desbloqueo unico, sin mejora
    /// propia.</summary>
    CentroEsquiva = 31,

    /// <summary>"Dados de la Suerte" (ver `LuckyDiceAbility`, botón del HUD) — viene
    /// DE FABRICA, no se compra ni se encuentra. Apuesta lo que haya tirado en
    /// el piso, mas un poco de energia propia, a una condicion de dos dados; el
    /// premio es el inverso exacto de la probabilidad, asi que a la larga no da
    /// ni quita nada y lo unico que se elige es cuanto riesgo se aguanta. Sin
    /// mejora propia: lo que la haria mas fuerte seria pagar de mas, y eso la
    /// convertiria en una fabrica de energia.</summary>
    DadosDeLaSuerte = 32,

    /// <summary>"Varita de Curacion" (ver `HealingWandAbility`, tecla V) —
    /// ACTIVA, con cooldown largo y mejora propia de 5 niveles. Cura un
    /// porcentaje aleatorio de la vida maxima de TODO lo que tenga vida
    /// alrededor, sin mirar de que bando es: el jugador, el Centro, las cajas y
    /// tambien los enemigos. Es la unica habilidad del juego que no se apunta,
    /// y por eso lo unico que se elige al usarla es el momento.</summary>
    VaritaDeCuracion = 33,

    /// <summary>"Eclipse Lunar" (ver `EnergyCenterEclipse`) — defensa
    /// comprable del Centro del piso 2: cada tanto, su gravedad arrastra a
    /// los enemigos cercanos hacia el Centro y los aturde al soltarlos.
    /// Mismas reglas que las demas del Centro: desbloqueo unico, sin mejora
    /// propia, prende un flag de `EnergyCenterProgress`. Solo trabaja desde
    /// el piso de la Luna.</summary>
    CentroEclipseLunar = 34,

    /// <summary>"Latigo" (ver `WhipAbility`) — PASIVA: cada tantos segundos
    /// suelta una tanda de latigazos rectos, uno por direccion, empezando por
    /// donde mira el mago. Pega el TRIPLE que la daga (y sube con su misma
    /// mejora) pero tarda el triple en volver, asi que el danio por segundo es
    /// el de siempre: lo que aporta es cubrir la espalda con un golpe que se
    /// siente. Mejora propia de 5 niveles: velocidad, alcance y cooldown en
    /// cada nivel, y en el 5 se suman las diagonales. Suena en cada latigazo
    /// (ver `WhipSound`), que es de donde salio lo del triple.</summary>
    Latigo = 35,
    CentroYoYo = 36,

    /// <summary>El Gato te levanta solo, sin pasar por el menú de Game Over.
    ///
    /// ES DE PRENDER Y APAGAR, no de invocar: vive en el panel del retrato
    /// junto a la Sombra, el Lazo y el Imán (ver `SwitchableAbilities`).
    /// Apagada, morir abre el menú como siempre.</summary>
    RenacerAutomatico = 37,

    /// <summary>"Escudo" (ver `ShieldAbility`) — PASIVA defensiva con mejora
    /// propia de 5 niveles: los enemigos le hacen un porcentaje menos de daño
    /// al mago, y además cada golpe tiene una probabilidad de no llegar
    /// (sale "¡Falló!", el mismo cartel que la esquiva del gato).
    ///
    /// Es la tercera defensiva del jugador y la unica que trabaja sobre el
    /// daño mismo: el Desvio devuelve proyectiles y el Cetro saca enemigos de
    /// encima, pero las dos necesitan que el golpe venga de una forma
    /// determinada. Esta vale para todo lo que baje la barra.</summary>
    Escudo = 38,

    /// <summary>Habilidad "Proyectada" (ver `ProjectedBeamAbility`). ACTIVA,
    /// con tecla, enfriamiento muy alto y mejora propia de 5 niveles: un rayo
    /// rojo continuo que dura lo que dura su cancion.</summary>
    Proyectada = 40,

    /// <summary>"Ninja del Sol" (ver `SunNinjaAbility`) — PASIVA automática
    /// con mejora propia de 5 niveles: cada tantos segundos tira estrellas
    /// ninja amarillas a los enemigos cercanos, y cada estrella sale de un
    /// catálogo de cinco que desacomodan al que la recibe en vez de sólo
    /// pegarle (le interrumpen el golpe, lo mandan a donde ESTABAS, lo corren
    /// de lado, lo empujan, le confunden el próximo ataque).
    ///
    /// Es la primera habilidad del jugador pensada para ESCAPAR: las demás
    /// automáticas existen para matar de fondo, y ésta para romper una
    /// persecución y reposicionarse. Las cinco variantes salen desde el primer
    /// tiro; lo que suben las mejoras es cuántas estrellas y cada cuánto.
    ///
    /// VA ÚLTIMA Y CON NÚMERO NUEVO, como todas: los IDs de arriba están
    /// escritos en los guardados de los jugadores (ver `SaveData`), así que
    /// reordenarlos le cambiaría la habilidad a quien ya jugó.</summary>
    NinjaDelSol = 39,

    /// <summary>"Eco Lunar" (ver `EnergyCenterEcho`) — defensa COMPRABLE del
    /// Centro: cada tanto repite un golpe tuyo, mas debil y con retraso,
    /// saliendo del Centro. Solo trabaja desde el piso de la Luna.
    ///
    /// Es la hermana del Eclipse y la contraria del Sol: la Luna no tiene luz
    /// propia, devuelve la ajena.</summary>
    CentroEcoLunar = 41,

    /// <summary>"Daga Doble" (ver `PlayerMelee.PerformTwinAttack`) — SE PRENDE
    /// Y SE APAGA, como la Sombra y el Lazo: mientras esta encendida, cada
    /// dagazo sale DOS veces, el del mago hacia donde apunta y el de su sombra
    /// hacia el lado contrario, un parpadeo despues.
    ///
    /// No es un dagazo mas fuerte: son dos dagazos. Un enemigo pegado al
    /// cuerpo cae en los dos arcos y se come los dos; uno que esta solo de un
    /// lado recibe uno. De ahi el "hasta dos veces".
    ///
    /// Sin mejora propia: ya sube con la mejora de la daga, que es la que vale
    /// el doble cuando esto esta prendido.
    ///
    /// VA ULTIMA Y CON NUMERO NUEVO, como todas: los IDs de arriba estan
    /// escritos en los guardados (ver `SaveData`), asi que reordenarlos le
    /// cambiaria la habilidad a quien ya jugo.</summary>
    DagaDoble = 42
}
