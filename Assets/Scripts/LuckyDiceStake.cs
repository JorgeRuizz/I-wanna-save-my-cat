using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Qué hay tirado en el piso para apostar y cuánto vale cada cosa.
///
/// SE APUESTA LO QUE ESTÁ EN EL SUELO, no lo que ya recogiste. Esa es la regla
/// que le da sentido a la habilidad: los Dados no son una ruleta con tu
/// cartera, son una forma de convertir lo que ibas a juntar igual en otra cosa
/// — a cambio de poder quedarte sin nada. Por eso apagar el Imán de Loot pasa
/// a importar (ver `LuckyDiceAbility`): con el imán encendido no hay nada en el
/// piso, porque todo se te vino encima.
///
/// LAS LLAVES NO SE APUESTAN NUNCA, y esto no es negociable. Una llave perdida
/// deja la puerta de salida imposible de abrir y el piso sin final: es el
/// estado imposible más caro que este juego puede producir. No está excluida
/// por una lista de "cosas que conviene no apostar" sino por el filtro de
/// `Gather`, para que ninguna apuesta futura pueda incluirla por descuido.
///
/// CÓMO SE VALORA UNA HABILIDAD FRENTE A ENERGÍA. Una habilidad tirada en el
/// piso vale `AbilityValue` de energía, y es un número fijo y declarado, no un
/// cálculo. Podría intentarse algo más fino —cuánto cuesta mejorarla, cuántas
/// tienes ya— pero el jugador tiene que poder mirar la mesa y entender en dos
/// segundos qué está arriesgando, y "una habilidad son 150" se entiende; "una
/// habilidad vale según cuántas tengas" no se entiende nunca.
/// </summary>
public static class LuckyDiceStake
{
    /// <summary>Hasta dónde mira. Lo que esté más lejos que esto no entra: el
    /// jugador tiene que poder VER lo que está apostando.</summary>
    public const float GatherRadius = 9f;

    /// <summary>LOS VALORES SE FUERON A `LootValue`, y con ellos la regla de
    /// qué se puede apostar.
    ///
    /// Vivían acá como dos constantes sueltas (`AbilityValue` y
    /// `ArrowPackValue`), y eso tenía dos problemas: una habilidad valía lo
    /// mismo la tuvieras o no —cuando recogerla hace cosas muy distintas en
    /// cada caso— y las flechas de Luz valían igual que las corrientes. Ahora
    /// hay una sola tabla y la consulta todo el que valore loot.</summary>
    private static int ValueOf(PickupBase pickup)
    {
        return LootValue.Of(pickup);
    }

    public class Item
    {
        public PickupBase Pickup;
        public string Name;
        public int Value;
        public bool IsAbility;

        /// <summary>El dibujo y el color del objeto, copiados al tomar la
        /// fotografía. Ver `Describe`: hacen falta DESPUÉS de que el objeto se
        /// destruya, para la animación de absorción.</summary>
        public Sprite Icon;
        public Color IconTint;

        /// <summary>Dónde estaba. Es desde donde sale volando al perder, y
        /// dónde se multiplica al ganar.</summary>
        public Vector2 Position;

        // ====================== PREMIOS QUE NO ESTAN EN EL PISO ======================
        //
        // Hasta acá todo lo apostable era un objeto del mundo: una moneda o
        // una habilidad tiradas en el suelo. Pero los premios de la ruleta de
        // huevos (`EggRouletteReward`) no existen como objeto — se otorgan
        // directo, sumando energía o desbloqueando la habilidad.
        //
        // Sin esto, apostarlos habría "ganado" y pagado NADA: `Multiply`
        // clona el `Pickup`, y con `Pickup` en null no clona nada. Un fallo
        // silencioso, que es la peor forma de fallar.
        //
        // Con `GrantCopies` el premio abstracto sabe cobrarse solo. Y al
        // PERDER no hace falta nada: estos premios todavía no se habían
        // otorgado, así que no otorgarlos ES perderlos.
        public System.Action<int> GrantCopies;

        /// <summary>True si el objeto todavía existe en el mundo. Un objeto
        /// recogido o destruido entre la fotografía y el resultado deja de
        /// contar, en vez de cobrarse o pagarse dos veces.
        ///
        /// Un premio abstracto siempre "está": no hay nada que se le pueda
        /// haber recogido del piso mientras tanto.</summary>
        public bool StillThere => Pickup != null || GrantCopies != null;

        /// <summary>Si ESTE objeto entra en la apuesta.
        ///
        /// ====================== ARRANCA EN TRUE ======================
        ///
        /// Porque "Apostar todo el loot" sigue siendo la jugada normal y tiene
        /// que seguir siendo la de un clic: abrir la mesa y darle a girar
        /// apuesta todo, igual que antes. Deseleccionar es lo que se agregó, no
        /// seleccionar.
        ///
        /// Las llaves y los objetos de progresión NO necesitan una bandera
        /// propia: `Describe` ya los deja fuera de la lista por TIPO (ver
        /// `LootValue`), así que ni siquiera llegan acá para poder marcarse.
        /// Lo no apostable no es "no seleccionable", es inexistente para la
        /// mesa — que es más difícil de romper.</summary>
        public bool Selected = true;
    }

    /// <summary>Todo lo apostable alrededor del jugador, de lo más valioso a lo
    /// menos.</summary>
    public static List<Item> Gather(Vector2 from)
    {
        List<Item> found = new List<Item>();

        PickupBase[] all = Object.FindObjectsOfType<PickupBase>();
        for (int i = 0; i < all.Length; i++)
        {
            PickupBase pickup = all[i];
            if (pickup == null) continue;
            if (Vector2.Distance(from, pickup.transform.position) > GatherRadius) continue;

            Item item = Describe(pickup);
            if (item != null) found.Add(item);
        }

        found.Sort((a, b) => b.Value.CompareTo(a.Value));
        return found;
    }

    /// <summary>La ficha de un objeto del piso, o null si no se puede apostar.
    ///
    /// LO QUE NO VALE NADA NO ENTRA, y eso cubre de una sola vez las llaves (que
    /// `LootValue` rechaza por TIPO, no por nombre ni sprite), los tipos de
    /// pickup que nadie valoró todavía, y las habilidades que ya están al tope
    /// de mejora —recoger una de esas no hace nada, así que apostarla no
    /// arriesga nada.</summary>
    private static Item Describe(PickupBase pickup)
    {
        int value = ValueOf(pickup);
        if (value <= 0) return null;

        // NI SE APUESTA NI SE DETECTA lo que esta bajo la niebla de una zona
        // oscura. Devolver null acá cubre las dos cosas de una vez: `Gather`
        // lo descarta, así que no aparece en la mesa, no suma al valor
        // apostado y la previsualización no lo dibuja.
        //
        // Es la misma puerta por la que ya salen las llaves: el filtro vive
        // en un solo lugar y nadie más tiene que acordarse.
        if (pickup.UnderDarkFog) return null;

        SpriteRenderer renderer = pickup.GetComponentInChildren<SpriteRenderer>();

        return new Item
        {
            Pickup = pickup,
            Name = LootValue.NameOf(pickup),
            Value = value,
            IsAbility = pickup is AbilityPickup,

            // SE GUARDA EL SPRITE Y NO SE BUSCA DESPUÉS. La animación de
            // absorción necesita dibujar lo que el jugador está perdiendo, y
            // para entonces el objeto ya se destruyó: buscarlo tarde sería
            // buscarlo en un GameObject que ya no existe.
            Icon = renderer != null ? renderer.sprite : null,
            IconTint = renderer != null ? renderer.color : Color.white,
            Position = pickup.transform.position,
        };
    }

    /// <summary>Solo los que el jugador dejó marcados. Es la lista con la que
    /// trabajan la ganancia, la pérdida y la previsualización: todo lo que la
    /// apuesta toca pasa por acá, así que no hay forma de que un objeto no
    /// seleccionado se cuele en una de las tres.</summary>
    public static List<Item> SelectedOnly(List<Item> items)
    {
        List<Item> picked = new List<Item>();

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null && items[i].Selected) picked.Add(items[i]);
        }

        return picked;
    }

    public static int SelectedValue(List<Item> items)
    {
        int total = 0;

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null && items[i].Selected) total += items[i].Value;
        }

        return total;
    }

    public static int TotalValue(List<Item> items)
    {
        int total = 0;
        for (int i = 0; i < items.Count; i++) total += items[i].Value;

        return total;
    }

    /// <summary>Se lleva del piso lo apostado. SOLO SE LLAMA AL TIRAR LOS
    /// DADOS, nunca al abrir la mesa: mientras el jugador está mirando las
    /// opciones todavía no apostó nada, y cerrar sin jugar tiene que dejar todo
    /// exactamente como estaba.
    ///
    /// Devuelve lo que de verdad se pudo consumir. Un objeto que ya no existe
    /// se saltea en vez de romper: es lo que evita cobrar por algo que no está
    /// (ver `LuckyDicePanel`, que vuelve a sumar sobre ESTE número y no sobre
    /// el que mostró).</summary>
    /// <summary>GANÓ: el loot se queda donde está y se multiplica.
    ///
    /// ====================== SE CLONA EL OBJETO, NO SE FABRICA UNO ======================
    ///
    /// Cada copia sale de `Instantiate` sobre el objeto apostado, así que es
    /// idéntica: la misma habilidad, el mismo tipo de flecha, el mismo valor de
    /// moneda, el mismo sprite. Es lo que el encargo pide cuando dice que la
    /// multiplicación tiene que conservar la identidad — y es además lo único
    /// que no puede equivocarse. Fabricar las copias a mano obligaría a un
    /// `switch` por tipo, y ese `switch` quedaría viejo el día que exista un
    /// tipo nuevo.
    ///
    /// ====================== NO SE PAGA EN ENERGÍA ======================
    ///
    /// Antes la victoria era `Currency.Add(pot * multiplicador)`: el jugador
    /// apostaba tres habilidades y ganaba monedas. Eso convertía los dados en
    /// una trituradora de loot con premio en metálico, y es justo lo contrario
    /// de lo pedido. Ahora gana MÁS DE LO MISMO.
    ///
    /// Devuelve cuántas copias se pusieron de verdad.</summary>
    public static int Multiply(List<Item> items, float multiplier)
    {
        // El multiplicador INCLUYE lo apostado (x3 = tienes el triple), así que
        // lo que hay que agregar es uno menos.
        int extraCopies = Mathf.Max(0, Mathf.RoundToInt(multiplier) - 1);
        if (extraCopies == 0) return 0;

        int placed = 0;

        for (int i = 0; i < items.Count; i++)
        {
            Item item = items[i];

            // Si desapareció entre la fotografía y el resultado, no se
            // multiplica: no se puede duplicar lo que ya no está.
            if (!item.StillThere) continue;

            // ---- el premio abstracto se cobra solo ----
            //
            // Y se cobra el multiplicador ENTERO, no uno menos: el objeto del
            // piso ya existe y solo hay que agregarle copias, pero esto
            // todavía no se otorgó nunca. Pagarle `extraCopies` le robaría
            // una.
            if (item.Pickup == null)
            {
                item.GrantCopies(Mathf.Max(1, Mathf.RoundToInt(multiplier)));
                placed++;
                continue;
            }

            for (int copy = 0; copy < extraCopies; copy++)
            {
                PickupBase clone = Object.Instantiate(item.Pickup,
                    ScatterAround(item.Position, copy), Quaternion.identity);

                if (clone == null) continue;

                // LAS COPIAS NO SE VAN VOLANDO SOLAS. `PickupBase` esparce el
                // botín recién creado hacia un destino propio, y con una pila
                // de copias eso las mandaría a las cuatro esquinas: quedan
                // donde se las pone, al lado del original.
                clone.CancelScatter();

                placed++;
            }
        }

        return placed;
    }

    /// <summary>Dónde se pone la copia número `index`: en un anillo alrededor
    /// del original, para que se vean varias y no una sola encimada.</summary>
    private static Vector2 ScatterAround(Vector2 origin, int index)
    {
        float angle = index * 2.39996f;        // ángulo áureo: no se alinean
        float radius = 0.35f + index * 0.12f;

        return origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
    }

    public static int Consume(List<Item> items)
    {
        int consumed = 0;

        for (int i = 0; i < items.Count; i++)
        {
            PickupBase pickup = items[i].Pickup;
            if (pickup == null) continue;

            consumed += items[i].Value;
            Object.Destroy(pickup.gameObject);
        }

        return consumed;
    }
}
