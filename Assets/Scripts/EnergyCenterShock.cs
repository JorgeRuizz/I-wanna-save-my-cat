using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// De qué está hecho cada Centro de Energía. Hoy hay uno solo.
///
/// ====================== POR QUE UN TIPO Y NO UN `if` ======================
///
/// Se pidió que el yo-yo agregue un ataque extra "dependiendo de cuál sea el
/// centro de energía conectado", con el de TIERRA —el que emana
/// electricidad— como el primero. Eso no es una habilidad: es una familia,
/// una por Centro, y el plan de largo plazo ya tiene anotados los siete
/// (ver `largo_plazo.md`).
///
/// Escrito como un `if (esElDeTierra)` habría que desarmarlo al agregar el
/// segundo. Escrito como un tipo, el segundo es un valor más y un `case`.
/// Los otros seis NO se inventan acá: se agregan cuando se decida qué trae
/// cada uno, que es justamente lo que `largo_plazo.md` dice que falta.
/// </summary>
public enum EnergyCenterKind
{
    /// <summary>El de tierra: emana electricidad. Es el único que hay, y por
    /// eso es el valor por omisión.</summary>
    Tierra,
}

/// <summary>
/// El ataque extra del yo-yo: después del golpe, el enemigo queda
/// electrificado y el chispazo se contagia a los de al lado.
///
/// ====================== TIENE QUE SER DEBIL, Y ESO ES EL DISEÑO ======================
///
/// El yo-yo NO TIENE ENFRIAMIENTO: sale con cada dagazo al Centro, y pegarle
/// al Centro es gratis. Cualquier efecto que valga la pena por sí solo
/// convierte el juego en "dale al Centro y mirá" — pedido textual: "si lo
/// dejamos muy fuerte podrán pasarse el juego con el puro yoyo y ese no es
/// el objetivo".
///
/// Así que los números son chicos a propósito, y la vara con la que se
/// eligieron está medida en `Tools/sim_yoyo_electrico.py`: con el yo-yo solo
/// y sin usar nada más, una ronda NO se puede limpiar. Si algún día se
/// puede, está demasiado fuerte.
///
/// ====================== Y AHORA LA MEJORA LO ESCALA TODO ======================
///
/// Pedido del lote 9: el daño, el tiempo paralizado y el tope de contagio
/// tienen que subir con la mejora del Lazo (de 3 a 8 afectados). Eso cabe
/// dentro de la vara por dos contras que el mismo pedido trae: el contagio
/// solo salta entre cuerpos CASI TOCANDOSE (ver `ChainRange`) y la cadena se
/// apaga mientras se propaga (ver `HopFalloff`).
///
/// ====================== Y SE REUSA TODO ======================
///
/// - EL CONTAGIO es el mismo de la Flecha de Rayo: se arma una lista de
///   saltos y la dibuja `LightningBoltFx.PlayChain`, que además aplica el
///   daño salto por salto para que se vea propagarse. No hay un segundo
///   rayo eléctrico con reglas propias.
/// - LA PARALISIS es `GoblinAI.ApplyFreeze`, el mismo "frena y se queda
///   tieso" de la Ventisca y la Flecha de Hielo. Lo que cambia es la
///   duración: acá son décimas, no los casi diez segundos del hielo.
/// - LA MEJORA sale de `AbilityUpgradeRegistry`, no de un contador nuevo.
/// </summary>
public static class EnergyCenterShock
{
    // ====================== LOS NUMEROS ======================
    //
    // Chicos, y la comparación es la que los justifica: la Flecha de Rayo
    // salta 3.5 losas con el daño del arco entero, y el hielo congela casi
    // diez segundos. Esto hace una fracción de las dos cosas, y a cambio no
    // cuesta nada.

    /// <summary>El daño del primer chispazo, el del que recibió el golpe.
    ///
    /// ====================== ESTO CORRIGE AL LOTE 7, Y A PEDIDO ======================
    ///
    /// En el lote 7 lo dejé PLANO en 1, porque el barrido mostraba que
    /// escalarlo convertía al chispazo en el ataque principal: se multiplica
    /// por cuántos toca, así que con tres contagios y 3 de daño aportaba el
    /// 75% del daño del yo-yo y con el yo-yo solo se limpiaba una ronda.
    ///
    /// El pedido nuevo es explícito en la otra dirección: "debe aumentar
    /// intensidad del choque eléctrico tanto en daño como en tiempo
    /// paralizado, con límite de cuánto se puede contagiar también
    /// mejorable, que empiece en 3 y termine hasta 8 enemigos afectados".
    ///
    /// Las dos cosas se cumplen a la vez porque el pedido trae además las dos
    /// contras: el alcance del contagio ("muy cerquita uno del otro") y —de
    /// acá— que la cadena se APAGUE mientras se propaga. Ocho enemigos
    /// afectados no son ocho veces el daño: son este número en el primero y
    /// cada vez menos hacia el final. Medido en
    /// `Tools/sim_yoyo_electrico.py` contra la misma vara del lote 7: con el
    /// yo-yo solo, la ronda más dura NO se limpia.</summary>
    private const int BaseDamage = 1;

    /// <summary>Cuánto sube ese daño por nivel. Al tope son 2: el doble que
    /// antes.
    ///
    /// Dos y no más, y el techo lo puso el barrido: a 3 en el primero, la
    /// cadena entera suma más de lo que pega el propio tirón del yo-yo y la
    /// ronda más dura se limpia sola. Ver el comentario de arriba.</summary>
    private const float DamagePerLevel = 0.2f;

    /// <summary>Lo que pierde el chispazo en cada salto.
    ///
    /// ES EL MISMO MECANISMO DE LA FLECHA DE RAYO, que ya se propaga
    /// "perdiendo daño en cada salto" (`Arrow.lightningDamageFalloff`, que
    /// también vale 1). No se inventa nada: se reusa, igual que el dibujo de
    /// la cadena y la parálisis.
    ///
    /// Y es lo que hace posible subir el daño sin romper la vara. También se
    /// lee bien: un taser quema donde pega y lo que salta es lo que
    /// queda.</summary>
    private const int HopFalloff = 1;

    /// <summary>A cuántos toca en total, CONTANDO al que recibió el golpe.
    ///
    /// "Que empiece en 3 y termine hasta 8 enemigos afectados" — textual del
    /// pedido, y el tope coincide con el de la Flecha de Rayo
    /// (`Arrow.lightningMaxChains`, también 8). Con cinco niveles de mejora,
    /// uno más por nivel da justo 3 → 8.</summary>
    private const int BaseAffected = 3;
    private const int AffectedPerLevel = 1;

    /// <summary>Lo que dura la tensión, en segundos. Es un RANGO sorteado y
    /// no un número fijo — pedido así ("por rango aleatorio dependiendo de
    /// la mejora"). Estos son los extremos en el nivel 0.</summary>
    private static readonly Vector2 BaseStun = new Vector2(0.18f, 0.35f);

    /// <summary>Cuánto se estira ese rango por nivel. Al tope son de 0.53 a
    /// 0.70 s: todavía por debajo de un segundo, que es el límite entre
    /// "trastabilló" y "no se puede mover".
    ///
    /// Subió de 0.05 a 0.07 por el mismo pedido: el tiempo paralizado
    /// también tenía que escalar más.</summary>
    private const float StunPerLevel = 0.07f;
    private const float StunMaxSeconds = 0.9f;

    /// <summary>Hasta dónde salta el chispazo.
    ///
    /// ====================== CASI TOCANDOSE ======================
    ///
    /// Pedido: los enemigos "deben estar muy cerquita uno del otro para
    /// contagiar, a diferencia de la electricidad del rayo que es mayor:
    /// esta se contagia casi cuando la colisión está por darse".
    ///
    /// Y eso se puede escribir con los números del juego en vez de a ojo. El
    /// collider del goblin mide 0.16 de radio y su prefab lo escala 2, o sea
    /// 0.32: dos goblins se tocan cuando sus centros están a 0.64.
    /// `Physics2D.OverlapCircleNonAlloc` detecta por SOLAPAMIENTO, así que el
    /// alcance real entre centros es este número más ese radio: 0.72. Ocho
    /// centésimas más que tocarse — literalmente "la colisión está por
    /// darse".
    ///
    /// Y la diferencia con el rayo es la que el pedido pide: la Flecha de
    /// Rayo salta 3.5, casi cinco veces más.
    ///
    /// EL BARRIDO ENCONTRO UN ESCALON ACA, no una pendiente: a 0.30 el
    /// alcance efectivo (0.62) queda POR DEBAJO de lo que dos cuerpos pueden
    /// acercarse, así que no contagia nunca; a 0.40 contagia a 4 de 8 en
    /// promedio. No hay valor intermedio útil, y por eso es este.</summary>
    private const float ChainRange = 0.4f;

    private static readonly Color Core = new Color(0.85f, 0.95f, 1f);
    private static readonly Color Glow = new Color(0.45f, 0.78f, 1f, 0.65f);
    private static readonly Color Sparks = new Color(0.6f, 0.88f, 1f);

    private static readonly Collider2D[] buffer = new Collider2D[24];

    /// <summary>El golpe del yo-yo acaba de pegarle a alguien.
    ///
    /// Acá es donde se bifurca la familia: cada Centro trae lo suyo. Hoy hay
    /// uno, y el `switch` existe para que el segundo no obligue a tocar nada
    /// más que esta función.</summary>
    public static void OnYoYoHit(Health victim, Vector2 at, EnergyCenterKind kind)
    {
        if (victim == null || victim.CurrentHealth <= 0) return;

        switch (kind)
        {
            case EnergyCenterKind.Tierra:
                Electrify(victim, at);
                break;
        }
    }

    /// <summary>El del Centro de tierra: taser y contagio.</summary>
    private static void Electrify(Health victim, Vector2 at)
    {
        int level = Mathf.Clamp(
            AbilityUpgradeRegistry.GetLevel(SpecialAbilityType.EnergiaEstatica),
            0, AbilityUpgradeRegistry.MaxLevel);

        // El primer chispazo, y a cuántos llega en total contando a ese.
        int damage = Mathf.Max(1,
            Mathf.RoundToInt(BaseDamage + DamagePerLevel * level));
        int affected = BaseAffected + AffectedPerLevel * level;

        // ====================== LA CADENA, IGUAL QUE LA FLECHA DE RAYO ======================
        //
        // Se arma la lista de saltos y el daño lo aplica `PlayChain` salto
        // por salto, no de golpe: eso es lo que deja VER cómo se propaga, y
        // es la mitad del pedido ("se contagia a los alrededores").
        List<LightningHop> hops = new List<LightningHop>();
        HashSet<Health> already = new HashSet<Health>();

        Health current = victim;
        Vector2 currentAt = at;

        for (int i = 0; i < affected && current != null; i++)
        {
            // Se apaga al propagarse. Ver `HopFalloff`: ocho afectados no
            // son ocho veces el daño.
            int hopDamage = Mathf.Max(1, damage - HopFalloff * i);

            hops.Add(new LightningHop(current, currentAt, hopDamage));
            already.Add(current);

            Tense(current, level);

            Health next = NearestUnhit(currentAt, already);
            if (next == null) break;

            current = next;
            currentAt = next.transform.position;
        }

        LightningBoltFx.PlayChain(hops, Core, Glow, 0.08f, 5, 0.035f, Sparks,
            "Centro de Tierra", playHitSound: false);
    }

    /// <summary>Lo deja tieso un rato corto.
    ///
    /// SE REUSA EL CONGELAMIENTO y no se inventa un aturdimiento: es el mismo
    /// "frena y se queda quieto" que ya tienen la Ventisca y la Flecha de
    /// Hielo (`GoblinAI.ApplyFreeze`), y un segundo sistema de parálisis
    /// serían dos reglas para lo mismo.
    ///
    /// La rampa es casi cero porque un taser no va frenando: tensa de golpe.
    /// El hielo sí usa rampa larga, que es lo que lo hace leerse como frío.</summary>
    private static void Tense(Health target, int level)
    {
        if (target == null) return;

        GoblinAI goblin = target.GetComponent<GoblinAI>();
        if (goblin == null) goblin = target.GetComponentInParent<GoblinAI>();
        if (goblin == null) return;

        float low = BaseStun.x + StunPerLevel * level;
        float high = BaseStun.y + StunPerLevel * level;

        float seconds = Mathf.Min(StunMaxSeconds, Random.Range(low, high));

        goblin.ApplyFreeze(0.02f, seconds);
    }

    /// <summary>El goblin vivo más cercano al que este chispazo todavía no
    /// tocó. Mismo criterio que la Flecha de Rayo, con un alcance mucho más
    /// corto.</summary>
    private static Health NearestUnhit(Vector2 from, HashSet<Health> already)
    {
        int count = Physics2D.OverlapCircleNonAlloc(from, ChainRange, buffer);

        Health best = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = buffer[i];
            buffer[i] = null;
            if (hit == null) continue;

            GoblinAI goblin = hit.GetComponent<GoblinAI>();
            if (goblin == null) goblin = hit.GetComponentInParent<GoblinAI>();

            // Los aliados convertidos y los que se están domando NO, igual
            // que en el golpe que disparó esto: el chispazo es del jugador.
            if (goblin == null || !goblin.isActiveAndEnabled
                || goblin.IsConvertedAlly || goblin.IsBeingTamed) continue;

            Health health = goblin.GetComponent<Health>();
            if (health == null || health.CurrentHealth <= 0) continue;
            if (already.Contains(health)) continue;

            float distance = ((Vector2)health.transform.position - from).sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            best = health;
        }

        return best;
    }
}
