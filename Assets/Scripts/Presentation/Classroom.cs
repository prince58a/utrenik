using UnityEngine;

public sealed class Classroom : MonoBehaviour
{
    public Transform viewPoint;
    public HallTelevision television;
    [Tooltip("Плачущие дети по номеру спрайта костюма. Пустой слот сохраняет исходный вид.")]
    public Sprite[] cryingFaces;

    public Sprite CryingFace(Sprite original)
    {
        string label = original.name;
        int split = label.LastIndexOf('_');
        if (split >= 0 && int.TryParse(label.Substring(split+1),out int index) &&
            index >= 0 && index < cryingFaces.Length && cryingFaces[index])
            return cryingFaces[index];
        return original;
    }

    [Tooltip("Спрайты в порядке заполнения зала. Перемещайте их родительские объекты.")]
    public SpriteRenderer[] places;
    [Tooltip("Точка за дверью в локальных координатах зала.")]
    public Vector3 doorway = new Vector3(4.65f, 1f, -5.64f);
    const float SitTime = .48f;

    sealed class Guest
    {
        public Transform slot;
        public Vector3 seat, scale, aisle;
        public Quaternion rotation;
        public int step;
        public float distance, sit;
    }

    Guest[] guests;
    int count;
    public bool Entering => count > 0 && guests[count - 1].step == 0;
    public bool AllSeated => seated == count;
    int seated;

    public void Prepare()
    {
        gameObject.SetActive(true);
        count = seated = 0;
        if (guests != null)
            foreach (var g in guests)
                if (g != null) Restore(g);
        guests = new Guest[places.Length];
        foreach (var place in places) place.enabled = false;
    }

    static void Restore(Guest g)
    {
        g.slot.SetPositionAndRotation(g.seat, g.rotation);
        g.slot.localScale = g.scale;
    }

    public void Admit(Sprite sprite, string childName, Vector3 start)
    {
        var place = places[count];
        var slot = place.transform.parent;
        var g = new Guest {
            slot = slot, seat = slot.position, rotation = slot.rotation,
            scale = slot.localScale, aisle = slot.position - transform.right * .9f
        };
        g.aisle.y = start.y;
        guests[count++] = g;
        place.gameObject.name = childName;
        place.sprite = sprite;
        Fit(place, 2f);
        slot.position = start;
        slot.localScale = Vector3.one;
        place.enabled = true;
    }

    // Each occupied slot walks independently, including during the camera cut.
    public void Tick(float dt, float speed, Transform camera)
    {
        for (int i = 0; i < count; i++)
        {
            var g = guests[i];
            if (g.step == 3) continue;
            var slot = g.slot;
            Vector3 forward = Vector3.ProjectOnPlane(slot.position - camera.position, Vector3.up);
            var facing = forward.sqrMagnitude > .001f ? Quaternion.LookRotation(forward) : g.rotation;
            if (g.step < 2)
            {
                var target = g.step == 0 ? transform.TransformPoint(doorway) : g.aisle;
                var from = slot.position;
                from.y = target.y;
                var next = Vector3.MoveTowards(from, target, speed * dt);
                g.distance += Vector3.Distance(from, next);
                if (next == target) g.step++;
                else next.y += .035f * Mathf.Abs(Mathf.Sin(g.distance * 5.5f));
                slot.SetPositionAndRotation(next, facing);
                continue;
            }

            g.sit += dt;
            float t = Mathf.SmoothStep(0f, 1f, g.sit / SitTime);
            slot.position = Vector3.Lerp(g.aisle, g.seat, t);
            slot.rotation = Quaternion.Slerp(facing, g.rotation, t);
            slot.localScale = Vector3.Lerp(Vector3.one, g.scale * .9f, t);
            if (g.sit >= SitTime)
            {
                Restore(g);
                Fit(places[i], 1.8f);
                g.step = 3;
                seated++;
            }
        }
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
