using System.Collections.Generic;
using UnityEngine;

public class ItemDatabase : MonoBehaviour {

    public ItemData[] allItemsInGame;

    // O(1) time complexity
    private Dictionary<string, ItemData> itemLookupTable = new Dictionary<string, ItemData>();

    void Awake() {
        // builds the dictionary when the game starts
        foreach (ItemData item in allItemsInGame) {
            if (item != null && !itemLookupTable.ContainsKey(item.itemName)) {
                itemLookupTable.Add(item.itemName, item);
            }
        }
    }

    // the save system will call this method to turn strings back into objects
    public ItemData GetItemByName(string name) {
        if (itemLookupTable.TryGetValue(name, out ItemData foundItem)) {
            return foundItem;
        }

        Debug.LogError("Save file requested an item that doesn't exist in the database: " + name);
        return null;
    }
}