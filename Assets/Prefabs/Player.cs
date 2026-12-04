using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class Player : MonoBehaviour {
    public GameObject slashPrefab;
    public GameObject cleavePrefab;
    public GameObject beamPrefab;

    public Sprite spriteFront;
    public Sprite spriteUp;
    public Sprite spriteDown;
    public Sprite spriteSide;

    private SpriteRenderer myRenderer;

    private Vector2 movement;
    private Rigidbody2D rb;
    private Collider2D myCollider;

    public float drainInterval = 7f;
    public int drainAmount = 1;
    private float lastDrainTime;

    public int attackDamage = 10;
    public float attackRange = 1.0f;

    public int cleaveDamage = 15;
    public float cleaveRadius = 1.5f;
    public float cleaveCooldown = 3f;
    private float lastCleaveTime;

    public int beamDamage = 20;
    public float beamLength = 5f;
    public float beamCooldown = 3f;
    private float lastBeamTime;

    [Header("Dash Settings")]
    public float dashSpeed = 18f;
    public float dashDuration = 0.15f;
    public float dashCooldown = 0.8f;
    public int dashFoodCost = 3; // Burns Carbs on dash
    private float lastDashTime = -10f;
    private bool isDashing = false;
    private Vector2 dashDirection;

    public bool IsInvulnerable => isDashing;

    private Vector2 facingDirection = Vector2.right;
    public float moveSpeed = 5f;
    public bool hasKey = false;

    void Start() {
        hasKey = false;
        myRenderer = GetComponentInChildren<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        myCollider = GetComponent<Collider2D>();

        // Re-apply passive relic stats on level load / Continue
        Inventory inv = FindAnyObjectByType<Inventory>();
        if (inv != null) {
            foreach (ItemData item in inv.items) {
                moveSpeed += item.speedModifier;
                attackDamage += item.attackDamageModifier;
            }
        }
    }

    void Update() {
        if (GameManager.instance.doingSetup || GameManager.instance.isGameOver) return;

        // Dynamic metabolic drain rate (ticks faster if Fats < 30 or Protein > 85)
        float currentDrainInterval = drainInterval * GameManager.instance.GetDrainIntervalMultiplier();
        if (Time.time >= lastDrainTime + currentDrainInterval) {
            if (GameManager.instance.carbs == 0 && GameManager.instance.fats == 0) {
                GameManager.instance.ChangeHP(-2); // Starvation burns HP
            } else {
                GameManager.instance.ChangeMacros(0, -drainAmount, -drainAmount);
                if (GameManager.instance.IsInHomeostasis()) {
                    GameManager.instance.ChangeHP(2); // Homeostasis regen
                }
            }

            lastDrainTime = Time.time;
        }

        if (isDashing) return;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        movement = new Vector2(horizontal, vertical).normalized;

        if (horizontal != 0 || vertical != 0) {
            facingDirection = movement;

            if (Mathf.Abs(vertical) > Mathf.Abs(horizontal)) {
                myRenderer.sprite = (vertical > 0) ? spriteUp : spriteDown;
                myRenderer.flipX = false;
            } else {
                myRenderer.sprite = spriteSide;
                myRenderer.flipX = (horizontal < 0);
            }
        } else {
            myRenderer.sprite = spriteFront;
        }

        // Dash input (Left Shift) - Cooldown doubles if Carbs < 30 (Hypoglycemia)
        float effectiveDashCooldown = (GameManager.instance.carbs < 30) ? dashCooldown * 2f : dashCooldown;
        if (Input.GetKeyDown(KeyCode.LeftShift)) {
            if (Time.time >= lastDashTime + effectiveDashCooldown) {
                StartCoroutine(DashRoutine());
            } else {
                Debug.Log("Dash is on cooldown!");
            }
        }

        // Basic attack (Space)
        if (Input.GetKeyDown(KeyCode.Space)) {
            Attack();
        }

        // Cleave skill (Q)
        if (Input.GetKeyDown(KeyCode.Q)) {
            if (Time.time >= lastCleaveTime + cleaveCooldown) {
                CleaveAttack();
                lastCleaveTime = Time.time;
            } else {
                Debug.Log("Cleave is on cooldown!");
            }
        }

        // Piercing Beam skill (E)
        if (Input.GetKeyDown(KeyCode.E)) {
            if (Time.time >= lastBeamTime + beamCooldown) {
                BeamAttack();
                lastBeamTime = Time.time;
            } else {
                Debug.Log("Beam is on cooldown!");
            }
        }
    }

    void FixedUpdate() {
        if (GameManager.instance.doingSetup) return;

        if (GameManager.instance.isGameOver) {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (isDashing) {
            rb.linearVelocity = dashDirection * dashSpeed;
            return;
        }

        // Apply Carbs/Fats speed multiplier to regular movement
        float currentMoveSpeed = moveSpeed * GameManager.instance.GetSpeedMultiplier();
        rb.linearVelocity = movement * currentMoveSpeed;
    }

    private IEnumerator DashRoutine() {
        isDashing = true;
        lastDashTime = Time.time;

        dashDirection = (movement != Vector2.zero) ? movement : facingDirection;

        // Dashing burns Carbs
        if (dashFoodCost > 0) {
            GameManager.instance.ChangeMacros(0, -dashFoodCost, 0);
        }

        Color originalColor = myRenderer.color;
        myRenderer.color = new Color(originalColor.r, originalColor.g, originalColor.b, 0.5f);

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        List<Collider2D> ignoredColliders = new List<Collider2D>();

        if (myCollider != null) {
            foreach (GameObject enemy in enemies) {
                Collider2D enemyCol = enemy.GetComponent<Collider2D>();
                if (enemyCol != null) {
                    Physics2D.IgnoreCollision(myCollider, enemyCol, true);
                    ignoredColliders.Add(enemyCol);
                }
            }
        }

        yield return new WaitForSeconds(dashDuration);

        if (myCollider != null) {
            foreach (Collider2D enemyCol in ignoredColliders) {
                if (enemyCol != null) {
                    Physics2D.IgnoreCollision(myCollider, enemyCol, false);
                }
            }
        }

        myRenderer.color = originalColor;
        isDashing = false;
    }

    void Attack() {
        int scaledDamage = Mathf.RoundToInt(attackDamage * GameManager.instance.GetMeleeMultiplier());
        Vector3 hitCenter = transform.position + (Vector3)(facingDirection * attackRange);

        if (slashPrefab != null) {
            GameObject slash = Instantiate(slashPrefab, hitCenter, Quaternion.identity);
            slash.transform.localScale = new Vector3(attackRange * 2, attackRange * 2, 1);
            Destroy(slash, 0.2f);
        }

        Collider2D[] hitObjects = Physics2D.OverlapCircleAll(hitCenter, attackRange);
        foreach (Collider2D obj in hitObjects) {
            Enemy hitEnemy = obj.GetComponent<Enemy>();
            if (hitEnemy != null) {
                hitEnemy.TakeDamage(scaledDamage);
            }
        }
    }

    void CleaveAttack() {
        // Heavy melee exertion burns 2 Protein
        GameManager.instance.ChangeMacros(-2, 0, 0);
        int scaledCleave = Mathf.RoundToInt(cleaveDamage * GameManager.instance.GetMeleeMultiplier());

        if (cleavePrefab != null) {
            GameObject cleave = Instantiate(cleavePrefab, transform.position, Quaternion.identity);
            cleave.transform.localScale = new Vector3(cleaveRadius * 2, cleaveRadius * 2, 1);
            Destroy(cleave, 0.2f);
        }

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(transform.position, cleaveRadius);
        foreach (Collider2D hit in hitEnemies) {
            if (hit.CompareTag("Enemy")) {
                hit.GetComponent<Enemy>().TakeDamage(scaledCleave);
            }
        }
    }

    void BeamAttack() {
        // Casting spells burns 5 Fats; low Fats (<30) causes aim jitter and shorter range
        GameManager.instance.ChangeMacros(0, 0, -5);

        float effectiveLength = beamLength * GameManager.instance.GetBeamLengthMultiplier();
        float jitterAngle = GameManager.instance.GetSpellJitterAngle();
        float baseAngle = Mathf.Atan2(facingDirection.y, facingDirection.x) * Mathf.Rad2Deg;
        float finalAngle = baseAngle + jitterAngle;

        Vector2 finalDirection = new Vector2(Mathf.Cos(finalAngle * Mathf.Deg2Rad), Mathf.Sin(finalAngle * Mathf.Deg2Rad));

        if (beamPrefab != null) {
            Vector3 spawnPos = transform.position + (Vector3)(finalDirection * (effectiveLength / 2f));
            Quaternion rotation = Quaternion.Euler(0, 0, finalAngle);

            GameObject beam = Instantiate(beamPrefab, spawnPos, rotation);
            beam.transform.localScale = new Vector3(effectiveLength, 0.5f, 1f);
            Destroy(beam, 0.2f);
        }

        RaycastHit2D[] hits = Physics2D.CircleCastAll(transform.position, 0.5f, finalDirection, effectiveLength);
        foreach (RaycastHit2D hit in hits) {
            if (hit.collider != null && hit.collider.CompareTag("Enemy")) {
                hit.collider.GetComponent<Enemy>().TakeDamage(beamDamage);
            }
        }
    }

    void OnDrawGizmos() {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, cleaveRadius);

        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, facingDirection * beamLength);
    }

    public bool ApplyItem(ItemData item) {
        Inventory inv = FindAnyObjectByType<Inventory>();

        if (inv != null && inv.Add(item)) {
            moveSpeed += item.speedModifier;
            attackDamage += item.attackDamageModifier;
            if (item.maxHealthModifier != 0) {
                GameManager.instance.maxHp += item.maxHealthModifier;
                GameManager.instance.ChangeHP(item.maxHealthModifier);
            }

            Debug.Log("Acquired Relic: " + item.itemName);
            return true;
        }

        return false;
    }

    private void OnCollisionEnter2D(Collision2D collision) {
        Wall hitWall = collision.gameObject.GetComponent<Wall>();
        if (hitWall != null) {
            hitWall.DamageWall(1);
            Debug.Log("Player smashed a wall!");
        }
    }

    private void OnTriggerEnter2D(Collider2D other) {
        if (other.CompareTag("Food")) {
            FoodPickup pickup = other.GetComponent<FoodPickup>();
            if (pickup != null) {
                pickup.Consume();
            } else {
                GameManager.instance.EatFood(10, 10, 10, 10);
                Destroy(other.gameObject);
            }
        } else if (other.CompareTag("Exit")) {
            if (hasKey) {
                Debug.Log("Player reached the exit. Loading next level...");
                GameManager.instance.RestartLevel();
                enabled = false;
            } else {
                Debug.Log("The exit is locked! Find the key first.");
            }
        } else if (other.CompareTag("Key")) {
            hasKey = true;
            Debug.Log("Key collected! The exit is unlocked.");
            Destroy(other.gameObject);
        }
    }
}