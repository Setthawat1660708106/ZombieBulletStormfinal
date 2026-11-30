using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ScoreEntry
{
    public int wave;
    public int kills;
    public float time;
    public bool victory;
}

// ตารางคะแนนสูงสุด 5 อันดับ เก็บใน PlayerPrefs (อยู่ในเครื่องแม้ปิดเกม)
// List ถูกเรียงจากดีที่สุดไปแย่สุดเสมอ: เพิ่มคะแนนใหม่ด้วย Insertion (หาตำแหน่งแล้วแทรก) O(n)
public static class HighScores
{
    public const int MaxEntries = 5;
    private const string PrefsKey = "ZBS_HighScores";

    [Serializable]
    private class Wrapper
    {
        public List<ScoreEntry> entries = new List<ScoreEntry>();
    }

    public static List<ScoreEntry> Load()
    {
        string json = PlayerPrefs.GetString(PrefsKey, "");
        if (string.IsNullOrEmpty(json)) return new List<ScoreEntry>();

        try
        {
            var w = JsonUtility.FromJson<Wrapper>(json);
            return w?.entries ?? new List<ScoreEntry>();
        }
        catch (Exception)
        {
            return new List<ScoreEntry>();
        }
    }

    /// <summary>บันทึกผล คืนอันดับที่ได้ (0 = อันดับ 1) หรือ -1 ถ้าไม่ติด Top 5</summary>
    public static int Submit(ScoreEntry entry)
    {
        List<ScoreEntry> list = Load();

        int index = 0;
        while (index < list.Count && !IsBetter(entry, list[index])) index++;
        if (index >= MaxEntries) return -1;

        list.Insert(index, entry);
        if (list.Count > MaxEntries) list.RemoveAt(list.Count - 1);

        Save(list);
        return index;
    }

    public static ScoreEntry Best()
    {
        List<ScoreEntry> list = Load();
        return list.Count > 0 ? list[0] : null;
    }

    // เกณฑ์: ชนะ > ไปได้ Wave สูงกว่า > ฆ่าได้มากกว่า > ใช้เวลาน้อยกว่า
    public static bool IsBetter(ScoreEntry a, ScoreEntry b)
    {
        if (a.victory != b.victory) return a.victory;
        if (a.wave != b.wave) return a.wave > b.wave;
        if (a.kills != b.kills) return a.kills > b.kills;
        return a.time < b.time;
    }

    public static string FormatTime(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return $"{s / 60:00}:{s % 60:00}";
    }

    private static void Save(List<ScoreEntry> list)
    {
        PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(new Wrapper { entries = list }));
        PlayerPrefs.Save();
    }
}
