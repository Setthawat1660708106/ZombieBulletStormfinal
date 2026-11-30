using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Rigidbody2D), typeof(EffectManager))]
public class Player : MonoBehaviour, IDamageable
{
    [SerializeField] private PlayerStatus status = new PlayerStatus();
    [SerializeField] private Bullet bulletPrefab;
    [SerializeField] private float muzzleDistance = 0.6f;
    [SerializeField] private SpriteRenderer sprite; // optional: flips to face the mouse

    [Header("Map Bounds (กันเดินออกนอกแมพ)")]
    [SerializeField] private bool clampToMap = true;
    [Tooltip("Tilemap ที่เป็นขอบเขตแมพ ถ้าว่างไว้จะใช้ขอบจอของ Main Camera แทน")]
    [SerializeField] private Tilemap mapTilemap;
    [Tooltip("ระยะเว้นจากขอบ (ครึ่งหนึ่งของความกว้างตัวละครโดยประมาณ)")]
    [SerializeField] private float edgePadding = 0.4f;

    private Rigidbody2D rb;
    private EffectManager effects;
    private Camera cam;
    private SpriteRenderer bodySprite;     // ใช้กระพริบแดงตอนโดนตี
    private Color bodyColor = Color.white;
    private Coroutine hurtFlash;

    // Input actions created in code, so no Input Actions asset is needed.
    private InputAction moveAction;
    private InputAction fireAction;

    private Vector2 moveInput;
    private Vector2 aimDir = Vector2.right;
    private float nextFireTime;
    public event System.Action Died;
    public PlayerStatus Status => status;
    public EffectManager Effects => effects;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        effects = GetComponent<EffectManager>();
        cam = Camera.main;
        status.Init();
        bodySprite = sprite != null ? sprite : GetComponentInChildren<SpriteRenderer>();
        if (bodySprite != null) bodyColor = bodySprite.color;
        if (mapTilemap != null) mapTilemap.CompressBounds(); // ตัดช่องว่างที่ไม่มี Tile ออก

        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");

        fireAction = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
    }

    private void OnEnable()
    {
        moveAction.Enable();
        fireAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
        fireAction.Disable();
    }

    private void Update()
    {
        moveInput = Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
        UpdateAim();
        if (fireAction.IsPressed() && Time.time >= nextFireTime) Shoot();
    }

    private void FixedUpdate()
    {
        Vector2 velocity = moveInput * GetCurrentSpeed();

        if (clampToMap && TryGetMapBounds(out Vector2 min, out Vector2 max))
        {
            Vector2 pos = rb.position;

            // ถ้าอยู่นอกขอบอยู่แล้ว (เช่น โดนชนกระเด็น) ดึงกลับเข้ามา
            Vector2 clamped = new Vector2(Mathf.Clamp(pos.x, min.x, max.x), Mathf.Clamp(pos.y, min.y, max.y));
            if (clamped != pos)
            {
                rb.position = clamped;
                pos = clamped;
            }

            // ไม่ให้เดินต่อไปทางที่ออกนอกขอบ (ยังเดินเลียบขอบได้)
            Vector2 next = pos + velocity * Time.fixedDeltaTime;
            if ((next.x < min.x && velocity.x < 0f) || (next.x > max.x && velocity.x > 0f)) velocity.x = 0f;
            if ((next.y < min.y && velocity.y < 0f) || (next.y > max.y && velocity.y > 0f)) velocity.y = 0f;
        }

        rb.linearVelocity = velocity;
    }

    // ขอบเขตแมพในพิกัดโลก (หักระยะ edgePadding แล้ว)
    private bool TryGetMapBounds(out Vector2 min, out Vector2 max)
    {
        if (mapTilemap != null)
        {
            Bounds local = mapTilemap.localBounds;
            min = mapTilemap.transform.TransformPoint(local.min);
            max = mapTilemap.transform.TransformPoint(local.max);
        }
        else if (cam != null && cam.orthographic)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            Vector2 c = cam.transform.position;
            min = new Vector2(c.x - halfW, c.y - halfH);
            max = new Vector2(c.x + halfW, c.y + halfH);
        }
        else
        {
            min = max = Vector2.zero;
            return false;
        }

        min += Vector2.one * edgePadding;
        max -= Vector2.one * edgePadding;
        return min.x < max.x && min.y < max.y;
    }

    private void UpdateAim()
    {
        if (Mouse.current == null || cam == null) return;

        Vector2 screen = Mouse.current.position.ReadValue();
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        Vector2 dir = (Vector2)world - (Vector2)transform.position;
        if (dir.sqrMagnitude > 0.0001f) aimDir = dir.normalized;

        if (sprite != null) sprite.flipX = aimDir.x < 0f; // assumes the sprite faces right
    }

    public void Shoot()
    {
        if (bulletPrefab == null) return;

        float rate = status.FireRate * effects.GetFireRateMultiplier();
        nextFireTime = Time.time + 1f / rate;

        Vector2 spawnPos = (Vector2)transform.position + aimDir * muzzleDistance;
        Bullet bullet = Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
        bullet.Init(GetCurrentDamage(), aimDir);
        AudioManager.Play("shoot", 0.35f, 0.08f, 0.05f);
    }

    // Values after buffs/debuffs are applied
    public int GetCurrentDamage() =>
        Mathf.RoundToInt(status.GetBaseDamage() * effects.GetDamageMultiplier());

    public float GetCurrentSpeed() =>
        status.MoveSpeed * effects.GetSpeedMultiplier();

    public void TakeDamage(int amount)
    {
        if (status.Hp <= 0) return;

        // Feedback: เสียง + จอสั่น + ตัวเลขดาเมจสีแดง + ตัวกระพริบแดง
        AudioManager.Play("hurt", 0.8f, 0.05f, 0.12f);
        CameraShake.Shake(0.18f, 0.2f);
        DamagePopup.Spawn(transform.position + Vector3.up * 0.6f, amount, new Color(1f, 0.3f, 0.3f));
        if (bodySprite != null && isActiveAndEnabled)
        {
            if (hurtFlash != null) StopCoroutine(hurtFlash);
            hurtFlash = StartCoroutine(HurtFlash());
        }

        if (status.TakeDamage(amount)) Die();
    }

    private IEnumerator HurtFlash()
    {
        bodySprite.color = new Color(1f, 0.35f, 0.35f);
        yield return new WaitForSeconds(0.1f);
        bodySprite.color = bodyColor;
        hurtFlash = null;
    }

    public void Die()
    {
        Debug.Log("Player died");
        rb.linearVelocity = Vector2.zero;
        if (bodySprite != null) bodySprite.color = bodyColor;
        CameraShake.Shake(0.35f, 0.4f);
        enabled = false;
        Died?.Invoke();
    }
}
