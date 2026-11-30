using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// ดาเมจของผู้เล่นตั้งแต่ Wave ที่กำหนดเป็นต้นไป
[Serializable]
public class DamageTier
{
    public int fromWave = 5;
    public int damage = 12;
}

public class WaveManager : MonoBehaviour
{
    [SerializeField] private List<WaveData> waves = new List<WaveData>();
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private Player player;
    [SerializeField] private DropTable dropTable;         // optional: item drops
    [SerializeField] private float spawnInterval = 0.5f;
    [SerializeField] private float timeBetweenWaves = 3f;
    [SerializeField] private int maxAlive = 40;           // cap on zombies on screen at once

    [Header("Player Damage per Wave")]
    [Tooltip("Wave 1-4 = ดาเมจเริ่มต้นของผู้เล่น, Wave 5-10 = 12, Wave 11 ขึ้นไป = 14")]
    [SerializeField] private List<DamageTier> damageTiers = new List<DamageTier>
    {
        new DamageTier { fromWave = 5,  damage = 12 },
        new DamageTier { fromWave = 11, damage = 14 },
    };

    // Queue: zombies waiting to spawn, in the order they will appear.
    private readonly Queue<ZombieData> spawnQueue = new Queue<ZombieData>();
    private readonly List<Zombie> aliveZombies = new List<Zombie>();
    private int currentWave;
    private int kills;
    private Zombie currentBoss;
    private bool currentWaveIsBoss;
    private int startingDamage;            // ดาเมจเริ่มต้นของผู้เล่น (ใช้ก่อนถึง Tier แรก)
    private SpriteRenderer playerSprite;   // ใช้คัดลอก Sorting Layer / Order ให้ซอมบี้

    public int CurrentWave => currentWave;
    public int Kills => kills;
    public Zombie CurrentBoss => currentBoss;      // บอสที่ยังมีชีวิต (null = ไม่มี)
    public bool CurrentWaveIsBoss => currentWaveIsBoss;
    public int ZombiesRemaining => spawnQueue.Count + aliveZombies.Count;
    public IReadOnlyList<Zombie> AliveZombies => aliveZombies;

    public event Action<int> WaveStarted;
    public event Action<int> WaveCleared;
    public event Action AllWavesCleared;

    private void Start()
    {
        if (player == null) player = FindAnyObjectByType<Player>();

        if (player == null || spawnPoints == null || spawnPoints.Length == 0 || waves.Count == 0)
        {
            Debug.LogError("WaveManager: assign Player, Spawn Points and at least one Wave Data.");
            return;
        }

        startingDamage = player.Status.GetBaseDamage();
        StartCoroutine(RunWaves());
    }

    private IEnumerator RunWaves()
    {
        yield return new WaitForSeconds(timeBetweenWaves);

        foreach (var wave in waves)
        {
            StartWave(wave);

            // Spawn everything in the queue, but never exceed maxAlive.
            while (spawnQueue.Count > 0)
            {
                if (!player.isActiveAndEnabled) yield break;
                if (aliveZombies.Count < maxAlive) SpawnNext();
                yield return new WaitForSeconds(spawnInterval);
            }

            // Wait until every zombie of this wave is dead.
            while (aliveZombies.Count > 0)
            {
                if (!player.isActiveAndEnabled) yield break;
                yield return null;
            }

            OnWaveCleared();
            yield return new WaitForSeconds(timeBetweenWaves);
        }

        Debug.Log("All waves cleared!");
        AllWavesCleared?.Invoke();
    }

    public void StartWave(WaveData wave)
    {
        currentWave = wave.waveNumber;
        ApplyDamageTier(currentWave);

        currentWaveIsBoss = wave.isBossWave;

        // Build the list, shuffle it (Fisher-Yates) so zombie types are mixed, then enqueue.
        // บอสแยกไว้อีก List แล้วต่อท้าย Queue → บอสออกมาเป็นตัวสุดท้ายของ Wave เสมอ
        var list = new List<ZombieData>();
        var bosses = new List<ZombieData>();
        foreach (var entry in wave.entries)
        {
            if (entry.zombie == null || entry.zombie.prefab == null)
            {
                Debug.LogWarning($"Wave {wave.waveNumber}: a spawn entry has no ZombieData/prefab, skipped.");
                continue;
            }
            var target = entry.zombie.isBoss ? bosses : list;
            for (int i = 0; i < entry.count; i++) target.Add(entry.zombie);
        }

        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }

        spawnQueue.Clear();
        foreach (var z in list) spawnQueue.Enqueue(z);
        foreach (var b in bosses) spawnQueue.Enqueue(b);

        AudioManager.Play(wave.isBossWave ? "boss_wave" : "wave_start", 0.8f, 0f, 0f);

        Debug.Log($"Wave {currentWave} start: {spawnQueue.Count} zombies{(wave.isBossWave ? " (BOSS)" : "")}");
        WaveStarted?.Invoke(currentWave);
    }

    public void SpawnNext()
    {
        if (spawnQueue.Count == 0) return;

        ZombieData data = spawnQueue.Dequeue();
        Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];

        // วางซอมบี้ให้อยู่ระนาบ Z เดียวกับผู้เล่น
        Vector3 spawnPos = point.position;
        spawnPos.z = player.transform.position.z;

        Zombie zombie = Instantiate(data.prefab, spawnPos, Quaternion.identity);
        MatchPlayerSorting(zombie);

        // บอสเลือดเพิ่มตาม Wave: Wave 5 = x1, Wave 10 = x2, Wave 15 = x3
        float hpMultiplier = data.isBoss ? Mathf.Max(1f, currentWave / 5f) : 1f;
        zombie.Init(data, player, hpMultiplier);
        if (data.isBoss) currentBoss = zombie;
        zombie.Died += OnZombieDied;
        aliveZombies.Add(zombie);
    }

    // ให้ซอมบี้ทุกตัวอยู่ Sorting Layer และ Order in Layer เดียวกับผู้เล่น (ไม่ถูกพื้น/Tilemap ทับ)
    private void MatchPlayerSorting(Zombie zombie)
    {
        if (playerSprite == null) playerSprite = player.GetComponentInChildren<SpriteRenderer>();
        if (playerSprite == null) return;

        foreach (var sr in zombie.GetComponentsInChildren<SpriteRenderer>(true))
        {
            sr.sortingLayerID = playerSprite.sortingLayerID;
            sr.sortingOrder = playerSprite.sortingOrder;
        }
    }

    public void OnZombieDied(Zombie zombie)
    {
        zombie.Died -= OnZombieDied;
        aliveZombies.Remove(zombie);
        kills++;
        if (zombie == currentBoss) currentBoss = null;

        if (dropTable != null) dropTable.TryDrop(zombie);
    }

    public void OnWaveCleared()
    {
        Debug.Log($"Wave {currentWave} cleared");
        AudioManager.Play("wave_clear", 0.8f, 0f, 0f);
        WaveCleared?.Invoke(currentWave);
    }

    // ตั้งดาเมจของผู้เล่นตาม Tier ของ Wave ปัจจุบัน (เลือก Tier ที่ fromWave สูงสุดแต่ไม่เกิน Wave นี้)
    public void ApplyDamageTier(int wave)
    {
        int damage = startingDamage;
        int bestFrom = int.MinValue;
        foreach (var tier in damageTiers)
        {
            if (tier != null && wave >= tier.fromWave && tier.fromWave > bestFrom)
            {
                bestFrom = tier.fromWave;
                damage = tier.damage;
            }
        }

        if (player.Status.GetBaseDamage() == damage) return;
        player.Status.SetBaseDamage(damage);
        Debug.Log($"Wave {wave}: Player Base Damage = {damage}");
    }
}
