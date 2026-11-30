using System.Collections.Generic;
using UnityEngine;

// ระบบเสียงทั้งเกม (สร้างตัวเองอัตโนมัติ ไม่ต้องวางในฉาก)
// ไฟล์เสียงอยู่ที่ Assets/Resources/Audio/<ชื่อ>.wav  เช่น AudioManager.Play("shoot")
// โหลดครั้งแรกแล้วเก็บใน Dictionary<string, AudioClip> ครั้งต่อไปค้นหาได้ทันที (O(1))
public class AudioManager : MonoBehaviour
{
    public static float SfxVolume = 0.8f;
    public static float MusicVolume = 0.45f;

    private const int PoolSize = 12;

    private static AudioManager instance;

    private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, float> lastPlayTime = new Dictionary<string, float>();
    private AudioSource[] sfxPool;
    private int nextSource;
    private AudioSource musicSource;

    private static AudioManager Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("[AudioManager]");
                DontDestroyOnLoad(go);   // เพลงเล่นต่อเนื่องข้ามฉาก
                instance = go.AddComponent<AudioManager>();
            }
            return instance;
        }
    }

    private void Awake()
    {
        sfxPool = new AudioSource[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            sfxPool[i] = gameObject.AddComponent<AudioSource>();
            sfxPool[i].playOnAwake = false;
        }

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.ignoreListenerPause = true;
    }

    /// <param name="minInterval">กันเสียงเดียวกันเล่นซ้อนถี่เกินไป (วินาที)</param>
    public static void Play(string clipName, float volume = 1f, float pitchVariance = 0.05f, float minInterval = 0.03f)
    {
        var a = Instance;
        AudioClip clip = a.GetClip(clipName);
        if (clip == null) return;

        float now = Time.unscaledTime;
        if (a.lastPlayTime.TryGetValue(clipName, out float last) && now - last < minInterval) return;
        a.lastPlayTime[clipName] = now;

        AudioSource src = a.sfxPool[a.nextSource];
        a.nextSource = (a.nextSource + 1) % PoolSize;   // วนใช้ AudioSource แบบ Round-robin
        src.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
        src.PlayOneShot(clip, volume * SfxVolume);
    }

    public static void PlayMusic(string clipName, float volume = 1f)
    {
        var a = Instance;
        AudioClip clip = a.GetClip(clipName);
        if (clip == null) return;

        a.musicSource.volume = volume * MusicVolume;
        if (a.musicSource.clip == clip && a.musicSource.isPlaying) return;   // เล่นอยู่แล้ว ไม่เริ่มใหม่
        a.musicSource.clip = clip;
        a.musicSource.Play();
    }

    public static void StopMusic()
    {
        if (instance != null) instance.musicSource.Stop();
    }

    private AudioClip GetClip(string clipName)
    {
        if (!clipCache.TryGetValue(clipName, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Audio/" + clipName);
            if (clip == null) Debug.LogWarning($"AudioManager: ไม่พบไฟล์เสียง Resources/Audio/{clipName}");
            clipCache[clipName] = clip;   // เก็บแม้เป็น null จะได้ไม่เตือนซ้ำ
        }
        return clip;
    }
}
