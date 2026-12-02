using UnityEngine;

/// <summary>
/// Punto único donde se tira el dado del crítico — cualquier ataque del
/// jugador (flecha normal, flecha especial, daga, boomerang, meteoros, lo que
/// venga después) pasa su daño por acá antes de aplicarlo con
/// Health.TakeDamage. Así "Probabilidad de Crítico" (comprado en la tienda,
/// ver Shop.BuyCritChance) funciona para TODO sin que cada arma/habilidad
/// tenga que reimplementar su propia lógica de crítico.
///
/// A propósito NO incluye el daño por tiempo (veneno/fuego) — esos tics ya
/// golpean seguido solos y un crítico ahí se sentiría más como ruido que
/// como un golpe especial. Si en algún momento se quiere que también critiquen,
/// es cuestión de sumar el Roll() en BurningEffect/PoisonEffect también.
/// </summary>
public static class CritSystem
{
    /// <summary>"extraChance" es un bonus puntual que se suma SOLO a este
    /// tiro en particular (ej. la habilidad "Flechas Tridente", ver Arrow.cs)
    /// — no toca ni reemplaza el Probabilidad de Crítico general de la
    /// Tienda (PlayerProgress.CritChanceBonus), ambos se suman.</summary>
    public static int Roll(int baseDamage, out bool wasCrit, float extraChance = 0f)
    {
        float chance = PlayerProgress.CritChanceBonus + extraChance;
        wasCrit = chance > 0f && Random.value < chance;
        int rolled = baseDamage;

        if (wasCrit)
        {
            float multiplier = Random.Range(PlayerProgress.CritMultiplierMin, PlayerProgress.CritMultiplierMax);
            rolled = Mathf.Max(baseDamage + 1, Mathf.RoundToInt(baseDamage * multiplier));
        }

        return ApplyShadowForm(rolled);
    }

    /// <summary>La mordida de la maldicion «Ahora eres solo tu sombra».
    ///
    /// VA ACA Y NO EN CADA HABILIDAD, y es justamente por lo que dice el
    /// comentario de arriba: este es el punto por el que YA pasa todo el daño
    /// del jugador. Dieciocho sistemas llaman a `Roll`, asi que una sola linea
    /// alcanza para la flecha, la daga, el boomerang, los meteoros, las hachas
    /// y todo lo automatico — y, mas importante, no hay forma de que se
    /// aplique dos veces ni de que una habilidad nueva se olvide de aplicarla.
    ///
    /// DESPUES DEL CRITICO, no antes. Un critico es "este golpe salio bueno" y
    /// la sombra es "todos tus golpes pegan menos": si se aplicara primero, el
    /// critico multiplicaria un numero ya mordido y el redondeo se comeria la
    /// diferencia dos veces. Mordiendo al final, la proporcion es la misma
    /// pegue critico o no.
    ///
    /// FUERA DE LA MALDICION ES UNA MULTIPLICACION POR UNO. No cambia ningun
    /// valor guardado y no hay nada que restaurar.</summary>
    private static int ApplyShadowForm(int damage)
    {
        if (!ShadowFormCurse.Active) return damage;

        // Nunca menos de 1: un golpe que acierta y no hace nada se lee como
        // que el arma dejo de funcionar, no como que pega mas flojo.
        return Mathf.Max(1, Mathf.RoundToInt(damage * ShadowFormCurse.DamageMultiplier));
    }
}
