using System.Xml.Serialization;
using UnityEngine;

[ExecuteAlways]
public class WorldHorizontalLayout : MonoBehaviour
{
    public float spacing = 1.0f;
    public bool centerAlign = true;

    public Color multiply;

    public int renderLayer = 0;

    public Material clipBlack;

    [ContextMenu("Update Color")]
    void SetColor()
    {
        SpriteRenderer[] childSprites = GetComponentsInChildren<SpriteRenderer>();

        foreach (SpriteRenderer sr in childSprites)
        {
            // Color c = sr.color;
            // c.a *= multiply.a;
            sr.sortingOrder = renderLayer;
            //sr.color = Color.white;
            sr.sharedMaterial = clipBlack;
            //sr.sharedMaterial.SetColor("Multiply", multiply);
        }
    }

    [ContextMenu("Randomize Children")]
    void randomizeChilds()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            transform.GetChild(0).SetSiblingIndex(Random.Range(1, transform.childCount - 1));
        }
    }




    private void Update()
    {
        int activeCount = 0;
        for (int i = 0; i < transform.childCount; i++)
        {
            if (transform.GetChild(i).gameObject.activeSelf)
                activeCount++;
        }

        if (activeCount == 0)
            return;

        float totalWidth = (activeCount - 1) * spacing;
        float startX = centerAlign ? -totalWidth / 2f : 0f;

        int index = 0;
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (!child.gameObject.activeSelf)
                continue;

            child.localPosition = new Vector3(startX + (index * spacing), child.localPosition
            .y, child.localPosition.z);
            index++;
        }
    }
}
