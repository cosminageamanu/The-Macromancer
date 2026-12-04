using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    private IEnemyState currentState;

    public EnemyIdleState idleState = new EnemyIdleState();
    public EnemyChaseState chaseState = new EnemyChaseState();
    public EnemyAttackState attackState = new EnemyAttackState();
    public EnemyChargeState chargeState = new EnemyChargeState();
    public EnemyStunState stunState = new EnemyStunState();

    private Color originalColor;
    public float knockbackForce = 8f;
    public float hitFlashDuration = 1.5f; // how long the enemy is stunned after being hit
    private Coroutine hitFlashCoroutine;

    public float wakeUpDistance = 6f; 
    public float attackDistance = 1.1f; // 1 tile away, plus a tiny buffer
    public float speed = 2.5f;
    public int playerDamage = 7;
    public float attackCooldown = 1.5f;
    public int hp = 55;

    [Header("Cardinal Charger Settings")]
    public LayerMask wallLayer;
    public float wanderSpeed = 1.5f;
    public float chargeSpeed = 8.5f;
    public float axisTolerance = 0.6f; // How closely X or Y must line up
    [HideInInspector] public Vector2 chargeDirection;

    [HideInInspector] public Transform target;
    [HideInInspector] public float nextAttackTime = 0f;
    [HideInInspector] public Animator anim;
    [HideInInspector] public Rigidbody2D rb;

    // sprites
    public Sprite defaultSprite;
    public Sprite attackSprite;
    private SpriteRenderer myRenderer;

    // pathfinding
    [HideInInspector] public List<Vector3> currentPath;
    [HideInInspector] public int currentWaypointIndex = 0;
    [HideInInspector] public float pathUpdateTimer = 0f;

    public void SetTint(Color color) {
        if (myRenderer != null) myRenderer.color = color;
    }

    public void ResetTint() {
        if (myRenderer != null) myRenderer.color = originalColor;
    }

    private void OnCollisionEnter2D(Collision2D collision) {
        if (currentState == chargeState) {
            if (collision.gameObject.CompareTag("Player")) {
                if (Time.time >= nextAttackTime) {
                    OnAttack();
                    nextAttackTime = Time.time + attackCooldown;
                }
                chargeState.OnHitObstacle(this);
            } else if (((1 << collision.gameObject.layer) & wallLayer) != 0) {
                chargeState.OnHitObstacle(this);
            }
        }
    }

    void Start()
    {
        if (GameManager.instance != null) hp += (GameManager.instance.level  - 1) * 15;

        target = GameObject.FindGameObjectWithTag("Player").transform;
        anim = GetComponent<Animator>(); 
        rb = GetComponent<Rigidbody2D>();

        myRenderer = GetComponentInChildren<SpriteRenderer>();
        originalColor = myRenderer.color;

        // initialize the state machine
        currentState = idleState;
        currentState.EnterState(this);
    }

    void Update()
    {
        if (GameManager.instance.doingSetup) return;

        currentState?.UpdateState(this);
    }

    void FixedUpdate()
    {
        if (GameManager.instance.doingSetup) return;

        currentState?.FixedUpdateState(this);
    }

    public void OnAttack() {
        // Check if the player is currently mid-dash (invulnerability frames)
        if (target != null) {
            Player playerScript = target.GetComponent<Player>();
            if (playerScript != null && playerScript.IsInvulnerable) {
                Debug.Log("Player dashed through the enemy attack!");
                return;
            }
        }

        Debug.Log("Enemy attacks player for " + playerDamage + " damage!");

        // Taking a hit damages HP and degrades 2 Protein (tissue damage)
        GameManager.instance.ChangeHP(-playerDamage);
        GameManager.instance.ChangeMacros(-2, 0, 0);

        StartCoroutine(AttackAnimation());

        if (anim != null) {
            anim.SetTrigger("enemyAttack");
        }
    }

    public void SwitchState(IEnemyState newState) {
        currentState.ExitState(this);
        currentState = newState;      // swap to the new state
        currentState.EnterState(this);
    }

    // sprite swap
    private System.Collections.IEnumerator AttackAnimation()
    {
        if (myRenderer != null && attackSprite != null)
        {
            // swap to the angry sprite
            myRenderer.sprite = attackSprite;

            // wait for a fraction of a second
            yield return new WaitForSeconds(0.25f);

            // swap back to the normal sprite
            myRenderer.sprite = defaultSprite;
        }
    }

    public void TakeDamage(int damageAmount)
    {
        hp -= damageAmount;
        Debug.Log("Enemy took " + damageAmount + " damage! HP left: " + hp);
        StartCoroutine(HitFlashCoroutine());

        if (hp <= 0)
        {
            Debug.Log("Enemy defeated!");
            Destroy(gameObject); // deletes the enemy from the game
        }
        else {
            // force the enemy into the Stun State so they stop thinking/attacking
            SwitchState(stunState);

            // start/refresh the flash after SwitchState so ExitState doesn't reset the color back to normal
            if (hitFlashCoroutine != null) {
                StopCoroutine(hitFlashCoroutine);
            }
            hitFlashCoroutine = StartCoroutine(HitFlashCoroutine());

            // calculate the angle away from the player
            Vector2 knockbackDir = (transform.position - target.position).normalized;

            // apply the physical shove
            rb.AddForce(knockbackDir * knockbackForce, ForceMode2D.Impulse);

            
        }
    }

    private System.Collections.IEnumerator HitFlashCoroutine()
    {
        if (myRenderer != null) {
            myRenderer.color = Color.red;
            yield return new WaitForSeconds(hitFlashDuration);

            // Only reset to normal if the enemy hasn't already started a tinted charge phase
            if (currentState != chargeState) {
                myRenderer.color = originalColor;
            }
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
}
