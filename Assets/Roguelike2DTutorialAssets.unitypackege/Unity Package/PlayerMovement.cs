using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private Vector2 movement; // the player's movement direction
    private Rigidbody2D rb;

    public int attackDamage = 15;
    public float attackRange = 1.2f; // How far your sword reaches
    public float attackCooldown = 0.5f; // Prevents you from instantly killing everything by mashing Spacebar
    private float lastAttackTime;

    public float moveSpeed = 5f; // speed at which the player moves

    void Start()
    {
        // Get the Rigidbody2D component so the physics engine can move us
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (GameManager.instance.isGameOver) return;

        // get input
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        // combine them into a direction and normalize so diagonal movement isn't twice as fast
        movement = new Vector2(horizontal, vertical).normalized;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            // Only attack if the cooldown has finished
            if (Time.time >= lastAttackTime + attackCooldown)
            {
                Attack();
                lastAttackTime = Time.time;
            }
        }

    }

    void FixedUpdate()
    {
        if (GameManager.instance.isGameOver)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        // set the velocity of the player to move them using the physics engine so they get blocked by walls
        rb.linearVelocity = movement * moveSpeed;
    }

    void Attack()
    {
        Debug.Log("Player swings their weapon!");

        // draw an invisible circle around the player and grab ALL colliders touching it
        Collider2D[] hitObjects = Physics2D.OverlapCircleAll(transform.position, attackRange);

        // loop through everything we hit
        foreach (Collider2D obj in hitObjects)
        {
            // check if the object we hit has an Enemy script attached
            Enemy hitEnemy = obj.GetComponent<Enemy>();

            // if it DOES have the script, deal damage to it
            if (hitEnemy != null)
            {
                hitEnemy.TakeDamage(attackDamage);
            }
        }
    }

    // check for solid crash
    private void OnCollisionStay2D(Collision2D collision)
    {
        // did we crash into a breakable wall?
        Wall hitWall = collision.gameObject.GetComponent<Wall>();

        if (hitWall != null)
        {
            hitWall.DamageWall(1);
            Debug.Log("Player smashed a wall!");
        }
    }

    // is trigger
    private void OnTriggerEnter2D(Collider2D other)
    {
        // check if the object is a food
        if (other.CompareTag("Food"))
        {
            // add 10 food points and destroy the food object
            GameManager.instance.ChangeFood(10);
            Debug.Log("Player collected food. Food points: " + GameManager.instance.foodPoints);
            Destroy(other.gameObject);
        }

        else if (other.CompareTag("Exit"))
        {
            // load the next level
            Debug.Log("Player reached the exit. Loading next level...");
            GameManager.instance.RestartLevel();
            enabled = false;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
