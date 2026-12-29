using UnityEngine;

internal static class MechanismAudio
{
    internal static AudioSource Create(Transform parent, string name, Vector3 position, float range)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        var source = obj.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 2f;
        source.maxDistance = range;
        source.dopplerLevel = 0f;
        return source;
    }

    internal static void Play(AudioSource source, AudioClip clip, float volume, float seconds = 0f, bool loop = false)
    {
        if (source == null || clip == null) return;
        source.Stop();
        source.clip = clip;
        source.loop = loop;
        source.volume = volume;
        source.pitch = seconds > 0f ? Mathf.Clamp(clip.length / seconds, .45f, 2f) : 1f;
        source.Play();
    }
}
