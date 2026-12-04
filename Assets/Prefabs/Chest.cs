using UnityEngine;

public class Chest : MonoBehaviour
{
    public ItemData contents;

    private void OnTriggerEnter2D(Collider2D collision) {
        if (collision.CompareTag("Player")) {
            bool wasPickedUp = collision.GetComponent<Player>().ApplyItem(contents);

            // only destroy the chest if the player actually took the item
            if (wasPickedUp) {
                Destroy(gameObject);
            }
        }
    }
}
