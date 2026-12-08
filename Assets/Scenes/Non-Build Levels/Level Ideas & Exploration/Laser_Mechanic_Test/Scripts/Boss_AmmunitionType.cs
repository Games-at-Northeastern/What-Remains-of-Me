using System;
using UnityEngine;

/// <summary>
///     Ammunition module: decides what happens when a laser hits the player.
///     There are 3 ammunition types:
///     1. Death: kills the player (same as the death lasers).
///     2. Virus: if the player has clean energy, the hit contaminates it (clean energy turns into virus energy).
///        If the player has no clean energy, the hit fills the player with new virus energy instead.
///     3. Clean: green energy laser. Adds clean energy to the player.
///     Virus amounts are percentages of the player's max battery, so 20 means 20% of a full battery.
///     It also decides how the shots look (beam material and colors) and sound.
///     Use together with Boss_LaserType and Boss_SentryType.
///     If this component is turned off, the shots do nothing (useful for testing movement only).
/// </summary>
public class Boss_AmmunitionType : MonoBehaviour
{
    [SerializeField]
    [Tooltip(
        "Death: kills the player.\nVirus: contaminates clean energy, or fills virus energy when there is no clean energy.\nClean: adds clean energy to the player.")]
    private AmmunitionType ammunitionType;

    [Header("Death")]
    [SerializeField]
    [Tooltip("Kills and respawns the player. If empty, uses the Death Teleport inside the turret.")]
    private SpikeTeleport deathTeleporter;

    [SerializeField] [Range(1.5f, 10f)] [Tooltip("The amount of time before the laser could hit the player again!")]
    private float lockoutTime = 1.5f;

    [Header("Virus: Contaminate (player has clean energy)")]
    [SerializeField]
    [Tooltip("If true, one hit turns ALL of the player's clean energy into virus energy right away.")]
    private bool contaminateAllOnHit;

    [SerializeField]
    [Range(0f, 100f)]
    [Tooltip("Percent of the max battery that turns from clean energy into virus energy, per bullet or sniper shot.")]
    private float contaminatePercentPerHit = 20f;

    [SerializeField]
    [Range(0f, 100f)]
    [Tooltip("Percent of the max battery that turns from clean energy into virus energy, per second inside a beam.")]
    private float contaminatePercentPerSecond = 30f;

    [Header("Virus: Fill (player has no clean energy)")]
    [SerializeField]
    [Range(0f, 100f)]
    [Tooltip("Percent of the max battery added as new virus energy, per bullet or sniper shot.")]
    private float virusFillPercentPerHit = 10f;

    [SerializeField]
    [Range(0f, 100f)]
    [Tooltip("Percent of the max battery added as new virus energy, per second inside a beam.")]
    private float virusFillPercentPerSecond = 15f;

    [Header("Clean")] [SerializeField] [Tooltip("Clean energy added by one bullet or one sniper shot.")]
    private float cleanPerHit = 10f;

    [SerializeField] [Tooltip("Clean energy added per second while the player is inside a beam.")]
    private float cleanPerSecond = 20f;

    [Header("Death Look")]
    [SerializeField]
    [Tooltip("Material for beams, aim lines and bullets (use the death laser material).")]
    private Material deathLineMaterial;

    [SerializeField] [Tooltip("Color of beams and aim lines.")]
    private Color deathLineColor = Color.white;

    [SerializeField] [Tooltip("Color of laser bullets.")]
    private Color deathBulletColor = new Color(1f, 0.15f, 0.15f, 1f);

    [Header("Virus Look")]
    [SerializeField]
    [Tooltip("Material for beams, aim lines and bullets (use the virus beam material).")]
    private Material virusLineMaterial;

    [SerializeField] [Tooltip("Color of beams and aim lines.")]
    private Color virusLineColor = Color.white;

    [SerializeField] [Tooltip("Color of laser bullets.")]
    private Color virusBulletColor = new Color(0.85f, 0.45f, 1f, 1f);

    [Header("Clean Look")]
    [SerializeField]
    [Tooltip("Material for beams, aim lines and bullets (use the powered trail material).")]
    private Material cleanLineMaterial;

    [SerializeField] [Tooltip("Color of beams and aim lines.")]
    private Color cleanLineColor = new Color(0.55f, 1f, 0.45f, 1f);

    [SerializeField] [Tooltip("Color of laser bullets.")]
    private Color cleanBulletColor = new Color(0.45f, 1f, 0.35f, 1f);

    [Header("Sound")] [SerializeField] [Tooltip("Plays when a laser kills the player.")]
    private AudioClip deathClip;

    [SerializeField] [Tooltip("Plays when a Virus laser hits the player.")]
    private AudioClip virusHitClip;

    [SerializeField] [Tooltip("Plays when a Clean laser hits the player.")]
    private AudioClip cleanHitClip;

    [SerializeField] [Tooltip("While the player stays in a beam, the hit sound repeats this often (seconds).")]
    private float hitSoundInterval = 0.5f;

    [SerializeField] [Range(0f, 1f)] private float volume = 0.8f;

    private const float EmptyEnergy = 0.01f; // Less than this counts as no energy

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
                InfectPlayer(contaminatePercentPerHit, virusFillPercentPerHit);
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
                InfectPlayer(contaminatePercentPerSecond * deltaTime, virusFillPercentPerSecond * deltaTime);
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
    ///     Virus hit. Battery is the player's total energy, and Virus is the infected part of it,
    ///     so clean energy is Battery - Virus.
    ///     If the player has clean energy, part of it (or all of it) turns into virus energy. Total energy stays the same.
    ///     If the player has no clean energy, new virus energy is added. Total energy goes up.
    /// </summary>
    /// <param name="contaminatePercent"> Percent of the max battery to contaminate </param>
    /// <param name="fillPercent"> Percent of the max battery to fill with virus </param>
    private void InfectPlayer(float contaminatePercent, float fillPercent)
    {
        EnergyManager energyManager = PlayerRef.PlayerManager.EnergyManager;
        if (energyManager == null)
        {
            return;
        }

        float cleanEnergy = energyManager.Battery - energyManager.Virus;

        if (cleanEnergy > EmptyEnergy)
        {
            // Contaminate: clean energy turns into virus energy
            float amount = contaminateAllOnHit ? cleanEnergy : energyManager.MaxBattery * contaminatePercent / 100f;
            amount = Mathf.Min(amount, cleanEnergy);
            energyManager.Virus = Mathf.Min(energyManager.Virus + amount, energyManager.MaxVirus);
        }
        else
        {
            // Fill: no clean energy left, so new virus energy is added
            float amount = energyManager.MaxBattery * fillPercent / 100f;
            amount = Mathf.Min(amount, energyManager.MaxBattery - energyManager.Battery); // Room in the battery
            amount = Mathf.Min(amount, energyManager.MaxVirus - energyManager.Virus); // Room for virus
            if (amount > 0f)
            {
                energyManager.Battery += amount;
                energyManager.Virus += amount;
            }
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
}

