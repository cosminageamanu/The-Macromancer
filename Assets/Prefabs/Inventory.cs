using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour {

    public delegate void OnItemChanged();
    public OnItemChanged onItemChangedCallback;

    public int space = 10;
    public List<ItemData> items = new List<ItemData>();

    // picking up a chest
    public bool Add(ItemData item) {
        if (items.Count >= space) {
            Debug.Log("Inventory full!");
            return false;
        }

        if (items.Contains(item)) {
            Debug.Log("You already have the " + item.itemName + "!");
            return false;
        }

        items.Add(item);

        // tell the UI to refresh its icons
        if (onItemChangedCallback != null) onItemChangedCallback.Invoke();

        return true;
    }

    // if the player drops or consumes an item
    public void Remove(ItemData item) {
        items.Remove(item);

        if (onItemChangedCallback != null) onItemChangedCallback.Invoke();
    }

    public void Clear() {
        items.Clear();
        onItemChangedCallback?.Invoke();
    }
}