using UnityEngine;

public sealed class QueueSound : MonoBehaviour
{
    public AudioSource murmur;
    public AudioSource cry;

    public void Begin()
    {
        murmur.volume = cry.volume = 0;
        if (murmur.clip) murmur.Play();
        if (cry.clip) cry.Play();
    }

    public void Fade(float intensity, float dt)
    {
        murmur.volume = Mathf.MoveTowards(murmur.volume, .42f * Mathf.Clamp01(intensity * 1.6f), dt * .18f);
        cry.volume = Mathf.MoveTowards(cry.volume, .45f * Mathf.InverseLerp(.25f, 1, intensity), dt * .18f);
    }
}
