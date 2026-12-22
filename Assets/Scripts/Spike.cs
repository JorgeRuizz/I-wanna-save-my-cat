using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Collider2D))]
public class Spike : MonoBehaviour
{
    [Header("Animación (cuadro 0 = reposo/cerrado, se muestra mientras espera)")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float frameDuration = 0.08f;

    [Header("Daño y velocidad de activación — sincronizados con la daga del jugador (PlayerMelee): mismo daño, mismo cooldown, mismo crítico. Si mejorás \"Daño Daga\" o \"Velocidad Daga\" en la Tienda, las trampas pegan más fuerte/seguido solas, sin tocar nada acá.")]
    [Tooltip("Solo se usan si por algún motivo no se encuentra ningún PlayerMelee en la escena (caso raro) — mientras haya Player, se ignoran.")]
    [SerializeField] private float fallbackMinActivationInterval = 2f;
    [SerializeField] private float fallbackMaxActivationInterval = 3f;
    [SerializeField] private int fallbackMinDamage = 1;
    [SerializeField] private int fallbackMaxDamage = 3;

    private PlayerMelee playerMelee;

    [Header("Trampa")]
    [SerializeField] private int firstDangerFrame = 3;
    [SerializeField] private int lastDangerFrame = 4;
    [Tooltip("Tildado: el pincho solo lastima a enemigos. Destildado lastima a TODO lo que tenga vida, el jugador incluido.\n\nDestildado es lo correcto para las trampas que son parte del MAPA: son un peligro del terreno y tienen que serlo para todos. Pero las que pone el jugador —la Trampa de Pinchos, las Trampas al Morir, los pinchos del Centro de Energía— son SUYAS, y que lo lastimen sus propias trampas no se lee como dificultad sino como un error. Ver SetOnlyDamageGoblins.")]
    [SerializeField] private bool onlyDamageGoblins = false;

    /// <summary>Marca este pincho como propio del jugador: de acá en más solo
    /// lastima enemigos.
    ///
    /// Hay que llamarlo apenas se instancia. Lo usan las tres fuentes de
    /// pinchos que son del lado del jugador, y la que lo destapó fue el gatito
    /// rescatado: su powerup prende habilidades al azar, entre ellas "Trampas
    /// al Morir", así que de golpe el mapa se llenaba de pinchos y el jugador
    /// se lastimaba con los que acababa de regalarle el gato.</summary>
    public void SetOnlyDamageGoblins()
    {
        onlyDamageGoblins = true;
    }

    private float timer;
    private float nextActivationTime;
    private int currentFrame;
    private bool isPlaying;
    private bool isDangerous;
    private readonly List<Health> targetsInside = new List<Health>();
    private readonly HashSet<Health> hitThisActivation = new HashSet<Health>();
    private Tilemap pathfindingGrid;
    private Vector2Int? registeredHazardCell;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        playerMelee = FindObjectOfType<PlayerMelee>();

        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;

        ShowFrame(0);
        RollNextActivation();

        GameObject wallsObj = GameObject.Find("Tilemap");
        pathfindingGrid = wallsObj != null ? wallsObj.GetComponent<Tilemap>() : null;
    }

    private void OnEnable()
    {
        // Durante la colocación o la caída, Spike está deshabilitado. Al
        // activarse, registra la loseta en la que realmente aterrizó.
        if (pathfindingGrid == null) return;
        Vector3Int cell = pathfindingGrid.WorldToCell(transform.position);
        registeredHazardCell = new Vector2Int(cell.x, cell.y);
        HazardGrid.Register(registeredHazardCell.Value);
    }

    private void OnDisable()
    {
        if (!registeredHazardCell.HasValue) return;
        HazardGrid.Unregister(registeredHazardCell.Value);
        registeredHazardCell = null;
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;

        timer += Time.deltaTime;

        if (!isPlaying)
        {
            if (timer < nextActivationTime) return;

            timer = 0f;
            isPlaying = true;
            currentFrame = 0;
            hitThisActivation.Clear();
            AdvanceFrame();
            return;
        }

        if (timer < frameDuration) return;

        timer = 0f;
        AdvanceFrame();
    }

    /// <summary>Mientras haya un PlayerMelee en la escena, el intervalo entre
    /// activaciones ES el cooldown actual de la daga (mejorable con
    /// "Velocidad Daga" en la Tienda) — a más rápida la daga, más seguido
    /// se activan las trampas, solas. Sin Player (caso raro), usa el rango
    /// fijo de siempre.</summary>
    private void RollNextActivation()
    {
        nextActivationTime = playerMelee != null
            ? playerMelee.AttackCooldown
            : Random.Range(fallbackMinActivationInterval, fallbackMaxActivationInterval);
    }

    /// <summary>Mismo daño Y mismo crítico que un golpe de daga — se tira
    /// independiente para cada blanco golpeado, igual que PlayerMelee.
    /// PerformAttack (nunca un solo número precalculado para toda la
    /// activación).</summary>
    private int RollDamage(out bool isCrit)
    {
        int baseDamage = playerMelee != null
            ? Random.Range(playerMelee.MinDamage, playerMelee.MaxDamage + 1)
            : Random.Range(fallbackMinDamage, fallbackMaxDamage + 1);

        return CritSystem.Roll(baseDamage, out isCrit);
    }

    private void AdvanceFrame()
    {
        currentFrame++;

        if (currentFrame >= frames.Length)
        {
            isPlaying = false;
            isDangerous = false;
            ShowFrame(0);
            RollNextActivation();
            return;
        }

        ShowFrame(currentFrame);

        isDangerous = currentFrame >= firstDangerFrame && currentFrame <= lastDangerFrame;
        if (isDangerous) DealDamage();
    }

    private void ShowFrame(int index)
    {
        if (spriteRenderer == null || index < 0 || index >= frames.Length) return;
        spriteRenderer.sprite = frames[index];
    }

    private bool CanDamage(Health target)
    {
        if (!onlyDamageGoblins) return true;
        return target.GetComponent<GoblinAI>() != null || target.GetComponent<SpawnPointObjective>() != null;
    }

    private void DealDamage()
    {
        for (int i = targetsInside.Count - 1; i >= 0; i--)
        {
            Health target = targetsInside[i];
            if (target == null)
            {
                targetsInside.RemoveAt(i);
                continue;
            }

            if (hitThisActivation.Contains(target)) continue;
            if (!CanDamage(target)) continue;

            int damage = RollDamage(out bool isCrit);
            target.TakeDamage(damage, transform.position, "Trampa de Pinchos", spriteRenderer != null ? spriteRenderer.sprite : null, isCrit: isCrit);
            hitThisActivation.Add(target);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Health health = other.GetComponent<Health>();
        if (health == null || targetsInside.Contains(health)) return;

        targetsInside.Add(health);

        if (isDangerous && !hitThisActivation.Contains(health) && CanDamage(health))
        {
            int damage = RollDamage(out bool isCrit);
            health.TakeDamage(damage, transform.position, "Trampa de Pinchos", spriteRenderer != null ? spriteRenderer.sprite : null, isCrit: isCrit);
            hitThisActivation.Add(health);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        Health health = other.GetComponent<Health>();
        if (health != null) targetsInside.Remove(health);
    }
}
