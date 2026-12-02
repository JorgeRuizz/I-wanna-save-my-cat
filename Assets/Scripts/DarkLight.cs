using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Una cosa que da luz, y el registro de todas las que hay.
///
/// POR QUÉ UN REGISTRO Y NO `FindObjectsOfType`. La oscuridad se recalcula
/// varias veces por segundo sobre cientos de vértices (ver `DarkZone`), y cada
/// recálculo necesita la lista completa de luces. Buscarlas por escena en cada
/// pasada sería el error de rendimiento más fácil de cometer acá; una lista que
/// se mantiene sola al nacer y morir cada luz cuesta cero.
///
/// LAS CUATRO LUCES DEL JUEGO, y cada una dice algo distinto:
///
/// - **El jugador** lleva una luz chica y propia. No está para ver: está para
///   PODER ORIENTARSE. Sin ella, una zona oscura sería una pantalla negra y el
///   jugador no podría ni encontrar la pared; con ella ve dónde pisa y no mucho
///   más, que es exactamente lo que una zona oscura tiene que sentirse.
/// - **El Centro de Energía** da 2x2 casillas de luz tenue — el pedido
///   textual, y es deliberadamente INSUFICIENTE: alcanza para que el Centro no
///   se pierda de vista en la oscuridad, y no alcanza para pelear.
/// - **Las Grietas** ya tiran luz eléctrica propia, así que se anotan acá para
///   que el sistema no las contradiga pintando negro encima de algo que
///   visiblemente brilla.
/// - **El candelabro encendido** apaga la oscuridad de su zona entera (ver
///   `Candelabra`).
///
/// EL APORTE SE SUMA Y SE SATURA. Dos luces juntas iluminan más que una, pero
/// nunca más que "del todo": sin saturar, tres luces superpuestas producirían
/// un valor mayor que uno y el recorte posterior haría aparecer bordes duros
/// donde debería haber un degradado.
/// </summary>
public class DarkLight : MonoBehaviour
{
    private static readonly List<DarkLight> live = new List<DarkLight>();

    public static IReadOnlyList<DarkLight> All => live;

    /// <summary>Hasta dónde llega, en unidades de mundo (una casilla = 1).</summary>
    public float Radius = 3f;

    /// <summary>Cuánta oscuridad se come en su centro, de 0 a 1. Menos de 1
    /// significa que ni pegado a la luz se ve del todo — es lo que hace que la
    /// luz del Centro sea insuficiente a propósito.</summary>
    public float Strength = 1f;

    /// <summary>Crea una luz colgada de algo que se mueve (el jugador, el
    /// Centro) o quieto (una Grieta). Si ese objeto se destruye, la luz se va
    /// con él y se desanota sola.</summary>
    public static DarkLight Attach(GameObject owner, float radius, float strength)
    {
        if (owner == null) return null;

        DarkLight existing = owner.GetComponent<DarkLight>();
        if (existing != null)
        {
            existing.Radius = radius;
            existing.Strength = strength;
            return existing;
        }

        DarkLight light = owner.AddComponent<DarkLight>();
        light.Radius = radius;
        light.Strength = strength;

        return light;
    }

    private void OnEnable() { if (!live.Contains(this)) live.Add(this); }
    private void OnDisable() { live.Remove(this); }

    /// <summary>Cuánta luz llega a ese punto, de 0 (negro) a 1 (despejado).
    ///
    /// La caída es CUADRÁTICA INVERTIDA y no lineal: una caída lineal deja un
    /// cono de luz con borde visible, mientras que esta se desvanece de verdad.
    /// Es la misma curva que usa cualquier antorcha de este tipo de juego, y se
    /// nota.</summary>
    public static float LightAt(Vector2 point)
    {
        float total = 0f;

        for (int i = 0; i < live.Count; i++)
        {
            DarkLight light = live[i];
            if (light == null || light.Radius <= 0.01f) continue;

            float distance = Vector2.Distance(point, light.transform.position);
            if (distance >= light.Radius) continue;

            float t = 1f - (distance / light.Radius);
            total += light.Strength * t * t;

            if (total >= 1f) return 1f;
        }

        return total;
    }
}
