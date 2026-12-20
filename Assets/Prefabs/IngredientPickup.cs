using UnityEngine;

/// <summary>
/// Collectible raw ingredient dropped by enemies or spawned in dungeon rooms.
/// Requires a Collider2D with "Is Trigger" checked.
/// </summary>
public class IngredientPickup : MonoBehaviour
{
    [Header("Ingredient Settings")]
    public IngredientType ingredientType = IngredientType.Protein;
    public int amount = 1;

    [Header("Juice (Idle Bob)")]
    public float bobAmplitude = 0.08f;
    public float bobSpeed = 3.5f;

    private Vector3 startPos;

    private void Start()
    {
        startPos = transform.position;
    }

    private void Update()
    {
        float offset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        transform.position = startPos + new Vector3(0f, offset, 0f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (CookingManager.instance != null)
        {
            CookingManager.instance.AddIngredient(ingredientType, amount);
            Destroy(gameObject);
        }
        else
        {
            Debug.LogWarning("IngredientPickup: No CookingManager found in scene! Attach CookingManager to your GameManager.");
        }
    }
}