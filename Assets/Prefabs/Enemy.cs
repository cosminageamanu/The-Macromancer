using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("Combat & Stats")]
    public int hp = 55;
    public int playerDamage = 7;
    public float speed = 2.5f;
    public float wakeUpDistance = 6f;
    public float attackDistance = 1.1f; // 1 tile away, plus a tiny buffer
    public float attackCooldown = 1.5f;
    public float knockbackForce = 8f;
    public float hitFlashDuration = 1.5f; // How long the enemy stays red after being hit

    [Header("Cardinal Charger Settings")]
    public LayerMask wallLayer;
    public float wanderSpeed = 1.5f;
    public float chargeSpeed = 8.5f;
    public float axisTolerance = 0.6f; // How closely X or Y must line up
    public float windupDuration = 0.4f;
    public float normalRecoveryDuration = 0.5f;
    public float wallDazedDuration = 1.1f; // How long the enemy is dazed after slamming a wall
    public float wallBounceForce = 3.5f;
    public float dazedDamageMultiplier = 1.5f; // Bonus crit damage while wall-dazed
    public bool chargeSuperArmor = true; // Prevents stunlocking mid-charge

    [Header("Visuals & Telegraph")]
    public Sprite defaultSprite;
    public Sprite attackSprite;
    public LineRenderer telegraphLine;

    [Header("Ingredient Drops")]
    public GameObject[] ingredientDropPrefabs;
    [Range(0f, 1f)] public float ingredientDropChance = 0.65f;

    // --- STATE MACHINE INSTANCES ---
    private IEnemyState currentState;
    public EnemyIdleState idleState = new EnemyIdleState();
    public EnemyChaseState chaseState = new EnemyChaseState();
    public EnemyAttackState attackState = new EnemyAttackState();
    public EnemyChargeState chargeState = new EnemyChargeState();
    public EnemyStunState stunState = new EnemyStunState();

    // --- SHARED RUNTIME REFERENCES (Used by States) ---
    [HideInInspector] public Vector2 chargeDirection;
    [HideInInspector] public Transform target;
    [HideInInspector] public float nextAttackTime = 0f;
    [HideInInspector] public Animator anim;
    [HideInInspector] public Rigidbody2D rb;
    [HideInInspector] public Pathfinder pathfinder;
    [HideInInspector] public List<Vector3> currentPath;
    [HideInInspector] public int currentWaypointIndex = 0;
    [HideInInspector] public float pathUpdateTimer = 0f;

    // --- PRIVATE CACHED REFERENCES ---
    private Player targetPlayer;
    private SpriteRenderer myRenderer;
    private Material runtimeTelegraphMaterial;
    private Color originalColor;
    private Color stateTint;
    private bool isHitFlashing = false;
    private Vector3 originalVisualScale;
    private Vector3 originalVisualLocalPos;
    private Coroutine hitFlashCoroutine;

    // --- PUBLIC STATUS PROPERTIES ---
    public bool IsCharging => currentState == chargeState && chargeState.IsActivelyCharging;
    public bool IsDazed => currentState == chargeState && chargeState.IsWallDazed;

    // --- UNITY LIFECYCLE ---

    void Start()
    {
        if (GameManager.instance != null)
        {
            hp += (GameManager.instance.level - 1) * 15;
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            target = playerObj.transform;
            targetPlayer = playerObj.GetComponent<Player>();
        }

        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        pathfinder = FindAnyObjectByType<Pathfinder>();

        myRenderer = GetComponentInChildren<SpriteRenderer>();
        if (myRenderer != null)
        {
            originalColor = myRenderer.color;
            stateTint = originalColor;
            originalVisualScale = myRenderer.transform.localScale;
            originalVisualLocalPos = myRenderer.transform.localPosition;
        }

        SetupDefaultTelegraphLine();

        // Initialize the state machine
        currentState = idleState;
        currentState.EnterState(this);
    }

    void Update()
    {
        if (GameManager.instance == null || GameManager.instance.doingSetup) return;

        currentState?.UpdateState(this);
    }

    void FixedUpdate()
    {
        if (GameManager.instance == null || GameManager.instance.doingSetup) return;

        currentState?.FixedUpdateState(this);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (currentState != chargeState) return;

        if (collision.gameObject.CompareTag("Player"))
        {
            if (Time.time >= nextAttackTime)
            {
                OnAttack();
                nextAttackTime = Time.time + attackCooldown;
            }
            chargeState.OnHitObstacle(this, hitWall: false);
        }
        else if (((1 << collision.gameObject.layer) & wallLayer) != 0)
        {
            chargeState.OnHitObstacle(this, hitWall: true);
        }
    }

    private void OnDestroy()
    {
        // Clean up the dynamically created material so it doesn't leak memory
        if (runtimeTelegraphMaterial != null)
        {
            Destroy(runtimeTelegraphMaterial);
        }
    }

    void OnDrawGizmos()
    {
        if (currentPath != null)
        {
            Gizmos.color = Color.cyan;
            foreach (Vector3 waypoint in currentPath)
            {
                Gizmos.DrawSphere(waypoint, 0.2f);
            }
        }
    }

    // --- STATE MACHINE ---

    public void SwitchState(IEnemyState newState)
    {
        currentState.ExitState(this);
        currentState = newState;
        currentState.EnterState(this);
    }

    // --- COMBAT ---

    public void OnAttack()
    {
        // Check if the player is currently mid-dash (invulnerability frames)
        if (targetPlayer != null && targetPlayer.IsInvulnerable)
        {
            Debug.Log("Player dashed through the enemy attack!");
            return;
        }

        Debug.Log("Enemy attacks player for " + playerDamage + " damage!");

        // Taking a hit damages HP and degrades 2 Protein (tissue damage)
        if (GameManager.instance != null)
        {
            GameManager.instance.ChangeHP(-playerDamage);
            GameManager.instance.ChangeMacros(-2, 0, 0);
        }

        StartCoroutine(AttackAnimation());

        if (anim != null)
        {
            anim.SetTrigger("enemyAttack");
        }
    }

    public void TakeDamage(int damageAmount)
    {
        // Reward the player for baiting the Charger into a wall!
        if (IsDazed)
        {
            damageAmount = Mathf.RoundToInt(damageAmount * dazedDamageMultiplier);
            Debug.Log("CRIT! Wall-dazed enemy took bonus damage: " + damageAmount);
        }

        hp -= damageAmount;
        Debug.Log("Enemy took " + damageAmount + " damage! HP left: " + hp);

        if (hp <= 0)
        {
            Debug.Log("Enemy defeated!");
            HideTelegraphLine();
            TryDropIngredient();
            Destroy(gameObject);
            return;
        }

        // Mid-charge Super Armor: takes damage & flashes red, but won't get stunlocked out of the lunge
        if (chargeSuperArmor && IsCharging)
        {
            TriggerHitFlash();
            return;
        }

        // If already wall-dazed, keep the 1.1s crit window active while still applying hit flash & knockback
        if (IsDazed)
        {
            TriggerHitFlash();
            ApplyKnockback(0.5f);
            return;
        }

        // Switch to Stun State FIRST so ExitState() zeroes old velocity and resets state visuals
        SwitchState(stunState);
        TriggerHitFlash();
        ApplyKnockback(1f);
    }

    private void ApplyKnockback(float forceMultiplier)
    {
        if (target == null || rb == null) return;
        Vector2 knockbackDir = (transform.position - target.position).normalized;
        rb.AddForce(knockbackDir * (knockbackForce * forceMultiplier), ForceMode2D.Impulse);
    }

    private void TryDropIngredient()
    {
        if (ingredientDropPrefabs == null || ingredientDropPrefabs.Length == 0) return;
        if (Random.value > ingredientDropChance) return;

        GameObject chosenPrefab = ingredientDropPrefabs[Random.Range(0, ingredientDropPrefabs.Length)];
        if (chosenPrefab != null)
        {
            Instantiate(chosenPrefab, transform.position, Quaternion.identity);
        }
    }

    private IEnumerator AttackAnimation()
    {
        if (myRenderer != null && attackSprite != null)
        {
            myRenderer.sprite = attackSprite;
            yield return new WaitForSeconds(0.25f);
            myRenderer.sprite = defaultSprite;
        }
    }

    private void TriggerHitFlash()
    {
        if (hitFlashCoroutine != null) StopCoroutine(hitFlashCoroutine);
        hitFlashCoroutine = StartCoroutine(HitFlashCoroutine());
    }

    private IEnumerator HitFlashCoroutine()
    {
        if (myRenderer != null)
        {
            isHitFlashing = true;
            myRenderer.color = Color.red;
            yield return new WaitForSeconds(hitFlashDuration);
            isHitFlashing = false;
            myRenderer.color = stateTint; // Cleanly restores whatever tint the active state wants
        }
        hitFlashCoroutine = null;
    }

    // --- VISUAL HELPERS ---

    public void SetTint(Color color)
    {
        stateTint = color;
        if (myRenderer != null && !isHitFlashing) myRenderer.color = stateTint;
    }

    public void ResetTint()
    {
        stateTint = originalColor;
        if (myRenderer != null && !isHitFlashing) myRenderer.color = originalColor;
    }

    public void UpdateFacing(Vector2 moveDir)
    {
        if (myRenderer == null) return;
        if (Mathf.Abs(moveDir.x) > 0.05f) myRenderer.flipX = moveDir.x < 0f;
    }

    public void SetVisualSquash(float scaleX, float scaleY)
    {
        if (myRenderer == null) return;
        myRenderer.transform.localScale = new Vector3(
            originalVisualScale.x * scaleX,
            originalVisualScale.y * scaleY,
            originalVisualScale.z
        );
    }

    public void SetVisualJitter(float intensity)
    {
        // Only offset local position if the sprite lives on a child object so we never fight Rigidbody2D
        if (myRenderer == null || myRenderer.transform == transform) return;
        Vector2 offset = Random.insideUnitCircle * intensity;
        myRenderer.transform.localPosition = originalVisualLocalPos + new Vector3(offset.x, offset.y, 0f);
    }

    public void ResetVisualTransform()
    {
        if (myRenderer == null) return;
        myRenderer.transform.localScale = originalVisualScale;
        if (myRenderer.transform != transform)
        {
            myRenderer.transform.localPosition = originalVisualLocalPos;
        }
    }

    public void ShowTelegraphLine(Vector2 direction, float maxDistance)
    {
        if (telegraphLine == null) return;

        RaycastHit2D hit = Physics2D.Raycast(transform.position, direction, maxDistance, wallLayer);
        float dist = (hit.collider != null) ? hit.distance : maxDistance;

        Vector3 start = transform.position;
        Vector3 end = start + (Vector3)(direction.normalized * dist);
        start.z = -0.1f;
        end.z = -0.1f;

        telegraphLine.enabled = true;
        telegraphLine.positionCount = 2;
        telegraphLine.SetPosition(0, start);
        telegraphLine.SetPosition(1, end);
    }

    public void HideTelegraphLine()
    {
        if (telegraphLine != null)
        {
            telegraphLine.enabled = false;
        }
    }

    private void SetupDefaultTelegraphLine()
    {
        if (telegraphLine != null)
        {
            telegraphLine.enabled = false;
            return;
        }

        GameObject lineObj = new GameObject("ChargeTelegraph");
        lineObj.transform.SetParent(transform, false);

        telegraphLine = lineObj.AddComponent<LineRenderer>();
        telegraphLine.useWorldSpace = true;
        telegraphLine.startWidth = 0.14f;
        telegraphLine.endWidth = 0.06f;

        runtimeTelegraphMaterial = new Material(Shader.Find("Sprites/Default"));
        telegraphLine.material = runtimeTelegraphMaterial;

        telegraphLine.startColor = new Color(1f, 0.45f, 0.1f, 0.75f);
        telegraphLine.endColor = new Color(1f, 0.15f, 0.05f, 0.15f);
        telegraphLine.sortingOrder = (myRenderer != null) ? myRenderer.sortingOrder - 1 : 1;
        telegraphLine.enabled = false;
    }
}