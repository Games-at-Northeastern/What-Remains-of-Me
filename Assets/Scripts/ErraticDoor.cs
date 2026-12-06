using UnityEngine;

public class ErraticDoor : MonoBehaviour
{
    [Header("Door")]
    [SerializeField] private ControllableDoor door;
    [SerializeField] private Transform closedPoint;
    [SerializeField] private Transform openPoint;
    [SerializeField] private Collider2D doorwayBlocker;

    [Header("Infected Movement")]
    [SerializeField, Range(0f, 1f)] private float minimumOpening = 0.08f;
    [SerializeField, Range(0f, 1f)] private float maximumOpening = 0.25f;
    [SerializeField, Min(0.1f)] private float movementSpeed = 3f;

    [Header("Opening Time (Seconds)")]
    [SerializeField, Min(0.1f)] private float openingTime = 1.5f;

    [Header("Opening Sound")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip movementSound;

    private float timer;
    private float progress;
    private float openingStart;
    private float openingTimer;
    private bool isOpening;

    private void Start()
    {
        if (door == null || closedPoint == null || openPoint == null || doorwayBlocker == null)
        {
            Debug.LogError("Assign all ErraticDoor references.", this);
            enabled = false;
            return;
        }

        door.enabled = false;
        door.ShouldDisappear = false;

        door.transform.position = closedPoint.position;
        doorwayBlocker.enabled = true;
    }

    private void Update()
    {
        if (door.GetVirus() > 0.001f)
        {
            // Stop the opening sound if the door becomes infected again.
            if (isOpening && audioSource != null)
            {
                audioSource.Stop();
            }

            isOpening = false;
            timer += Time.deltaTime * movementSpeed * 2f;

            progress = Mathf.Lerp(minimumOpening, maximumOpening, Mathf.PingPong(timer, 1f));

            doorwayBlocker.enabled = true;
        }
        else
        {
            if (!isOpening)
            {
                isOpening = true;
                openingStart = progress;
                openingTimer = 0f;

                if (audioSource != null && movementSound != null)
                {
                    audioSource.clip = movementSound;
                    audioSource.loop = false;
                    audioSource.Play();
                }
            }

            if (progress < 1f)
            {
                openingTimer += Time.deltaTime;
                progress = Mathf.Lerp(openingStart, 1f, openingTimer / Mathf.Max(openingTime, 0.1f));

                if (progress >= 1f && audioSource != null)
                {
                    audioSource.Stop();
                }
            }

            doorwayBlocker.enabled = progress < 1f;
        }

        door.transform.position = Vector3.Lerp(closedPoint.position, openPoint.position, progress);
    }
}
