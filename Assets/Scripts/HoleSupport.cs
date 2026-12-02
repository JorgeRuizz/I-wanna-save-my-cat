using UnityEngine;

/// <summary>
/// Cuánto piso tiene debajo un cuerpo redondo, y si por lo tanto se cae.
///
/// ====================== UN PUNTO NO ALCANZA PARA DECIDIR UNA CAÍDA ======================
///
/// Antes la pregunta era "¿el punto central está sobre una celda de hueco?" —
/// así en `EnergyCenterEffects.TryStartHoleFall` y así en la bola del minijuego
/// (`AbilityBookBall`, vía `AbilityBookMiniMap.IsDeadly`). Un punto no tiene
/// tamaño, así que no tiene tolerancia: basta un cuadro en que el centro roce
/// la esquina de una celda —con tres cuartos del cuerpo todavía sobre piso
/// firme— para que el Centro desaparezca. Se siente como chocar con algo
/// invisible, no como caerse.
///
/// Un cuerpo redondo no se cae porque su centro cruce una línea: se cae cuando
/// pierde el APOYO. Esto mide exactamente eso — qué fracción de su huella tiene
/// piso debajo— y deja que quien pregunte decida con un umbral.
///
/// ====================== UN SOLO NÚMERO RESUELVE LAS TRES SITUACIONES ======================
///
/// Y esa es la razón de hacerlo así en vez de con casos especiales por forma de
/// hueco. Medido en `Tools/sim_apoyo_huecos.py`, con el radio del Centro:
///
///   - ESQUINA: con el centro justo sobre la esquina quedan tres cuartos de la
///     huella sobre piso (0.76 medido, 0.75 exacto). No se cae, y todavía puede
///     meterse 0.24 unidades en diagonal antes de caer. Con el test de un punto
///     se caía a las 0.02.
///   - BORDE RECTO: media huella. Se cae 0.12 después de cruzarlo — apenas más
///     tarde que antes, que es lo natural y no un salvoconducto.
///   - POZO: no queda nada debajo. Se cae, y no se puede atravesar.
///
/// ====================== LOS ANILLOS VAN GIRADOS ======================
///
/// Detalle chico y necesario, encontrado midiendo. Las muestras se reparten en
/// dos anillos alrededor del centro; sin girarlos, las de los ángulos 0, 90,
/// 180 y 270 caen EXACTAMENTE sobre los ejes — que es justo donde están los
/// bordes de las celdas de un tilemap. Un punto sobre la frontera se resuelve
/// para un lado o para el otro según cómo esté escrita la comparación, y con
/// cinco muestras en esa situación el apoyo se iba para arriba: con el centro
/// justo en el borde daba 0.62 en vez de 0.5.
///
/// Girando medio paso angular, ninguna muestra toca un eje.
/// </summary>
public static class HoleSupport
{
    /// <summary>Por debajo de esta fracción de huella apoyada, se cae.
    ///
    /// 0.35 y no 0.5. Con 0.5 la caída ocurriría justo al cruzar el borde, que
    /// es lo mismo que hacía el test de un punto en un borde recto — o sea que
    /// no habría margen nuevo. Con 0.35 hay un dedo de tolerancia en los bordes
    /// y bastante más en las esquinas, que es donde el ángulo del hueco juega a
    /// favor.
    ///
    /// Bajarlo más empezaría a permitir cruzar celdas de hueco angostas, que es
    /// lo que el encargo pide expresamente evitar.</summary>
    public const float MinimumSupport = 0.35f;

    /// <summary>Los dos anillos de muestreo: (fracción del radio, cuántos
    /// puntos). Más el centro, son 21 muestras.
    ///
    /// DOS ANILLOS Y NO UNO. Con uno solo, en el borde, todas sus muestras
    /// cruzan la frontera casi a la vez y el apoyo baja a saltos grandes — la
    /// caída se volvería a sentir brusca, solo que en otro sitio. El anillo
    /// interior rellena esos escalones.</summary>
    private static readonly float[] RingRadius = { 0.55f, 1f };
    private static readonly int[] RingCount = { 8, 12 };

    /// <summary>Qué fracción de la huella tiene piso, de 0 a 1.</summary>
    public static float SupportAt(Vector2 center, float radius, System.Func<Vector2, bool> isHole)
    {
        if (isHole == null) return 1f;

        int total = 1;
        int supported = isHole(center) ? 0 : 1;

        for (int ring = 0; ring < RingRadius.Length; ring++)
        {
            int count = RingCount[ring];
            float r = radius * RingRadius[ring];

            // Medio paso de giro: ver el comentario de la clase.
            float turn = 0.5f / count;

            for (int i = 0; i < count; i++)
            {
                float angle = 2f * Mathf.PI * (i / (float)count + turn);

                Vector2 sample = center + new Vector2(
                    r * Mathf.Cos(angle),
                    r * Mathf.Sin(angle));

                total++;
                if (!isHole(sample)) supported++;
            }
        }

        return supported / (float)total;
    }

    /// <summary>True si el cuerpo perdió el apoyo y tiene que caer.</summary>
    public static bool LostSupport(Vector2 center, float radius, System.Func<Vector2, bool> isHole)
    {
        return SupportAt(center, radius, isHole) < MinimumSupport;
    }
}
