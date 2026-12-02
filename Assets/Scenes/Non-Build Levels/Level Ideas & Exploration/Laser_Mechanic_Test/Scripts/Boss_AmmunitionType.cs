using System;
using UnityEngine;

/// <summary>
///     Ammunition module: decides what happens when a laser hits the player.
///     There are 3 ammunition types:
///     1. Death: kills the player (same as the death lasers).
///     2. Virus: infects the player's energy. Contaminate turns clean energy into virus energy,
///        Fill adds new virus energy. With "No Energy Is Death" on, a player with no energy dies instead.
///     3. Clean: green energy laser. Adds clean energy to the player.
///     It also decides how the shots look (beam material and colors) and sound.
///     Use together with Boss_LaserType and Boss_SentryType.
///     If this component is turned off, the shots do nothing (useful for testing movement only).
/// </summary>
public class Boss_AmmunitionType : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Death: kills the player.\nVirus: infects the player's energy.\nClean: adds clean energy to the player.")]
    private AmmunitionType ammunitionType;

    [Header("Death")]
    [SerializeField]
    [Tooltip("Kills and respawns the player. If empty, uses the Death Teleport inside the turret.")]
    private SpikeTeleport deathTeleporter;
    [SerializeField]
    [Range(1.5f, 10f)]
    [Tooltip("The amount of time before the laser could hit the player again!")]
    private float lockoutTime = 1.5f;

    [Header("Virus")]
    [SerializeField]
    [Tooltip("Contaminate: turns the player's clean energy into virus energy (needs energy to work).\nFill: adds new virus energy to the player.")]
    private VirusMode virusMode;
    [SerializeField]
    [Tooltip("If true, a virus hit kills the player when they have no energy (energy protects Atlas from the virus).")]
    private bool noEnergyIsDeath;
    [SerializeField]
    [Tooltip("Virus added by one bullet or one sniper shot.")]
    private float virusPerHit = 10f;
    [SerializeField]
    [Tooltip("Virus added per second while the player is inside a beam.")]
    private float virusPerSecond = 20f;

    [Header("Clean")]
    [SerializeField]
    [Tooltip("Clean energy added by one bullet or one sniper shot.")]
    private float cleanPerHit = 10f;
    [SerializeField]
    [Tooltip("Clean energy added per second while the player is inside a beam.")]
    private float cleanPerSecond = 20f;

    [Header("Death Look")]
    [SerializeField]
    [Tooltip("Material for beams, aim lines and bullets (use the death laser material).")]
    private Material deathLineMaterial;
    [SerializeField]
    [Tooltip("Color of beams and aim lines.")]
    private Color deathLineColor = Color.white;
    [SerializeField]
    [Tooltip("Color of laser bullets.")]
    private Color deathBulletColor = new Color(1f, 0.15f, 0.15f, 1f);

    [Header("Virus Look")]
    [SerializeField]
    [Tooltip("Material for beams, aim lines and bullets (use the virus beam material).")]
    private Material virusLineMaterial;
    [SerializeField]
    [Tooltip("Color of beams and aim lines.")]
    private Color virusLineColor = Color.white;
    [SerializeField]
    [Tooltip("Color of laser bullets.")]
    private Color virusBulletColor = new Color(0.85f, 0.45f, 1f, 1f);

    [Header("Clean Look")]
    [SerializeField]
    [Tooltip("Material for beams, aim lines and bullets (use the powered trail material).")]
    private Material cleanLineMaterial;
    [SerializeField]
    [Tooltip("Color of beams and aim lines.")]
    private Color cleanLineColor = new Color(0.55f, 1f, 0.45f, 1f);
    [SerializeField]
    [Tooltip("Color of laser bullets.")]
    private Color cleanBulletColor = new Color(0.45f, 1f, 0.35f, 1f);

    [Header("Sound")]
    [SerializeField]
    [Tooltip("Plays when a laser kills the player.")]
    private AudioClip deathClip;
    [SerializeField]
    [Tooltip("Plays when a Virus laser hits the player.")]
    private AudioClip virusHitClip;
    [SerializeField]
    [Tooltip("Plays when a Clean laser hits the player.")]
    private AudioClip cleanHitClip;
    [SerializeField]
    [Tooltip("While the player stays in a beam, the hit sound repeats this often (seconds).")]
    private float hitSoundInterval = 0.5f;
    [SerializeField]
    [Range(0f, 1f)]
    private float volume = 0.8f;

    private bool lockout; // Death timeout for the player
    private float nextHitSoundTime;

    public bool IsVirus => ammunitionType == AmmunitionType.Virus;

    public bool IsClean => ammunitionType == AmmunitionType.Clean;

    public Material LineMaterial => IsVirus ? virusLineMaterial : IsClean ? cleanLineMaterial : deathLineMaterial;

    public Color LineColor => IsVirus ? virusLineColor : IsClean ? cleanLineColor : deathLineColor;

    public Color BulletColor => IsVirus ? virusBulletColor : IsClean ? cleanBulletColor : deathBulletColor;

    private void Awake()
    {
        if (deathTeleporter == null)
        {
            deathTeleporter = GetComponentInChildren<SpikeTeleport>(true);
        }
    }

    /// <summary>
    ///     A single hit (bullet or sniper shot).
    /// </summary>
    /// <param name="player"> The player that was hit </param>
    public void HitOnce(Transform player)
    {
        if (!enabled || player == null)
        {
            return;
        }

        switch (ammunitionType)
        {
            case AmmunitionType.Death:
                KillPlayer(player);
                break;
            case AmmunitionType.Virus:
                InfectPlayer(player, virusPerHit);
                break;
            case AmmunitionType.Clean:
                ChargePlayer(cleanPerHit);
                break;
        }
    }

    /// <summary>
    ///     A hit that lasts while the player stays in a beam. Call this every frame the beam touches the player.
    /// </summary>
    /// <param name="player"> The player that was hit </param>
    /// <param name="deltaTime"> Time since the last frame </param>
    public void HitOverTime(Transform player, float deltaTime)
    {
        if (!enabled || player == null)
        {
            return;
        }

        switch (ammunitionType)
        {
            case AmmunitionType.Death:
                KillPlayer(player);
                break;
            case AmmunitionType.Virus:
                InfectPlayer(player, virusPerSecond * deltaTime);
                break;
            case AmmunitionType.Clean:
                ChargePlayer(cleanPerSecond * deltaTime);
                break;
        }
    }

    /// <summary>
    ///     Kills the player, the same way the death lasers do.
    /// </summary>
    private void KillPlayer(Transform player)
    {
        if (lockout || deathTeleporter == null || PlayerRef.PlayerManager.GodMode)
        {
            return;
        }

        // Teleport Atlas
        StartCoroutine(deathTeleporter.PerformDeath(player.gameObject));
        // Play death sound
        PlayClip(deathClip);
        // Start lockout time
        lockout = true;
        Invoke(nameof(LockoutCooldownInvocation), lockoutTime);
    }

    /// <summary>
    ///     Infects the player's energy. Battery is the player's total energy, and Virus is the infected part of it.
    ///     Contaminate: turns clean energy into virus, so with no energy nothing happens.
    ///     Fill: adds new virus energy. When the battery is full, the rest contaminates clean energy.
    /// </summary>
    /// <param name="player"> The player that was hit </param>
    /// <param name="amount"> How much virus to add </param>
    private void InfectPlayer(Transform player, float amount)
    {
        EnergyManager energyManager = PlayerRef.PlayerManager.EnergyManager;
        if (energyManager == null)
        {
            return;
        }

        // Energy is what protects Atlas from the virus
        if (noEnergyIsDeath && energyManager.Battery <= 0.01f)
        {
            KillPlayer(player);
            return;
        }

        if (virusMode == VirusMode.Fill)
        {
            float room = Mathf.Max(0f, energyManager.MaxBattery - energyManager.Battery);
            float added = Mathf.Min(amount, room);
            energyManager.Battery += added;
            energyManager.Virus = Mathf.Min(energyManager.Virus + added, energyManager.MaxVirus);
            amount -= added; // Whatever did not fit contaminates clean energy below
        }

        if (amount > 0f && energyManager.Battery > 0.01f)
        {
            float limit = Mathf.Min(energyManager.Battery, energyManager.MaxVirus);
            energyManager.Virus = Mathf.Min(energyManager.Virus + amount, limit);
        }

        PlayHitClip(virusHitClip);
    }

    /// <summary>
    ///     Adds clean energy to the player (green energy laser). Virus energy stays the same.
    /// </summary>
    /// <param name="amount"> How much clean energy to add </param>
    private void ChargePlayer(float amount)
    {
        EnergyManager energyManager = PlayerRef.PlayerManager.EnergyManager;
        if (energyManager == null)
        {
            return;
        }

        energyManager.Battery = Mathf.Min(energyManager.Battery + amount, energyManager.MaxBattery);
        PlayHitClip(cleanHitClip);
    }

    /// <summary>
    ///     Plays a hit sound, but not every frame while the player stays in a beam.
    /// </summary>
    private void PlayHitClip(AudioClip clip)
    {
        if (Time.time >= nextHitSoundTime)
        {
            PlayClip(clip);
            nextHitSoundTime = Time.time + hitSoundInterval;
        }
    }

    private void PlayClip(AudioClip clip)
    {
        if (clip == null)
        {
            return;
        }

        // Play at the camera so the sound is always heard in 2D
        Vector3 position = Camera.main != null ? Camera.main.transform.position : transform.position;
        AudioSource.PlayClipAtPoint(clip, position, volume);
    }

    private void LockoutCooldownInvocation() => lockout = false;

    [Serializable]
    private enum AmmunitionType
    {
        Death, Virus, Clean
    }

    [Serializable]
    private enum VirusMode
    {
        Contaminate, Fill
    }
}
