using UnityEngine;

public class FoodPickup : MonoBehaviour {
    public string foodName = "Dungeon Ration";

    [Header("Randomized Macro Ranges")]
    public Vector2Int proteinRange = new Vector2Int(5, 15);
    public Vector2Int carbsRange = new Vector2Int(10, 25);
    public Vector2Int fatsRange = new Vector2Int(5, 15);
    public int hpRestore = 10;

    public void Consume() {
        int p = Random.Range(proteinRange.x, proteinRange.y + 1);
        int c = Random.Range(carbsRange.x, carbsRange.y + 1);
        int f = Random.Range(fatsRange.x, fatsRange.y + 1);

        GameManager.instance.EatFood(hpRestore, p, c, f);
        Debug.Log($"Ate {foodName}: +{hpRestore} HP | +{p}P / +{c}C / +{f}F");
        Destroy(gameObject);
    }
}