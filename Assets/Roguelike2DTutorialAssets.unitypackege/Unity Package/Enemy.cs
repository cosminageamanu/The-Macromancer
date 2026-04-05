using UnityEngine;

public class Enemy : MovingObject
{
    public LayerMask BlockingLayer; // layer that the enemy will check for collisions
    public int playerDamage = 10;

    public Animator animator;
    private Transform target; // reference to the player's position
    private bool skipMove; // flag to determine if the enemy should skip its move

    protected override void Start()
    {
        base.Start(); // parent code
        target = GameObject.FindGameObjectWithTag("Player").transform; // find the player by tag and get its transform
        GameManager.instance.AddEnemyToList(this); // add this enemy to the GameManager's list of enemies
    }

    public void MoveEnemy()
    {
        if (skipMove)
        {
            skipMove = false; // reset the flag to allow movement on the next turn
            return; // skip this move
        }

        int xDir = 0;
        int yDir = 0;

        // compare x and y positions of the enemy and the player to determine the direction of movement
        if (Mathf.Abs(target.position.x - transform.position.x) < 0.1f)
        {
            yDir = target.position.y > transform.position.y ? 1 : -1; // move up or down
        }
        else
        {
            xDir = target.position.x > transform.position.x ? 1 : -1; // move right or left
        }

        Vector2 start = transform.position;
        Vector2 end = start + new Vector2(xDir, yDir);

        BoxCollider2D boxCollider = GetComponent<BoxCollider2D>();
        boxCollider.enabled = false;

        RaycastHit2D hit = Physics2D.Linecast(start, end, BlockingLayer); // cast a line to check for collisions
        boxCollider.enabled = true;

        if (hit.transform == null)
        {
            StartCoroutine(SmoothMovement(end));
        }
        else if (hit.transform.tag == "Player") // Using raw tag check just in case!
        {
            Debug.Log("Enemy successfully recognized the Player tag! Attacking now.");
            OnAttack();
        }
        else
        {
            Debug.Log("Enemy hit something, but its tag was: '" + hit.transform.tag + "' instead of 'Player'");
        }

        skipMove = true; // set the flag to skip the next move
    }

    void OnAttack()
    {
        Debug.Log("Enemy attacks player for " + playerDamage + " damage!"); // log the attack
        GameManager.instance.foodPoints -= playerDamage; // subtract the damage from the player's food points

        Animator anim = GetComponent<Animator>();
        if (anim != null)
        {
            anim.SetTrigger("enemyAttack");
        }
    }
}
