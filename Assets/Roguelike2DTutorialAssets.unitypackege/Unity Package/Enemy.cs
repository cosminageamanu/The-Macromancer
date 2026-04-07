using UnityEngine;

public class Enemy : MonoBehaviour
{
    public float speed = 2.5f;
    public int playerDamage = 10;
    public float attackCooldown = 1.5f; // time in seconds between attacks

    public int hp = 30;

    private Transform target; // reference to the player's position
    private float lastAttackTime; // time when the enemy last attacked
    private Animator anim;

    private Rigidbody2D rb;

    void Start()
    {
        target = GameObject.FindGameObjectWithTag("Player").transform; // find the player by tag and get its transform
        anim = GetComponent<Animator>(); // get the Animator component
        rb = GetComponent<Rigidbody2D>(); // grab the engine
    }

    void Update()
    {
        if (GameManager.instance == null || GameManager.instance.isGameOver) return; // if the player has been destroyed, do nothing

        // check if the enemy is close enough to attack and if the attack cooldown has passed
        if (Vector3.Distance(transform.position, target.position) <= 1.0f && Time.time - lastAttackTime >= attackCooldown)
        {
            OnAttack();
            lastAttackTime = Time.time;
        }
    }

    void FixedUpdate()
    {
        if (GameManager.instance == null || GameManager.instance.isGameOver) { 
            rb.linearVelocity = Vector2.zero; // stop moving if the player is gone or the game is over
            return;
        }

        // move smoothly using the physics engine so they get blocked by walls
        Vector2 direction = (target.position - transform.position).normalized;
        rb.linearVelocity = direction * speed;
    }

    void OnAttack()
    {
        Debug.Log("Enemy attacks player for " + playerDamage + " damage!"); // log the attack
        GameManager.instance.ChangeFood(-playerDamage); // subtract the damage from the player's food points

        if (anim != null)
        {
            anim.SetTrigger("enemyAttack");
        }
    }

    public void TakeDamage(int damageAmount)
    {
        hp -= damageAmount;
        Debug.Log("Enemy took " + damageAmount + " damage! HP left: " + hp);

        if (hp <= 0)
        {
            Debug.Log("Enemy defeated!");
            Destroy(gameObject); // deletes the enemy from the game
        }
    }
}
