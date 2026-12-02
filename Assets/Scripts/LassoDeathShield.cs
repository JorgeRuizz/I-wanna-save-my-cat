using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Si el Lazo los tenía unidos cuando uno murió, el otro también queda a
/// salvo.
///
/// ====================== EL PEDIDO ======================
///
/// (L2-16) "La inmunidad debe compartirse entre jugador y Centro solo si,
/// inmediatamente antes de morir uno de ellos, el lazo eléctrico estaba
/// encendido y conectado físicamente al otro. Que el switch esté activado
/// pero el Centro fuera de rango/con la cuerda desconectada no cumple la
/// condición."
///
/// ====================== POR QUE ES UN ARCHIVO APARTE ======================
///
/// Son dos cosas distintas y conviene que se puedan leer por separado: QUIEN
/// merece el escudo —la regla del Lazo, que vive acá— y COMO se da —la
/// ventana de inmunidad, que ya existía y vive en `RespawnImmunity`.
///
/// Metida adentro de `RespawnImmunity`, la clase que hoy no sabe nada de
/// habilidades pasaría a saber de una. Metida adentro de los dos manejadores
/// de muerte, sería la misma regla escrita dos veces.
///
/// ====================== CUANDO SE PREGUNTA ======================
///
/// EN EL INSTANTE DE LA MUERTE Y NO DESPUES, que es lo que el pedido llama
/// "capturar el estado de conexión en el evento de muerte antes de que la
/// muerte, la retirada o una animación desconecte el lazo". El caso concreto
/// está a la vista en `EnergyCenterEffects.HandleDied`: lo primero que hace
/// es `FinishYoYo(true)` —"el Centro muerto no conserva cuerda"— así que
/// preguntar una línea más tarde ya sería preguntar por un lazo que la propia
/// muerte acaba de cortar.
///
/// ====================== Y LA PREGUNTA ES LA DEL JUEGO ======================
///
/// `StaticPullAbility.IsConnectedTo` es la API que ya contesta esto para el
/// libro del conocimiento (ver `KnowledgeBookPickup`), y contesta las tres
/// cosas juntas: el Lazo prendido y sin suspender, el Centro vivo, y el
/// Centro adentro del campo. No se mide distancia acá — medirla sería una
/// segunda definición de "conectado" que mañana diría otra cosa.
/// </summary>
public static class LassoDeathShield
{
    private static readonly List<EnergyCenterEffects> connected = new List<EnergyCenterEffects>();

    /// <summary>Lo llama el manejador de muerte del jugador, apenas se
    /// entera. Protege a TODOS los Centros que el Lazo tuviera agarrados:
    /// "el Centro" es uno solo en casi todos los pisos, pero donde hay dos la
    /// regla no tiene por qué elegir.</summary>
    public static void PlayerDied(Health playerHealth)
    {
        if (playerHealth == null) return;

        StaticPullAbility.CollectConnected(connected);

        for (int i = 0; i < connected.Count; i++)
        {
            EnergyCenterEffects center = connected[i];
            if (center == null) continue;

            RespawnImmunity.ShieldCompanion(center.GetComponent<Health>(), playerHealth);

            // Y SE VE. La inmunidad compartida ya existía, pero en pantalla no
            // pasaba nada: el jugador moría y el Centro seguía igual, así que
            // la regla era invisible y el escudo parecía un regalo porque sí.
            // Ahora el Centro estalla con el mismo reventón de su muerte —ver
            // `PlayBondedDeathBurst`, que es solo el dibujo— y lo que se lee
            // es que la cuerda les pasó la muerte a los dos.
            center.PlayBondedDeathBurst();
        }

        connected.Clear();
    }

    /// <summary>Lo llama el Centro al morir, ANTES de soltar su cuerda.</summary>
    public static void CenterDied(EnergyCenterEffects center, Health centerHealth)
    {
        if (center == null || centerHealth == null) return;

        if (!StaticPullAbility.IsConnectedTo(center)) return;

        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject == null) return;

        RespawnImmunity.ShieldCompanion(playerObject.GetComponent<Health>(), centerHealth);
    }
}
