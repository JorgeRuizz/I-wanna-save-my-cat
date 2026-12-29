using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "El corazón delator" — pulso delator.
///
/// "Lo enterraste bajo siete piedras. Ahora toda la torre escucha sus latidos."
///
/// ====================== QUE HACE ======================
///
/// Cada cuatro segundos el cuerpo del mago lo delata: una onda morada se abre
/// desde él, suena un latido grave, y los enemigos que estaban deambulando
/// —no los que ya lo tenían fichado— descubren dónde está. Los que lo oyen
/// muestran un signo de exclamación morado y corren un 25% más rápido durante
/// dos segundos y medio.
///
/// ====================== LA ONDA ATRAVIESA PAREDES, LOS ENEMIGOS NO ======================
///
/// El latido se oye del otro lado del muro, pero el que lo oyó tiene que
/// buscar la vuelta como cualquiera: la detección le dice DONDE, no le abre
/// un camino. Esto no hay que programarlo — el enemigo usa su búsqueda de ruta
/// de siempre— pero vale decirlo, porque es la diferencia entre una maldición
/// que se puede jugar y una que te teletransporta la horda encima.
///
/// ====================== LOS ALIADOS NO OYEN ======================
///
/// Un goblin convertido por la luz está de tu lado: delatarte ante él no
/// significa nada, y verlo salir corriendo hacia vos con el signo morado se
/// leería como que se dio vuelta.
///
/// ====================== DONDE SE APARTA DEL PEDIDO ======================
///
/// El pedido decía que la detección señala "la posición donde ocurrió el
/// latido", de modo que el jugador pueda alejarse y dejar a los enemigos
/// buscando ahí. En este juego los enemigos no tienen un estado de "ir a un
/// punto": su alerta es `aggroTimer`, que significa "andá por el jugador". Lo
/// que se implementó es eso — te encuentran y te persiguen — y por eso el
/// pulso es cada cuatro segundos y el apuro dura dos y medio: entre latido y
/// latido hay aire para romper la persecución.
/// </summary>
public static class TellTaleHeartCurse
{
    /// <summary>Cada cuánto late.</summary>
    private const float BeatInterval = 4f;

    /// <summary>Hasta dónde se oye.</summary>
    private const float HearingRadius = 9f;

    /// <summary>Cuánto más rápido va el que lo oyó, y por cuánto tiempo.</summary>
    private const float RushFactor = 1.25f;
    private const float RushSeconds = 2.5f;

    private static readonly Color Purple = new Color(0.62f, 0.3f, 0.95f);

    private static float beatTimer;

    public static bool Active { get; private set; }

    public static void Begin()
    {
        Active = true;

        // EL PRIMER LATIDO NO ES INMEDIATO: la carta aparece en pantalla y el
        // jugador necesita un momento para leerla. Delatarlo en el mismo
        // cuadro en que se entera de la maldición es castigarlo por leer.
        beatTimer = BeatInterval;
    }

    public static void End()
    {
        Active = false;
    }

    public static void Tick(float dt)
    {
        if (!Active) return;

        beatTimer -= dt;
        if (beatTimer > 0f) return;

        beatTimer = BeatInterval;
        Beat();
    }

    private static void Beat()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        Health health = player.GetComponent<Health>();
        if (health != null && health.CurrentHealth <= 0) return;

        Vector2 from = player.transform.position;

        Ripple.Spawn(from, HearingRadius);
        ArrowFx.Burst(from, 14, Purple, 0.12f, 0.45f, 1.1f);

        GoblinAI[] enemies = Object.FindObjectsOfType<GoblinAI>();

        for (int i = 0; i < enemies.Length; i++)
        {
            GoblinAI enemy = enemies[i];
            if (enemy == null || !enemy.isActiveAndEnabled) continue;

            // Los convertidos por la luz están de tu lado.
            if (enemy.IsConvertedAlly) continue;

            if (((Vector2)enemy.transform.position - from).sqrMagnitude
                > HearingRadius * HearingRadius) continue;

            // SOLO SE MARCA AL QUE SE ENTERO DE ALGO. El que ya venia
            // persiguiendo al jugador devuelve false: ponerle un signo de
            // exclamacion seria anunciar un descubrimiento que no ocurrio, y
            // el jugador aprenderia a ignorar el signo.
            if (enemy.HearCursedHeartbeat(from, RushFactor, RushSeconds))
                Alarm.Spawn(enemy.transform);
        }
    }

    // ----------------------------------------------- el signo de exclamacion

    private sealed class Alarm : MonoBehaviour
    {
        private const float Seconds = 1.1f;

        private Transform follow;
        private SpriteRenderer art;
        private float age;

        public static void Spawn(Transform over)
        {
            if (over == null) return;

            GameObject obj = new GameObject("SignoDelator");
            obj.transform.position = over.position + Vector3.up * 0.85f;

            Alarm alarm = obj.AddComponent<Alarm>();
            alarm.follow = over;

            alarm.art = obj.AddComponent<SpriteRenderer>();
            alarm.art.sprite = Art;

            // Por encima de todo lo que camina: es un aviso, no un objeto del
            // mundo. Si un enemigo lo tapa, no avisa nada.
            alarm.art.sortingOrder = GroundDepth.GroundOrder + 20;
        }

        private void Update()
        {
            age += Time.deltaTime;

            if (follow == null || age >= Seconds)
            {
                Destroy(gameObject);
                return;
            }

            // Sigue al enemigo y da un saltito al salir: el signo tiene que
            // leerse en movimiento, porque el que lo lleva esta corriendo.
            float hop = Mathf.Max(0f, 1f - age * 5f);
            transform.position = follow.position + Vector3.up * (0.85f + hop * 0.22f);

            float alpha = age > Seconds - 0.35f ? (Seconds - age) / 0.35f : 1f;
            if (art != null) art.color = new Color(1f, 1f, 1f, alpha);
        }

        private static Sprite shared;

        private static Sprite Art
        {
            get { return shared != null ? shared : (shared = Draw()); }
        }

        private static Sprite Draw()
        {
            const int w = 7, h = 14;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color ink = new Color(0.16f, 0.07f, 0.24f, 1f);
            Color body = Purple;
            Color shine = new Color(0.95f, 0.78f, 1f, 1f);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // La barra de arriba y el punto de abajo, con contorno.
                bool bar = x >= 2 && x <= 4 && y >= 5 && y <= 12;
                bool dot = x >= 2 && x <= 4 && y >= 1 && y <= 2;
                bool edge = (x >= 1 && x <= 5 && y >= 4 && y <= 13)
                    || (x >= 1 && x <= 5 && y >= 0 && y <= 3);

                Color c = clear;
                if (edge) c = ink;
                if (bar || dot) c = body;
                if ((bar || dot) && x == 2) c = shine;

                tex.SetPixel(x, y, c);
            }

            tex.Apply();

            return Sprite.Create(tex, new Rect(0, 0, w, h),
                new Vector2(0.5f, 0f), 16f);
        }
    }

    // ------------------------------------------------------------- la onda

    private sealed class Ripple : MonoBehaviour
    {
        private const float Seconds = 0.85f;

        private LineRenderer ring;
        private float radius;
        private float age;

        public static void Spawn(Vector2 at, float radius)
        {
            GameObject obj = new GameObject("LatidoDelator");
            obj.transform.position = at;

            Ripple ripple = obj.AddComponent<Ripple>();
            ripple.radius = radius;

            LineRenderer line = obj.AddComponent<LineRenderer>();
            ripple.ring = line;

            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 42;
            line.widthMultiplier = 0.09f;
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.sortingOrder = GroundDepth.GroundOrder + 1;

            Object.Destroy(obj, Seconds);
        }

        private void Update()
        {
            age += Time.deltaTime;

            float t = Mathf.Clamp01(age / Seconds);

            // Arranca chica y rápida, y se abre frenando: así se lee como algo
            // que SALE del cuerpo y no como un círculo que crece solo.
            float r = radius * (1f - (1f - t) * (1f - t));
            float alpha = 1f - t;

            if (ring == null) return;

            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i / (float)ring.positionCount * Mathf.PI * 2f;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }

            Color c = new Color(Purple.r, Purple.g, Purple.b, alpha);
            ring.startColor = c;
            ring.endColor = c;
            ring.widthMultiplier = 0.09f + 0.06f * (1f - t);
        }
    }
}
