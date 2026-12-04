using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour {
    public Inventory inventory;
    public GameObject iconPrefab;
    public Transform trackerPanel;

    void Start() {
        inventory = FindAnyObjectByType<Inventory>();

        if (inventory != null) {
            inventory.onItemChangedCallback += UpdateUI;
            UpdateUI();
        }
    }

    void UpdateUI() {
        foreach (Transform child in trackerPanel) {
            Destroy(child.gameObject);
        }

        // loop through the player's items and spawn a new icon for each one
        foreach (ItemData item in inventory.items) {
            GameObject newIcon = Instantiate(iconPrefab, trackerPanel);

            Image iconImage = newIcon.GetComponent<Image>();
            if (item.itemIcon != null) {
                iconImage.sprite = item.itemIcon;
            }
        }
    }

    void OnDestroy() {
        if (inventory != null) {
            inventory.onItemChangedCallback -= UpdateUI;
        }
    }
}