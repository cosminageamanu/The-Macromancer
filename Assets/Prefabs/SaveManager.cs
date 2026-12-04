using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour {
    private string savePath;
    private ItemDatabase itemDatabase;

    void Awake() {
        // Application.persistentDataPath ensures it saves to a safe, read/write accessible folder on the OS
        savePath = Application.persistentDataPath + "/roguelike_save.dat";
        itemDatabase = GetComponent<ItemDatabase>();
    }

    public void SaveGameState(int level, int hp, int protein, int carbs, int fats, Inventory inventory) {
        using (BinaryWriter writer = new BinaryWriter(File.Open(savePath, FileMode.Create))) {
            // 1. write the primitive stats
            writer.Write(level);
            writer.Write(hp);
            writer.Write(protein);
            writer.Write(carbs);
            writer.Write(fats);

            // 2. write the inventory size (so the reader knows when to stop looping)
            writer.Write(inventory.items.Count);

            // 3. write the exact string names of the items
            foreach (ItemData item in inventory.items) {
                writer.Write(item.itemName);
            }
        }
        Debug.Log("Game successfully serialized to: " + savePath);
    }

    public bool LoadGameState(out int loadedLevel, out int loadedHP, out int loadedProtein, out int loadedCarbs, out int loadedFats, Inventory inventory) {
        loadedLevel = 1;
        loadedHP = 100;
        loadedProtein = 50;
        loadedCarbs = 50;
        loadedFats = 50;

        if (!File.Exists(savePath)) {
            Debug.Log("No save file found.");
            return false;
        }

        try {
            using (BinaryReader reader = new BinaryReader(File.Open(savePath, FileMode.Open))) {
                // 1. read primitive stats sequentially (must match exact write order)
                loadedLevel = reader.ReadInt32();
                loadedHP = reader.ReadInt32();
                loadedProtein = reader.ReadInt32();
                loadedCarbs = reader.ReadInt32();
                loadedFats = reader.ReadInt32();

                int itemCount = reader.ReadInt32();

                // 2. clear out the player's current inventory to prepare for the loaded items
                inventory.Clear();

                // 3. read strings, look them up in the database, and inject them into the inventory
                for (int i = 0; i < itemCount; i++) {
                    string loadedItemName = reader.ReadString();
                    ItemData foundItem = itemDatabase.GetItemByName(loadedItemName);

                    if (foundItem != null) {
                        inventory.Add(foundItem);
                    }
                }
            }
        } catch (EndOfStreamException) {
            Debug.LogWarning("Old or incompatible save file detected. Deleting save.");
            DeleteSave();
            return false;
        }

        Debug.Log("Game deserialized successfully.");
        return true;
    }

    public void DeleteSave() {
        if (File.Exists(savePath)) {
            File.Delete(savePath);
            Debug.Log("Save file deleted.");
        }
    }
}