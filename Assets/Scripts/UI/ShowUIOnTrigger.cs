using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Collider2D))]
public class ShowUIOnTrigger : MonoBehaviour
{
    [SerializeField] private GameObject target;
    [SerializeField] private float fadeDuration = 1f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Skip if the target is already showing
        if (!other.CompareTag("Player") || target.activeSelf)
        {
            return;
        }

        target.SetActive(true);

        foreach (Graphic graphic in target.GetComponentsInChildren<Graphic>(true))
        {
            graphic.canvasRenderer.SetAlpha(0f);
            graphic.CrossFadeAlpha(1f, fadeDuration, true);
        }
    }
}
