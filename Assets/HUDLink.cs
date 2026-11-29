using System;
using System.Reflection;
using UnityEngine;

// เชื่อม HUD กับสคริปต์ในเกมโดยไม่ต้องแก้สคริปต์เดิม
// วิธีใช้: ใส่สคริปต์นี้บน GameObject "HUD" แล้วลากคอมโพเนนต์ (Player, WaveManager, Skill)
// ลงช่องใน Inspector พร้อมพิมพ์ "ชื่อตัวแปร" ให้ตรงกับในสคริปต์ของคุณ (ตัวพิมพ์เล็ก-ใหญ่ต้องตรง)
public class HUDLink : MonoBehaviour
{
    [Serializable]
    public class Source
    {
        public Component target;          // ลากคอมโพเนนต์มาใส่
        public string fieldName = "";     // ชื่อตัวแปร เช่น currentHealth

        object cachedTarget;
        string cachedName;
        FieldInfo field;
        PropertyInfo prop;
        bool warned;

        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public bool TryRead(string label, out float value)
        {
            value = 0f;
            if (target == null || string.IsNullOrEmpty(fieldName)) return false;

            if (!ReferenceEquals(cachedTarget, target) || cachedName != fieldName)
            {
                cachedTarget = target;
                cachedName = fieldName;
                var type = target.GetType();
                field = type.GetField(fieldName, Flags);
                prop = field == null ? type.GetProperty(fieldName, Flags) : null;
                warned = false;
            }

            object raw = field != null ? field.GetValue(target)
                       : prop != null && prop.CanRead ? prop.GetValue(target)
                       : null;

            if (raw == null)
            {
                if (!warned)
                {
                    Debug.LogWarning($"[HUDLink] {label}: ไม่พบตัวแปร '{fieldName}' ใน {target.GetType().Name}", target);
                    warned = true;
                }
                return false;
            }

            if (raw is bool b) { value = b ? 1f : 0f; return true; }
            try { value = Convert.ToSingle(raw); return true; }
            catch
            {
                if (!warned)
                {
                    Debug.LogWarning($"[HUDLink] {label}: '{fieldName}' ไม่ใช่ตัวเลข", target);
                    warned = true;
                }
                return false;
            }
        }
    }

    [Header("Health")]
    public Source currentHP = new Source { fieldName = "currentHealth" };
    public Source maxHP = new Source { fieldName = "maxHealth" };
    [Tooltip("ใช้เมื่อไม่ได้ใส่ Max HP ด้านบน")]
    public float fallbackMaxHP = 50f;

    [Header("Speed")]
    public Source speed = new Source { fieldName = "moveSpeed" };

    [Header("Wave")]
    public Source wave = new Source { fieldName = "currentWave" };
    [Tooltip("ติ๊กถ้าตัวแปร wave ในสคริปต์นับจาก 0")]
    public bool waveStartsAtZero;

    [Header("Skill Overclock")]
    [Tooltip("ตัวแปรเวลาที่เหลือของสกิล (วินาที) หรือ bool ว่ากำลังทำงานอยู่")]
    public Source overclock = new Source { fieldName = "overclockTimer" };
    [Tooltip("ใช้เมื่อตัวแปรด้านบนเป็น bool: ระยะเวลาสกิล (วินาที)")]
    public float overclockDuration = 8f;

    bool overclockWasActive;

    void LateUpdate()
    {
        var hud = HUDManager.Instance;
        if (hud == null) return;

        if (currentHP.TryRead("Current HP", out float hp))
        {
            float max = maxHP.TryRead("Max HP", out float m) ? m : fallbackMaxHP;
            hud.SetHP(hp, max);
        }

        if (speed.TryRead("Speed", out float spd))
            hud.SetSpeed(spd);

        if (wave.TryRead("Wave", out float w))
            hud.SetWave(Mathf.RoundToInt(w) + (waveStartsAtZero ? 1 : 0));

        if (overclock.TryRead("Overclock", out float oc))
        {
            bool isBool = IsBoolField(overclock);
            if (isBool)
            {
                bool active = oc > 0.5f;
                if (active && !overclockWasActive) hud.ShowOverclock(overclockDuration);
                if (!active) hud.SetOverclockTime(0f);
                overclockWasActive = active;
            }
            else
            {
                hud.SetOverclockTime(oc);
            }
        }
    }

    static bool IsBoolField(Source s)
    {
        if (s.target == null) return false;
        const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var t = s.target.GetType();
        var fi = t.GetField(s.fieldName, f);
        if (fi != null) return fi.FieldType == typeof(bool);
        var pi = t.GetProperty(s.fieldName, f);
        return pi != null && pi.PropertyType == typeof(bool);
    }
}
