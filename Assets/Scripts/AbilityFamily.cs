using UnityEngine;

/// <summary>
/// A qué familia pertenece cada habilidad, y de qué color es esa familia.
///
/// ====================== EL COLOR HACE EL TRABAJO DE LEER ======================
///
/// Con tres cartas al lado (ver `AbilityCardFactory`), lo primero que el ojo
/// resuelve es el color, mucho antes que el texto. Si rojo siempre pega,
/// verde siempre aguanta y ámbar siempre corre, el jugador compara las tres
/// opciones antes de leer una sola palabra — y leer es lo que hace que una
/// pantalla de elección se sienta lenta.
///
/// Por eso las familias son POCAS y bien distintas entre sí. Con diez
/// categorías el color dejaría de agrupar nada: serían diez tonos que hay
/// que aprender, que es peor que no tener ninguno.
///
/// ====================== Y VIVE EN UN SOLO LADO ======================
///
/// Son treinta y siete habilidades. Repartir el color entre quien las
/// dibuja, quien las vende y quien las sortea sería garantizar que la misma
/// habilidad salga de un color distinto en cada pantalla.
/// </summary>
public static class AbilityFamily
{
    public struct Entry
    {
        public string Name;

        /// <summary>El color del marco (el más oscuro), el del fondo de la
        /// ilustración y el de la banda del nombre.</summary>
        public Color Deep;
        public Color Main;
        public Color Light;
    }

    private static Entry Make(string name, float r, float g, float b)
    {
        Color main = new Color(r, g, b);

        return new Entry
        {
            Name = name,
            Deep = main * 0.42f,
            Main = main,

            // La banda del nombre es el MISMO color aclarado, no otro: dos
            // colores distintos en la misma carta la parten en dos.
            Light = Color.Lerp(main, Color.white, 0.28f),
        };
    }

    private static readonly Entry Combat = Make("COMBATE", 0.72f, 0.16f, 0.18f);
    private static readonly Entry Survival = Make("SUPERVIVENCIA", 0.24f, 0.58f, 0.28f);
    private static readonly Entry Mobility = Make("MOVILIDAD", 0.78f, 0.58f, 0.16f);
    private static readonly Entry Companions = Make("COMPAÑEROS", 0.18f, 0.52f, 0.56f);
    private static readonly Entry Center = Make("EL CENTRO", 0.20f, 0.42f, 0.74f);
    private static readonly Entry Fortune = Make("FORTUNA", 0.48f, 0.24f, 0.68f);

    public static Entry Of(SpecialAbilityType type)
    {
        switch (type)
        {
            // ---- lo que acompaña y pelea por vos ----
            case SpecialAbilityType.VampiroAcompanante:
            case SpecialAbilityType.Cobra:
            case SpecialAbilityType.Cetro:
            case SpecialAbilityType.Sombra:
                return Companions;

            // ---- lo que te mantiene vivo ----
            case SpecialAbilityType.VaritaDeCuracion:
            case SpecialAbilityType.AuraDeEspinas:
            case SpecialAbilityType.TrampasAlMorir:
            case SpecialAbilityType.Desvio:
                return Survival;

            // Renacer es supervivencia pura: no pega, no mueve, solo te
            // devuelve al piso.
            case SpecialAbilityType.RenacerAutomatico:
            case SpecialAbilityType.Escudo:
                return Survival;

            // ---- lo que te mueve ----
            case SpecialAbilityType.Dash:
            case SpecialAbilityType.EnergiaEstatica:
                return Mobility;

            // ---- la suerte y el botín ----
            case SpecialAbilityType.ImanDeLoot:
            case SpecialAbilityType.DadosDeLaSuerte:
                return Fortune;

            // ---- todo lo que es del Centro de Energía ----
            case SpecialAbilityType.CentroDagaAutomatica:
            case SpecialAbilityType.CentroVampiroGuardia:
            case SpecialAbilityType.CentroBarreraDeEspinas:
            case SpecialAbilityType.CentroGolpeCongelante:
            case SpecialAbilityType.CentroContragolpeElectrico:
            case SpecialAbilityType.CentroCampoDeRalentizacion:
            case SpecialAbilityType.CentroEsquiva:
            case SpecialAbilityType.CentroEclipseLunar:
            case SpecialAbilityType.CentroEcoLunar:
            case SpecialAbilityType.CentroYoYo:
                return Center;

            // ---- y por defecto, pegar ----
            //
            // La mayoría de las habilidades son ataques, así que es el caso
            // que menos casos necesita escribir. Y si mañana alguien agrega
            // una sin clasificar, caer en COMBATE es el error más barato:
            // casi siempre va a ser cierto.
            default:
                return Combat;
        }
    }
}
