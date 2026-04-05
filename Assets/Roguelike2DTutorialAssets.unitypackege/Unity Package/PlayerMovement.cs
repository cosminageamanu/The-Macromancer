using UnityEngine;
using static UnityEditor.Searcher.SearcherWindow.Alignment;

public class PlayerMovement : MovingObject
{
    // select BlockingLayer in the Unity editor to prevent the player from moving through walls
    public LayerMask BlockingLayer;

    private BoxCollider2D boxCollider;

    protected override void Start()
    {
        base.Start(); // call the Start method of the parent class (MovingObject)
        // get a reference to the BoxCollider2D component attached to the player
        boxCollider = GetComponent<BoxCollider2D>();

    }
    void Update()
    {
        //if it's not the player's turn, we exit the method to prevent input
        if (!GameManager.instance.playersTurn || GameManager.instance.doingSetup) return;

        // set by default to 0 every frame; will change if a key is pressed
        int horizontal = 0;
        int vertical = 0;

        horizontal = (int)(Input.GetAxisRaw("Horizontal"));
        vertical = (int)(Input.GetAxisRaw("Vertical"));

        // preventing diagonal movement: if horizontal is not 0, we set vertical to 0
        if (horizontal != 0)
        {
            vertical = 0;
        }

        if (vertical != 0 || horizontal != 0)
        {
            AttemptMove(horizontal, vertical);
        }
       
    }

    void AttemptMove(int xDir, int yDir)
    {
        Vector2 startPosition = transform.position;
        Vector2 endPosition = startPosition + new Vector2(xDir, yDir);

        // turn off the player's BoxCollider2D so that it doesn't interfere with the Linecast
        boxCollider.enabled = false;

        // cast a line from the start position to the end position and check if it hits anything on the BlockingLayer
        RaycastHit2D hit = Physics2D.Linecast(startPosition, endPosition, BlockingLayer);

        // turn the BoxCollider2D back on
        boxCollider.enabled = true;

        if (hit.transform == null)
        {
            StartCoroutine(SmoothMovement(endPosition));
            // subtract 1 from the player's food points for moving
            GameManager.instance.foodPoints--;
            Debug.Log("Player moved. Food points: " + GameManager.instance.foodPoints);
        }

        else
        {
            Wall hitWall = hit.transform.GetComponent<Wall>();
            if (hitWall != null)
            {
                hitWall.DamageWall(1);

                GameManager.instance.foodPoints--;
                Debug.Log("Player hit a wall. Food points: " + GameManager.instance.foodPoints);

            }
        }
        // check if the player has run out of food points and trigger game over if so
        if (GameManager.instance.foodPoints <= 0)
        {
            GameManager.instance.GameOver();
        }
        else
        {
            // call the GameManager's EndPlayerTurn method to end the player's turn and start the enemies' turn
            GameManager.instance.EndPlayerTurn();
        }
    }

    // is trigger
    private void OnTriggerEnter2D(Collider2D other)
    {
        // check if the object is a food
        if (other.CompareTag("Food"))
        {
            // add 10 food points and destroy the food object
            GameManager.instance.foodPoints += 10;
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

}
