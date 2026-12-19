using UnityEngine;

public sealed class Classroom : MonoBehaviour
{
    public Transform viewPoint;
    [Tooltip("Спрайты в порядке заполнения зала. Перемещайте их родительские объекты.")]
    public SpriteRenderer[] places;
    int count;

    public void Prepare()
    {
        count = 0;
        foreach (var place in places) place.enabled = false;
        gameObject.SetActive(false);
    }

    public void Admit(Sprite sprite, string childName)
    {
        var place = places[count++];
        place.gameObject.name = childName;
        place.sprite = sprite;
        Fit(place, 1.8f);
        place.enabled = true;
    }

    // Preserve the authored slot transform even for sprites with different pivots.
    public static void Fit(SpriteRenderer figure, float height)
    {
        var bounds = figure.sprite.bounds;
        float scale = height / bounds.size.y;
        figure.transform.localScale = Vector3.one * scale;
        figure.transform.localPosition = -bounds.center * scale;
    }
}
