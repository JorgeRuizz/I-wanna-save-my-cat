using System.Collections.Generic;
using UnityEngine;

/// <summary>Protección de reaparición. El Lazo comparte una ventana entre el
/// jugador y los Centros que estaban conectados al morir.</summary>
[DisallowMultipleComponent]
public class RespawnImmunity : MonoBehaviour
{
    public const float Seconds = 3f;

    private const float MaxReturnSeconds = 12f;
    private const float GhostMinAlpha = 0.25f;
    private const float GhostMaxAlpha = 0.6f;
    private const float BlinkSpeed = 11f;

    private Health health;
    private Targetable targetable;
    private bool silencedTarget;
    private bool ghostVisible;
    private bool diedPending;
    private int deathFrame = -1;
    private float graceUntil;
    private float returnUntil;
    private SharedWindow shared;

    private struct Ghosted
    {
        public SpriteRenderer Renderer;
        public float Base;
        public float Written;
    }

    private readonly List<Ghosted> ghosted = new List<Ghosted>();
    private static readonly List<SpriteRenderer> buffer = new List<SpriteRenderer>();

    public bool Active => isActiveAndEnabled
        && (Time.time < graceUntil || Time.time < returnUntil || (shared != null && shared.Active));

    public static bool IsActiveFor(Health health)
    {
        return health != null && health.RespawnProtection != null && health.RespawnProtection.Active;
    }

    private void Awake()
    {
        health = GetComponent<Health>();
        targetable = GetComponent<Targetable>();
        if (health != null) health.RespawnProtection = this;
    }

    public static void MarkDied(Health health)
    {
        RespawnImmunity immunity = Ensure(health);
        if (immunity == null) return;

        immunity.diedPending = true;
        immunity.deathFrame = Time.frameCount;
    }

    internal static void MarkPlayerDied(Health player)
    {
        SharedWindow window = player != null ? player.RespawnProtection?.shared : null;
        if (window != null && (player.LastDamageSourceName != EnergyCenterGuard.PlayerDeathCause
            || !window.HasNewCenterDeath()))
        {
            window.Close();
        }

        MarkDied(player);
    }

    public static void ShieldWhileReturning(Health health)
    {
        RespawnImmunity immunity = health != null ? health.RespawnProtection : null;
        if (immunity == null || !immunity.diedPending || (immunity.shared != null && immunity.shared.HasCat))
            return;

        immunity.returnUntil = Time.time + MaxReturnSeconds;
        immunity.RefreshPresentation();
    }

    public static void GrantIfDied(Health health)
    {
        RespawnImmunity immunity = health != null ? health.RespawnProtection : null;
        if (immunity == null || !immunity.diedPending) return;

        SharedWindow window = immunity.shared;
        bool usesCat = window != null && (window.HasCat || window.ExpectsCat);
        immunity.diedPending = false;
        immunity.returnUntil = 0f;

        if (!usesCat)
        {
            immunity.graceUntil = Time.time + Seconds;
            if (window != null) window.EndPendingAt(immunity.graceUntil);
        }

        immunity.RefreshPresentation();
    }

    internal static void ShareWithCenter(Health player, Health center)
    {
        if (player == null || center == null || player == center) return;

        RespawnImmunity owner = Ensure(player);
        RespawnImmunity companion = Ensure(center);

        if (owner.shared == null) owner.shared = new SharedWindow(owner);
        owner.shared.Add(companion);
    }

    internal static void BeginCatSequence(Health player, RespawnCatCinematic cat)
    {
        SharedWindow window = player != null ? player.RespawnProtection?.shared : null;
        if (window != null && window.ExpectsCat) window.BeginCat(cat);
    }

    internal static bool CatLanded(Health player, RespawnCatCinematic cat, out bool canSpeak)
    {
        SharedWindow window = player != null ? player.RespawnProtection?.shared : null;
        canSpeak = false;
        if (window == null || !window.IsOwnedBy(cat)) return false;

        canSpeak = window.Land();
        return true;
    }

    internal static void EndCatSequence(Health player, RespawnCatCinematic cat)
    {
        SharedWindow window = player != null ? player.RespawnProtection?.shared : null;
        if (window != null && window.IsOwnedBy(cat)) window.Close();
    }

    private sealed class SharedWindow
    {
        private readonly RespawnImmunity player;
        private readonly List<RespawnImmunity> members = new List<RespawnImmunity>();
        private float pendingUntil = Time.time + MaxReturnSeconds + Seconds;
        private RespawnCatCinematic cat;

        internal bool HasCat => cat != null;
        internal bool ExpectsCat => player != null && player.diedPending;
        internal bool Active => HasCat || Time.time < pendingUntil;
        internal bool Landed { get; private set; }

        internal SharedWindow(RespawnImmunity player)
        {
            this.player = player;
            members.Add(player);
        }

        internal void Add(RespawnImmunity member)
        {
            if (member.shared == this) return;
            if (member.shared != null) member.shared.Remove(member);

            member.shared = this;
            members.Add(member);
            player.RefreshPresentation();
            member.RefreshPresentation();
        }

        internal void BeginCat(RespawnCatCinematic owner)
        {
            cat = owner;
            // Si la escena se interrumpe, su dueño cierra la ventana. El
            // tope pendiente solo cubre la espera previa al reintento.
            pendingUntil = 0f;

            foreach (RespawnImmunity member in members)
            {
                member.graceUntil = 0f;
                member.returnUntil = 0f;
                member.RefreshPresentation();
            }
        }

        internal bool IsOwnedBy(RespawnCatCinematic owner)
        {
            return ReferenceEquals(cat, owner);
        }

        internal bool Land()
        {
            Landed = true;
            bool hasLivingCenter = false;

            foreach (RespawnImmunity member in members)
            {
                member.RefreshPresentation();
                if (member != player && member.health != null && member.health.CurrentHealth > 0)
                    hasLivingCenter = true;
            }

            return hasLivingCenter;
        }

        internal bool HasNewCenterDeath()
        {
            foreach (RespawnImmunity member in members)
            {
                if (member != player && member.diedPending && member.deathFrame == Time.frameCount)
                    return true;
            }

            return false;
        }

        internal bool ShouldDiscard(RespawnImmunity member)
        {
            return member == player && !Active && !ExpectsCat;
        }

        internal void EndPendingAt(float time)
        {
            pendingUntil = time;
        }

        internal void Remove(RespawnImmunity member)
        {
            if (member == player)
            {
                Close();
                return;
            }

            members.Remove(member);
            member.shared = null;
        }

        internal void Close()
        {
            foreach (RespawnImmunity member in members)
            {
                if (member == null) continue;
                member.shared = null;
                member.RefreshPresentation();
            }

            members.Clear();
            cat = null;
            pendingUntil = 0f;
        }
    }

    private static RespawnImmunity Ensure(Health health)
    {
        if (health == null) return null;
        if (health.RespawnProtection != null) return health.RespawnProtection;

        RespawnImmunity immunity = health.GetComponent<RespawnImmunity>();
        if (immunity == null) immunity = health.gameObject.AddComponent<RespawnImmunity>();
        health.RespawnProtection = immunity;
        return immunity;
    }

    private void Update()
    {
        if (shared != null && shared.ShouldDiscard(this)) shared.Close();
        RefreshPresentation();
    }

    private void RefreshPresentation()
    {
        bool active = Active;
        if (active && targetable != null && targetable.enabled)
        {
            targetable.enabled = false;
            silencedTarget = true;
        }
        else if (!active && silencedTarget)
        {
            silencedTarget = false;
            if (targetable != null && health != null && health.CurrentHealth > 0)
            {
                EnergyCenterEffects center = GetComponent<EnergyCenterEffects>();
                if (center == null || !center.IsBookReadingAbsorbed) targetable.enabled = true;
            }
        }

        bool ghost = active && (Time.time < graceUntil || (shared != null && shared.Landed));
        if (ghost == ghostVisible) return;

        ghostVisible = ghost;
        if (ghost) RespawnGhostPass.Begin(gameObject);
        else
        {
            RespawnGhostPass.End(gameObject);
            EndGhost();
        }
    }

    private void OnDisable()
    {
        if (shared != null) shared.Remove(this);
        graceUntil = 0f;
        returnUntil = 0f;
        diedPending = false;
        RefreshPresentation();
    }

    // =============================================================== fantasma

    /// <summary>Aplica el parpadeo después de las animaciones de cada entidad.</summary>
    private void LateUpdate()
    {
        if (!ghostVisible) return;

        float wave = Mathf.Sin(Time.time * BlinkSpeed) * 0.5f + 0.5f;
        float factor = Mathf.Lerp(GhostMinAlpha, GhostMaxAlpha, wave);

        GetComponentsInChildren(true, buffer);

        for (int i = 0; i < buffer.Count; i++)
        {
            SpriteRenderer renderer = buffer[i];

            // Los apagados se quedan apagados: no son invisibles por culpa de
            // esto y prenderlos al terminar los haría aparecer de la nada.
            if (renderer == null || !renderer.enabled) continue;

            Apply(renderer, factor);
        }
    }

    private void Apply(SpriteRenderer renderer, float factor)
    {
        int index = IndexOf(renderer);
        Color color = renderer.color;

        if (index < 0)
        {
            ghosted.Add(new Ghosted { Renderer = renderer, Base = color.a, Written = color.a });
            index = ghosted.Count - 1;
        }

        Ghosted entry = ghosted[index];

        // SI EL ALFA NO ES EL QUE ESCRIBIMOS, LO CAMBIÓ EL DUEÑO. Ese pasa a
        // ser la base nueva: así un Centro que late sigue latiendo, solo que
        // más transparente, en vez de quedarse pegado al valor que tenía
        // cuando empezó la gracia.
        if (!Mathf.Approximately(color.a, entry.Written)) entry.Base = color.a;

        float wanted = entry.Base * factor;

        renderer.color = new Color(color.r, color.g, color.b, wanted);

        entry.Written = wanted;
        ghosted[index] = entry;
    }

    private int IndexOf(SpriteRenderer renderer)
    {
        for (int i = 0; i < ghosted.Count; i++)
        {
            if (ghosted[i].Renderer == renderer) return i;
        }

        return -1;
    }

    /// <summary>Devuelve los alfas y se olvida de todo.
    ///
    /// SOLO SE RESTAURA LO QUE SIGUE COMO LO DEJAMOS. Si el alfa actual no es
    /// el que escribimos, el dueño lo cambió después y es él quien manda: pisar
    /// su valor con una base vieja sería romperle su propia animación.</summary>
    /// <summary>Deshace el parpadeo de quien se lo pida, ahora mismo.
    ///
    /// La usa el renacer del jugador (`PlayerDeathHandler.HandleRetryConfirmed`).
    /// El parpadeo SALTEA los renderers apagados, asi que uno que se apague
    /// mientras parpadea y se prenda despues vuelve con el ultimo alfa
    /// escrito — y ese alfa puede ser casi cero. Revivir es el momento de
    /// cortar eso, y solo esta clase sabe cual era el alfa de cada pieza
    /// antes de empezar.</summary>
    public static void ClearGhost(GameObject who)
    {
        if (who == null) return;

        RespawnImmunity immunity = who.GetComponent<RespawnImmunity>();
        if (immunity != null) immunity.EndGhost();
    }

    private void EndGhost()
    {
        for (int i = 0; i < ghosted.Count; i++)
        {
            Ghosted entry = ghosted[i];
            if (entry.Renderer == null) continue;

            Color color = entry.Renderer.color;
            if (!Mathf.Approximately(color.a, entry.Written)) continue;

            entry.Renderer.color = new Color(color.r, color.g, color.b, entry.Base);
        }

        ghosted.Clear();
    }
}
