using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>Dibuja el vuelo de las monedas en una sola malla de UI.
///
/// ====================== VUELAN PAQUETES, NO MONEDAS ======================
///
/// Antes salia una moneda por cada punto del precio, lo mas rapido que
/// entraba: una mejora de 50 mandaba 50 monedas a 32 por segundo. Se reporto
/// que "son muchas monedas" y que el destello del personaje "parece dorado
/// fijo casi" — y es exactamente eso: con una moneda cada 30 ms, cada
/// destello empieza antes de que termine el anterior y los diez que tendrian
/// que leerse como parpadeo se funden en una sola mancha.
///
/// Ahora vuela un PAQUETE por destello, con un intervalo FIJO. Quien arma los
/// paquetes es `QuickShopBar` —el precio es cosa suya—; aca solo se sabe
/// cuantos son y que tan gordo es cada uno.</summary>
internal sealed class QuickShopCoinStream : MaskableGraphic
{
    private const float FlightTime = 0.36f;

    /// <summary>Cada cuanto sale un paquete.
    ///
    /// Sale de `Tools/sim_dorado_de_compra.py`: con el destello del personaje
    /// durando 0.12 s (ver `PurchaseGoldOverlay.PulseSeconds`), 0.22 s de
    /// intervalo dejan 0.10 s de hueco oscuro entre destello y destello. Las
    /// dos mitades por encima del umbral de lo que se alcanza a ver, que es lo
    /// que hace que se lea como parpadeo.
    ///
    /// Y es FIJO a proposito. Antes se estiraba o se encogia segun el precio
    /// para que todo entrara en segundo y medio, asi que el parpadeo cambiaba
    /// de ritmo con cada compra; el pedido es justamente "un intervalo fijo
    /// pero que se note que esta parpadeando".</summary>
    internal const float PacketInterval = 0.22f;

    private Sprite coin;
    private Vector4 uv;
    private Vector2 origin;
    private Vector2 destination;
    private float bundleScale;
    private float elapsed;
    private int packets;

    internal int PacketsSent => CountAt(elapsed);
    internal int PacketsArrived => CountAt(elapsed - FlightTime);

    public override Texture mainTexture => coin != null ? coin.texture : Texture2D.whiteTexture;

    /// <summary>Arranca el vuelo. `coinsPerPacket` es solo para el dibujo: un
    /// paquete mas gordo se dibuja un poco mas grande, asi se nota que lo que
    /// vuela no es una moneda suelta.</summary>
    internal void Begin(Sprite sprite, int count, int coinsPerPacket)
    {
        coin = sprite;
        uv = sprite != null ? DataUtility.GetOuterUV(sprite) : new Vector4(0f, 0f, 1f, 1f);
        packets = count;
        elapsed = 0f;
        bundleScale = Mathf.Min(1.5f, 1f + 0.04f * Mathf.Max(0, coinsPerPacket - 1));
        SetMaterialDirty();
        SetVerticesDirty();
    }

    internal void Advance(float deltaTime, Vector2 fromScreen, Vector2 toScreen, Camera uiCamera)
    {
        elapsed += deltaTime;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, fromScreen, uiCamera, out origin);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, toScreen, uiCamera, out destination);
        SetVerticesDirty();
    }

    internal void End()
    {
        packets = 0;
        SetVerticesDirty();
    }

    private int CountAt(float time)
    {
        if (packets == 0 || time < 0f) return 0;
        if (time >= (packets - 1) * PacketInterval) return packets;
        return Mathf.Min(packets, 1 + Mathf.FloorToInt(time / PacketInterval));
    }

    protected override void OnPopulateMesh(VertexHelper vertices)
    {
        vertices.Clear();

        // Con el intervalo fijo y el tope de paquetes de `QuickShopBar`, en el
        // aire nunca hay mas de dos a la vez (0.36 s de vuelo sobre 0.22 s de
        // intervalo). Por eso ya no hay nada que ralear: la version anterior
        // salteaba paquetes de a uno de cada N para no pasarse de 256 en
        // pantalla, que es un problema que mandando cincuenta monedas sueltas
        // existia y ahora no puede existir.
        int first = PacketsArrived;
        int sent = PacketsSent;

        for (int i = first; i < sent; i++)
        {
            float progress = Mathf.Clamp01((elapsed - i * PacketInterval) / FlightTime);
            Vector2 center = Vector2.Lerp(origin, destination, progress * progress);
            float arc = i % 2 == 0 ? 24f : -24f;
            center.x += Mathf.Sin(progress * Mathf.PI) * arc;
            float size = Mathf.Lerp(8f, 5f, progress) * bundleScale;
            float width = size * (0.48f + 0.52f * Mathf.Abs(Mathf.Cos(progress * 8f + (i % 8) * 0.65f)));
            AddCoin(vertices, center, width, size);
        }
    }

    private void AddCoin(VertexHelper vertices, Vector2 center, float width, float height)
    {
        int index = vertices.currentVertCount;
        Color32 tint = color;
        vertices.AddVert(new Vector3(center.x - width, center.y - height), tint, new Vector2(uv.x, uv.y));
        vertices.AddVert(new Vector3(center.x - width, center.y + height), tint, new Vector2(uv.x, uv.w));
        vertices.AddVert(new Vector3(center.x + width, center.y + height), tint, new Vector2(uv.z, uv.w));
        vertices.AddVert(new Vector3(center.x + width, center.y - height), tint, new Vector2(uv.z, uv.y));
        vertices.AddTriangle(index, index + 1, index + 2);
        vertices.AddTriangle(index, index + 2, index + 3);
    }
}
