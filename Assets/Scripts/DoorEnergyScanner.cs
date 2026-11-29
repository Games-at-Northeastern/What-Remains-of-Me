using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Checks the player's energy and virus to open a door.
/// Shows a different beam color and sound for each result.
/// Scanning does not consume the player's energy.
/// </summary>
public class DoorEnergyScanner : MonoBehaviour
{
    [Header("Door Settings")]
    [SerializeField] private ControllableDoor door;
    [SerializeField] private float requiredEnergy = 50f;
    [SerializeField] private bool virusAllowed = false;

    [Header("Timing")]
    [SerializeField] private float feedbackTime = 2f;
    [SerializeField] private float openingTime = 1f;

    [Header("Beam Colors")]
    [SerializeField] private Light2D beam;
    [SerializeField] private Color idleColor = Color.blue;
    [SerializeField] private Color successColor = Color.green;
    [SerializeField] private Color failureColor = Color.red;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource idleSource;
    [SerializeField] private AudioSource feedbackSource;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip idleSound;
    [SerializeField] private AudioClip successSound;
    [SerializeField] private AudioClip failureSound;

    private bool isScanning;
    private bool hasOpened;

    private void Start()
    {
        ReturnToIdle();
    }

    // Check the player when they enter the scan area.
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!enabled || !other.CompareTag("Player"))
        {
            return;
        }

        if (isScanning || hasOpened || door == null)
        {
            return;
        }

        var playerManager = PlayerRef.PlayerManager;

        if (playerManager == null || playerManager.EnergyManager == null)
        {
            return;
        }

        var energy = playerManager.EnergyManager;

        bool enoughEnergy = energy.Battery >= requiredEnergy;
        bool virusAccepted = virusAllowed || energy.Virus <= 0f;
        bool passed = enoughEnergy && virusAccepted;

        StartCoroutine(ShowScanResult(passed));
    }

    // Show the result, then open the door or return to idle.
    private IEnumerator ShowScanResult(bool passed)
    {
        isScanning = true;

        if (idleSource != null)
        {
            idleSource.Stop();
        }

        if (passed)
        {
            SetBeamColor(successColor);
            PlayFeedback(successSound);
        }
        else
        {
            SetBeamColor(failureColor);
            PlayFeedback(failureSound);
        }

        yield return new WaitForSeconds(feedbackTime);

        if (passed)
        {
            hasOpened = true;

            if (beam != null)
            {
                beam.enabled = false;
            }

            door.GraduallyFillDoor(openingTime);
        }
        else
        {
            ReturnToIdle();
        }

        isScanning = false;
    }

    // Show the idle color and loop the idle sound.
    private void ReturnToIdle()
    {
        SetBeamColor(idleColor);

        if (idleSource != null && idleSound != null)
        {
            idleSource.clip = idleSound;
            idleSource.loop = true;
            idleSource.Play();
        }
    }

    // Show the beam with the selected color.
    private void SetBeamColor(Color color)
    {
        if (beam != null)
        {
            beam.enabled = true;
            beam.color = color;
        }
    }

    // Play the result sound once.
    private void PlayFeedback(AudioClip clip)
    {
        if (feedbackSource != null && clip != null)
        {
            feedbackSource.PlayOneShot(clip);
        }
    }
}
