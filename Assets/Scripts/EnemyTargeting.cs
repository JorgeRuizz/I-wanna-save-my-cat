using UnityEngine;

/// <summary>
/// Punto único para que las habilidades OFENSIVAS del jugador (área al
/// azar, homing/focus, etc.) decidan "¿esto es un enemigo válido para
/// dañar?" — antes cada habilidad chequeaba `GetComponent&lt;GoblinAI&gt;()`
/// por su cuenta, lo que dejaba afuera sin querer a las Grietas
/// (`SpawnPointObjective`): no son GoblinAI, son un tipo de objetivo aparte
/// (con su propio Health) que antes solo podía recibir daño DIRECTO
/// (flecha/daga encima, ya genérico vía Health) pero no de ninguna
/// habilidad de área ni de las que buscan blanco solas.
///
/// Las Grietas NO implementan IKnockbackable (no tiene sentido empujar un
/// portal) ni reaccionan a Congelar/Ralentizar (no se mueven) — por eso
/// esto NO las suma a FreezeOnHitSystem/EnergyCenterSlowField ni al
/// Vórtice (que además de dañar, ARRASTRA al enemigo en espiral — un
/// mecanismo que asume algo que se puede mover, no tiene sentido para un
/// portal fijo). Esto es a propósito solo para DAÑO de área/homing.
/// </summary>
public static class EnemyTargeting
{
    /// <summary>Devuelve el Health de este collider SOLO si es un
    /// objetivo ofensivo válido y con vida (un GoblinAI vivo, o una Grieta
    /// viva) — null si no (paredes, props sin vida, el jugador mismo,
    /// etc.). Reemplaza al viejo "GetComponent&lt;GoblinAI&gt;() == null
    /// → continue" de cada habilidad.</summary>
    public static Health GetHealth(Component hit)
    {
        GoblinAI goblin = hit.GetComponent<GoblinAI>();
        if (goblin != null)
        {
            // Una serpiente a la que le estan tocando la flauta ya cuenta como
            // propia (ver `GoblinAI.IsBeingTamed`): no se la apunta ni la
            // alcanzan los efectos de area del jugador. Un flechazo perdido a
            // mitad del rito mataria justo a la que el jugador acaba de elegir.
            if (goblin.IsBeingTamed) return null;

            // UN ALIADO CONVERTIDO POR UNA FLECHA DE LUZ TAMPOCO ES BLANCO.
            //
            // Este metodo es el unico lugar donde todo lo del jugador —la daga
            // automatica del Centro, las explosiones, el hielo, el rayo—
            // pregunta "esto es un enemigo valido". Como la conversion no
            // cambia ni el componente ni el tag, el aliado seguia contestando
            // que si: el Centro de Energia se ponia a apunalar al mismo
            // enemigo que el jugador acababa de pasarse a su bando.
            if (goblin.IsConvertedAlly) return null;

            Health health = hit.GetComponent<Health>();
            return (health != null && health.CurrentHealth > 0) ? health : null;
        }

        SpawnPointObjective rift = hit.GetComponent<SpawnPointObjective>();
        if (rift != null && rift.IsAlive)
        {
            return hit.GetComponent<Health>();
        }

        // LA JAULA DEL GATO ATRAPADO tambien cuenta como blanco.
        //
        // EL BUG QUE ARREGLA: las flechas explosivas no le hacian NADA. Un
        // flechazo directo si le pegaba (tiene `Health` y collider no-trigger),
        // pero la explosion recorre a sus victimas con este metodo, y aca solo
        // se reconocian goblins y Grietas — asi que la onda expansiva pasaba
        // por encima de la jaula como si no existiera. Lo mismo el rayo
        // encadenado, que busca su proximo salto por la misma via.
        //
        // Y ESO ULTIMO ES UN REGALO TEMATICO: una reja de hierro conduce la
        // electricidad, asi que el rayo saltando a la jaula se lee solo.
        //
        // Lo que NO entra por aca, y esta bien que no entre: el Vortice (lleva
        // su propio registro de `GoblinAI`) y la Ventisca (busca `GoblinAI`
        // directo). Un vortice que mata al instante convertiria una jaula de
        // 120 de vida en un tramite, y el punto de la jaula es justamente
        // elegir CUANDO romperla.
        // LOS ESCARABAJOS DE LAS GRIETAS TAMBIEN SON ENEMIGOS.
        //
        // EL BUG QUE ARREGLA: ninguna habilidad del jugador los veia. Los
        // Orbes Orbitales les pasaban por encima, las explosiones no los
        // tocaban, el rayo no saltaba a ellos — porque todas preguntan por
        // aca y aca solo se reconocian goblins, Grietas y la jaula. El
        // escarabajo no es un `GoblinAI` (tiene su propio cerebro, ver
        // `RiftScarab`), asi que caia por el agujero entre las dos ramas.
        //
        // VA EN EL EMBUDO Y NO EN CADA HABILIDAD, que es el motivo por el que
        // este metodo existe: arreglarlo en los Orbes habria dejado al rayo,
        // al hielo, a la daga del Centro y a las explosiones igual de ciegas,
        // y a la proxima habilidad tambien.
        //
        // Y RESPETA EL BANDO: un escarabajo convertido por una Flecha de Luz
        // deja de ser blanco, igual que un goblin convertido. Su propio
        // `IsHostile` ya contesta las dos cosas (vivo y enemigo).
        RiftScarab scarab = hit.GetComponent<RiftScarab>();
        if (scarab != null)
        {
            if (!scarab.IsHostile) return null;

            Health scarabHealth = hit.GetComponent<Health>();
            return (scarabHealth != null && scarabHealth.CurrentHealth > 0) ? scarabHealth : null;
        }

        TrappedCat cage = hit.GetComponent<TrappedCat>();
        if (cage != null)
        {
            Health cageHealth = hit.GetComponent<Health>();
            return (cageHealth != null && cageHealth.CurrentHealth > 0) ? cageHealth : null;
        }

        return null;
    }

    /// <summary>Atajo para el patrón más común (habilidades que reciben un
    /// Collider2D de un OverlapCircle/OverlapCircleAll).</summary>
    public static Health GetHealth(Collider2D hit)
    {
        return GetHealth((Component)hit);
    }

    /// <summary>Lo mismo que `GetHealth`, pero contando TAMBIEN las cajas de
    /// botin.
    ///
    /// ====================== POR QUE NO VA ADENTRO DE `GetHealth` ======================
    ///
    /// Porque `GetHealth` no contesta "a quien puedo danar": contesta "esto
    /// es un enemigo valido". Lo usan tambien los que ELIGEN blanco —la daga
    /// automatica del Centro, el rayo encadenado buscando su proximo salto,
    /// la punteria de los meteoritos dirigidos—, y meter las cajas ahi los
    /// pondria a perseguir cajas en vez de enemigos.
    ///
    /// Asi que son dos preguntas distintas y hay dos metodos. Este es el de
    /// "golpe de area que ademas revienta lo que haya en el medio".
    ///
    /// ====================== Y POR QUE ES UN METODO Y NO UNA COPIA ======================
    ///
    /// Porque ya habia una: `FlyingAxesAbility` resolvia la caja a mano antes
    /// de preguntar por aca. Al pedir que los meteoritos hicieran lo mismo,
    /// la copia iba a ser la segunda y la tercera. Ahora las hachas y los dos
    /// meteoritos del jugador salen de la misma linea.
    ///
    /// SE PREGUNTA POR LA CAJA PRIMERO: su `Collider2D` puede estar en un
    /// hijo, asi que se sube con `GetComponentInParent` — un `GetComponent` a
    /// secas se la perderia.</summary>
    public static Health GetHealthIncludingCrates(Component hit)
    {
        if (hit == null) return null;

        BreakableCrate crate = hit.GetComponentInParent<BreakableCrate>();
        if (crate != null)
        {
            Health crateHealth = crate.GetComponent<Health>();
            return (crateHealth != null && crateHealth.CurrentHealth > 0)
                ? crateHealth
                : null;
        }

        return GetHealth(hit);
    }

    /// <summary>Como `GetHealth`, pero en dificultad DIFICIL incluye tambien al
    /// Centro de Energia.
    ///
    /// EXISTE APARTE Y NO ES UN PARAMETRO MAS PORQUE SON DOS PREGUNTAS
    /// DISTINTAS. `GetHealth` responde "a quien le APUNTO", y el Centro nunca
    /// debe entrar ahi: una habilidad que se pone a buscar al Centro como
    /// objetivo seria un sinsentido, elegiria atacar lo que el jugador defiende.
    /// Esta responde "a quien LASTIMA esto que ya exploto aca", que con fuego
    /// amigo prendido si incluye al Centro.
    ///
    /// La usan los efectos de area de las flechas (la explosion y el salto del
    /// rayo). Sin ella, en dificil el flechazo directo si danaba al Centro pero
    /// una explosiva reventada a su lado no — la misma flecha con dos reglas
    /// distintas segun donde pegara.</summary>
    public static Health GetDamageableHealth(Collider2D hit)
    {
        Health health = GetHealth((Component)hit);
        if (health != null) return health;

        if (!GameDifficulty.FriendlyFireOnEnergyCenter) return null;
        if (!hit.CompareTag("EnergyCenter")) return null;

        Health center = hit.GetComponent<Health>();
        return (center != null && center.CurrentHealth > 0) ? center : null;
    }

    /// <summary>Aplica el empujón solo si el objetivo puede recibirlo (ver
    /// IKnockbackable) — las Grietas no lo implementan, así que esto no
    /// hace nada con ellas en vez de tirar una excepción o un cast
    /// inválido.</summary>
    public static void ApplyKnockbackIfPossible(Component hit, Vector2 velocity, float duration)
    {
        IKnockbackable knockbackable = hit.GetComponent<IKnockbackable>();
        if (knockbackable != null) knockbackable.ApplyKnockback(velocity, duration);
    }
}
