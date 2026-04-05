using UnityEngine;
using System.Collections;
using UnityEngine.Rendering;
public abstract class MovingObject : MonoBehaviour
{
    public float moveTime = 0.1f; // Time it will take object to move, in seconds.
    private float inverseMoveTime; // Used to make movement more efficient.
    private Rigidbody2D rb2D; // The Rigidbody2D component attached to this object.
    protected virtual void Start()
    {
        rb2D = GetComponent<Rigidbody2D>();
        inverseMoveTime = 1f / moveTime;
    }

    protected IEnumerator SmoothMovement(Vector3 end)
    {
        // distance remaining to move
        float sqrRemainingDistance = (transform.position - end).sqrMagnitude;

        while (sqrRemainingDistance > float.Epsilon)
        {
            // find a new position proportionally closer to the end, based on the moveTime
            Vector3 newPosition = Vector3.MoveTowards(rb2D.position, end, inverseMoveTime * Time.deltaTime);
            // call MovePosition on attached Rigidbody2D and move it to the calculated position.
            rb2D.MovePosition(newPosition);
            // recalculate the remaining distance after moving.
            sqrRemainingDistance = (transform.position - end).sqrMagnitude;
            // return and loop until sqrRemainingDistance is close enough to zero to end the function
            yield return null;
        }
    }
}
