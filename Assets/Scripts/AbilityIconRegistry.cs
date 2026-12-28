using UnityEngine;

/// <summary>
/// Un único lugar con el ícono + color "oficial" de cada habilidad especial —
/// los mismos que ya se ven en la Tienda grande (`Shop.GetAbilityShopRows`) —
/// para no repetir esa misma elección en cada lugar nuevo que necesite el
/// mismo ícono (la tira de habilidades desbloqueadas del HUD, el sprite de
/// mundo que dropean los cofres). Las variantes "Centro" (Centro de Energía)
/// reusan a propósito el ícono de su contraparte del jugador — mismo dibujo,
/// solo cambia a quién desbloquea (mismo razonamiento que ya tenía el
/// comentario de `AbilityPickup` sobre reusar esos sprites a mano).
/// </summary>
public static class AbilityIconRegistry
{
    public static Sprite Get(SpecialAbilityType type, int size)
    {
        switch (type)
        {
            case SpecialAbilityType.DagaAutomatica: return QuickShopIconFactory.Blade(size, new Color(0.85f, 0.7f, 0.3f));

            // El mismo dorado de la daga, porque es la misma daga: lo que
            // cambia es que son dos. Un color propio la haria parecer otra
            // arma en vez de una forma de usar la que ya tiene.
            case SpecialAbilityType.DagaDoble: return QuickShopIconFactory.TwinBlades(size, new Color(0.85f, 0.7f, 0.3f));
            case SpecialAbilityType.Boomerang: return AbilityIconFactory.Crescent(size, new Color(0.5f, 0.4f, 0.9f));
            case SpecialAbilityType.LluviaDeMeteoros: return AbilityIconFactory.MeteorCluster(size, new Color(0.9f, 0.4f, 0.15f));
            case SpecialAbilityType.MeteorosDirigidos: return AbilityIconFactory.Comet(size, new Color(0.95f, 0.55f, 0.2f));
            case SpecialAbilityType.HachaVoladora: return AbilityIconFactory.Axe(size, new Color(0.7f, 0.72f, 0.78f));
            case SpecialAbilityType.DagasArrojadizas: return QuickShopIconFactory.Blade(size, new Color(0.5f, 0.75f, 0.85f));
            case SpecialAbilityType.DisparoTriple: return AbilityIconFactory.TripleArrow(size, new Color(0.75f, 0.85f, 0.3f));
            case SpecialAbilityType.CrossbowAutomatico: return AbilityIconFactory.CrossbowShape(size, new Color(0.55f, 0.4f, 0.25f));
            case SpecialAbilityType.VentiscaHelada: return QuickShopIconFactory.Snowflake(size, new Color(0.5f, 0.8f, 0.95f));
            case SpecialAbilityType.Dash: return QuickShopIconFactory.Bolt(size, new Color(0.4f, 0.95f, 0.9f));
            case SpecialAbilityType.HuesoRebotante: return AbilityIconFactory.Bone(size, new Color(0.9f, 0.88f, 0.75f));
            case SpecialAbilityType.RafagaDeHuesos: return AbilityIconFactory.BoneBurst(size, new Color(0.85f, 0.78f, 0.6f));
            case SpecialAbilityType.TormentaElectrica: return QuickShopIconFactory.Bolt(size, new Color(0.65f, 0.45f, 0.95f));
            case SpecialAbilityType.AuraDeEspinas: return AbilityIconFactory.ThornsBurst(size, new Color(0.3f, 0.55f, 0.25f));
            case SpecialAbilityType.OrbeOrbital: return AbilityIconFactory.Orbit(size, new Color(0.3f, 0.8f, 0.75f));
            // El propio dibujo del platillo, no un icono aparte: lo que el
            // jugador ve en el HUD es exactamente lo que vuela al lado suyo. Era
            // una gota de sangre, de cuando el acompanante era un murcielago.
            case SpecialAbilityType.VampiroAcompanante: return UfoSpriteFactory.Still;
            case SpecialAbilityType.ImanDeLoot: return QuickShopIconFactory.Coin(size, new Color(1f, 0.85f, 0.2f));
            case SpecialAbilityType.TrampasAlMorir: return AbilityIconFactory.SpikeCluster(size, new Color(0.65f, 0.35f, 0.2f));
            case SpecialAbilityType.FlechasTridente: return TridentSpriteFactory.BuildIconSprite();
            case SpecialAbilityType.GolpeCongelante: return QuickShopIconFactory.Snowflake(size, new Color(0.7f, 0.9f, 0.95f));

            // Un escudo para la unica habilidad defensiva del juego. Es el
            // simbolo mas directo que hay, y encima `QuickShopIconFactory` ya lo
            // tenia dibujado sin que nadie lo usara.
            case SpecialAbilityType.Desvio: return QuickShopIconFactory.Shield(size, new Color(0.85f, 0.92f, 1f));

            // La espiral del encantamiento, en el violeta que este juego ya usa
            // para lo magico (las Grietas y sus particulas).
            case SpecialAbilityType.Cetro: return QuickShopIconFactory.Spiral(size, new Color(0.78f, 0.55f, 1f), 3);
            // Un corazon rosa: es el icono que ya existe para la vida en
            // este juego, y la varita es exactamente eso en area.
            case SpecialAbilityType.VaritaDeCuracion:
                return HeartSpriteFactory.Build(size, new Color(1f, 0.45f, 0.72f),
                    new Color(0.78f, 0.28f, 0.52f));
            // Un rayo rojo saliendo de un punto: es literalmente lo que hace
            // la habilidad, y el cono dice de un vistazo que es direccional.
            case SpecialAbilityType.Proyectada:
                return AbilityIconFactory.Beam(size, new Color(1f, 0.16f, 0.09f));
            case SpecialAbilityType.EnergiaEstatica: return QuickShopIconFactory.Magnet(size, new Color(0.45f, 0.85f, 1f));
            // Un yin-yang: la Sombra son dos mitades de lo mismo, cada una
            // cubriendo lo que la otra no ve. El icono anterior (dos siluetas
            // espalda con espalda) a tamano de HUD se volvia una mancha
            // simetrica sin informacion.
            case SpecialAbilityType.Sombra: return YinYangSpriteFactory.Icon;

            // LA CABEZA DEL GATO, que es quien te levanta. El dibujo ya
            // existe y el jugador ya lo asocia con volver a la vida: ningun
            // icono nuevo cuenta eso mejor que el propio gato.
            case SpecialAbilityType.RenacerAutomatico: return CatSpriteFactory.HeadIcon;

            // El propio dibujo de la Cobra: lo que el jugador ve en el HUD es
            // exactamente lo que va a tener peleando al lado suyo.
            case SpecialAbilityType.Cobra: return CobraSpriteFactory.Still;

            case SpecialAbilityType.CentroDagaAutomatica: return Get(SpecialAbilityType.DagaAutomatica, size);
            case SpecialAbilityType.CentroVampiroGuardia: return Get(SpecialAbilityType.VampiroAcompanante, size);
            case SpecialAbilityType.CentroBarreraDeEspinas: return Get(SpecialAbilityType.AuraDeEspinas, size);
            case SpecialAbilityType.CentroGolpeCongelante: return Get(SpecialAbilityType.GolpeCongelante, size);
            case SpecialAbilityType.CentroContragolpeElectrico: return Get(SpecialAbilityType.TormentaElectrica, size);
            case SpecialAbilityType.CentroCampoDeRalentizacion: return Get(SpecialAbilityType.VentiscaHelada, size);

            // La unica del Centro sin equivalente en el jugador: no hay ningun
            // icono de arte que reusar, asi que usa el mismo cometa generado
            // que muestra su fila en la tienda.
            case SpecialAbilityType.DadosDeLaSuerte:
                return AbilityIconFactory.Dice(size, new Color(1f, 0.9f, 0.55f));

            case SpecialAbilityType.CentroEsquiva:
                return AbilityIconFactory.Comet(size, new Color(0.55f, 0.95f, 1f));

            // La espiral en cuero: una cuerda que se enrosca es lo que un
            // latigo es cuando esta guardado.
            case SpecialAbilityType.Latigo:
                return QuickShopIconFactory.Spiral(size, new Color(0.68f, 0.44f, 0.24f), 3);

            // La espiral en plateado lunar: una gravedad que enrosca.
            case SpecialAbilityType.CentroEclipseLunar:
                return QuickShopIconFactory.Spiral(size, new Color(0.72f, 0.74f, 0.86f), 3);

            // Y el eco, en el mismo plateado: ondas concentricas, que es el
            // dibujo universal de algo que vuelve. Mismo color que el Eclipse a
            // proposito — las dos son de la Luna, y eso se tiene que ver.
            case SpecialAbilityType.CentroEcoLunar:
                return QuickShopIconFactory.Ripple(size, new Color(0.82f, 0.85f, 0.95f));
            case SpecialAbilityType.CentroYoYo:
                return QuickShopIconFactory.Spiral(size, new Color(0.45f, 0.88f, 1f), 2);

            // La estrella dorada sobre su halo. Es el unico icono de la tira
            // que trae su propio dibujo completo en vez de pedirle una forma a
            // una fabrica generica: las cinco estrellas de la habilidad ya se
            // generan con una formula propia (ver `SunNinjaArt`), asi que el
            // icono sale de ahi y no de un segundo dibujo que habria que
            // mantener parecido a mano.
            case SpecialAbilityType.NinjaDelSol: return SunNinjaArt.Icon(size);

            // El acero del escudo: gris azulado, el unico frio de la tira.
            case SpecialAbilityType.Escudo:
                return AbilityIconFactory.Shield(size, new Color(0.62f, 0.72f, 0.85f));

            default: return null;
        }
    }
}
