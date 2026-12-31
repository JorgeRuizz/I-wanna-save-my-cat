using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "El hambre de Midas" — oro encadenado.
///
/// "Hasta la última migaja brillaba. Y el rey se fue a dormir con hambre."
///
/// ====================== QUE HACE ======================
///
/// Las monedas del piso quedan selladas dentro de un cristal dorado con
/// cadenas moradas. El imán deja de atraerlas, pisarlas no las recoge, y hay
/// que romper el cristal con un dagazo. Un dagazo libera todas las que entren
/// en su arco. Al terminar la maldición, lo que quede se abre solo.
///
/// ====================== ES LA PRIMERA QUE NO HACE DANIO ======================
///
/// Y por eso vale la pena: las otras nueve bajan la vida, voltean la cámara o
/// sueltan enemigos. Esta no te quita nada — te deja el oro a la vista y te
/// cobra el tiempo de ir a buscarlo, que en una sala con enemigos encima es un
/// precio mucho más interesante que unos corazones.
///
/// LA MONEDA NO PIERDE SU VALOR. Sellada sigue valiendo lo mismo y sigue
/// contando para lo que ya tenías: la maldición retrasa, no roba. Un castigo
/// que borra lo que ya ganaste se lee como un error del juego; uno que lo pone
/// detrás de una puerta se lee como un desafío.
/// </summary>
public static class MidasSealCurse
{
    /// <summary>Cada cuánto busca monedas nuevas para sellar. No hace falta
    /// cada cuadro: lo que cae mientras dura la maldición puede tardar un
    /// suspiro en encadenarse y nadie lo nota.</summary>
    private const float ScanInterval = 0.35f;

    private static readonly List<GoldSeal> sealed_ = new List<GoldSeal>();
    private static float scanTimer;

    public static bool Active { get; private set; }

    public static void Begin()
    {
        Active = true;
        scanTimer = 0f;
        Scan();
    }

    /// <summary>Se abren todos los cristales que queden. Pase lo que pase: si
    /// la maldición termina y una moneda sigue encadenada, el jugador perdió
    /// algo que era suyo por un efecto que ya no está.</summary>
    public static void End()
    {
        Active = false;

        for (int i = 0; i < sealed_.Count; i++)
            if (sealed_[i] != null) sealed_[i].Crack();

        sealed_.Clear();
    }

    public static void Tick(float dt)
    {
        if (!Active) return;

        for (int i = sealed_.Count - 1; i >= 0; i--)
            if (sealed_[i] == null) sealed_.RemoveAt(i);

        scanTimer -= dt;
        if (scanTimer > 0f) return;

        scanTimer = ScanInterval;
        Scan();
    }

    /// <summary>Un dagazo rompe todos los cristales de su arco. Lo llama
    /// `PlayerMelee.PerformAttack` con el golpe ya resuelto.
    ///
    /// VARIOS DE UN GOLPE, como se pidió: con uno por dagazo, una pila de ocho
    /// monedas sería ocho dagazos parado en el mismo sitio, que no es una
    /// jugada sino una espera.</summary>
    public static void Sweep(Vector2 origin, Vector2 aim, float range, float angle)
    {
        if (!Active || sealed_.Count == 0) return;

        for (int i = sealed_.Count - 1; i >= 0; i--)
        {
            GoldSeal seal = sealed_[i];
            if (seal == null) { sealed_.RemoveAt(i); continue; }

            Vector2 toSeal = (Vector2)seal.transform.position - origin;

            if (toSeal.sqrMagnitude > range * range) continue;
            if (toSeal.sqrMagnitude > 0.0001f && angle < 359f
                && Vector2.Angle(aim, toSeal) > angle * 0.5f) continue;

            seal.Crack();
            sealed_.RemoveAt(i);
        }
    }

    private static void Scan()
    {
        CoinPickup[] coins = Object.FindObjectsOfType<CoinPickup>();

        for (int i = 0; i < coins.Length; i++)
        {
            CoinPickup coin = coins[i];
            if (coin == null || coin.IsSealed) continue;

            GoldSeal seal = GoldSeal.Wrap(coin);
            if (seal != null) sealed_.Add(seal);
        }
    }

    // ------------------------------------------------------------ el cristal

    public sealed class GoldSeal : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.78f, 0.28f);
        private static readonly Color Chain = new Color(0.64f, 0.33f, 0.92f);

        private CoinPickup coin;
        private SpriteRenderer art;
        private float age;

        public static GoldSeal Wrap(CoinPickup coin)
        {
            if (coin == null) return null;

            GameObject obj = new GameObject("CristalDeMidas");
            obj.transform.SetParent(coin.transform, false);
            obj.transform.localPosition = Vector3.zero;

            GoldSeal seal = obj.AddComponent<GoldSeal>();
            seal.coin = coin;

            seal.art = obj.AddComponent<SpriteRenderer>();
            seal.art.sprite = Art;
            seal.art.color = Gold;

            SpriteRenderer below = coin.GetComponent<SpriteRenderer>();

            // Justo encima de la moneda: el cristal la encierra, no la tapa.
            seal.art.sortingLayerID = below != null ? below.sortingLayerID : 0;
            seal.art.sortingOrder = (below != null ? below.sortingOrder : 0) + 1;

            coin.Seal(seal);

            return seal;
        }

        public void Crack()
        {
            if (coin != null) coin.Unseal();

            ArrowFx.Burst(transform.position, 10, Gold, 0.11f, 0.4f, 0.7f);
            ArrowFx.Burst(transform.position, 6, Chain, 0.09f, 0.35f, 0.6f);

            Destroy(gameObject);
        }

        private void Update()
        {
            age += Time.deltaTime;

            // Un brillo lento que recorre el cristal. Es lo que dice "esto
            // está vivo y se puede romper" sin un cartel.
            float shine = 0.82f + 0.18f * Mathf.Sin(age * 3.4f);
            if (art != null) art.color = new Color(Gold.r * shine, Gold.g * shine, Gold.b, 0.92f);
        }

        private static Sprite shared;

        private static Sprite Art
        {
            get { return shared != null ? shared : (shared = Draw()); }
        }

        /// <summary>Un rombo de cristal con dos eslabones cruzados.</summary>
        private static Sprite Draw()
        {
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color face = new Color(1f, 0.9f, 0.55f, 0.42f);
            Color edge = new Color(1f, 0.84f, 0.38f, 0.95f);
            Color chain = new Color(0.68f, 0.36f, 0.95f, 0.95f);
            Color spark = new Color(1f, 1f, 0.92f, 1f);

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - 8f);
                float dy = Mathf.Abs(y + 0.5f - 8f);
                float rombo = dx / 7f + dy / 7.6f;

                Color c = clear;

                if (rombo <= 1f) c = face;
                if (rombo > 0.82f && rombo <= 1f) c = edge;

                // Las cadenas: dos bandas que cruzan el rombo en diagonal.
                if (rombo <= 0.94f)
                {
                    float a = Mathf.Abs((x - y) - 1);
                    float b = Mathf.Abs((x + y) - 15);
                    if (a <= 0.9f || b <= 0.9f) c = chain;
                }

                if (rombo <= 0.5f && x - y >= 2 && x - y <= 4) c = spark;

                tex.SetPixel(x, y, c);
            }

            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, size, size),
                new Vector2(0.5f, SunCoinArt.PivotY), size);
        }
    }
}
