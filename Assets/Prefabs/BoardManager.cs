using UnityEngine;
using System.Collections.Generic; //lists
using Random = UnityEngine.Random;

public class BoardManager : MonoBehaviour
{
    public GameObject exit;

    public GameObject keyPrefab;

    public GameObject[] floorTiles;
    public GameObject[] outerWallTiles;
    public GameObject[] foodTiles;
    public GameObject[] enemyTiles;
    public GameObject[] wallTiles;

    [Header("Chest Spawning")]
    public GameObject chestPrefab;
    public ItemData[] possibleLootPool;
    public int minChestsPerLevel = 1;
    public int maxChestsPerLevel = 2;

    private Transform boardHolder;

    private List<Vector3> gridPositions = new List<Vector3>();

    // clears our list gridPositions and prepares it to generate a new board

    Vector3 RandomPosition()
    {
        int randomIndex = Random.Range(0, gridPositions.Count);
        Vector3 randomPosition = gridPositions[randomIndex];
        gridPositions.RemoveAt(randomIndex);
        return randomPosition;
    }

    void LayoutObjectAtRandom(GameObject[] tileArray, int minimum, int maximum)
    {
        int objectCount = Random.Range(minimum, maximum + 1);
        for (int i = 0; i < objectCount; i++)
        {
            Vector3 randomPosition = RandomPosition();
            GameObject tileChoice = tileArray[Random.Range(0, tileArray.Length)];

            GameObject instance = Instantiate(tileChoice, randomPosition, Quaternion.identity);
            
            instance.transform.SetParent(boardHolder);
        }
    }

    void SpawnChests() {
        int chestCount = Random.Range(minChestsPerLevel, maxChestsPerLevel + 1);
        Debug.Log("Level Generator is attempting to spawn " + chestCount + " chest(s)...");

        for (int i = 0; i < chestCount; i++) {
            Vector3 randomPosition = RandomPosition();

            GameObject spawnedChest = Instantiate(chestPrefab, randomPosition, Quaternion.identity);

            // This forces the chest to spawn neatly inside the "Board" container in your Hierarchy
            spawnedChest.transform.SetParent(boardHolder);

            Chest chestScript = spawnedChest.GetComponent<Chest>();

            if (possibleLootPool.Length > 0 && chestScript != null) {
                int randomIndex = Random.Range(0, possibleLootPool.Length);
                chestScript.contents = possibleLootPool[randomIndex];

                Debug.Log("Successfully spawned a chest at " + randomPosition + " containing: " + chestScript.contents.name);
            }
        }
    }

    public void SetupScene(int level)
    {
        BSPDungeonGenerator generator = GetComponent<BSPDungeonGenerator>();
        int[,] mapGrid = generator.GenerateMap();

        gridPositions.Clear();
        if (boardHolder == null) {
            boardHolder = new GameObject("Board").transform;
        }

        // spawn the physical tiles
        for (int x = 0; x < generator.boardWidth; x++) {
            for (int y = 0; y < generator.boardHeight; y++) {
                Vector3 position = new Vector3(x, y, 0f);

                if (mapGrid[x, y] == 1) {
                    // it's a Floor (1)
                    GameObject toInstantiate = floorTiles[Random.Range(0, floorTiles.Length)];
                    GameObject instance = Instantiate(toInstantiate, position, Quaternion.identity);
                    instance.transform.SetParent(boardHolder);

                    // add the floor tile to our available positions list so things can spawn here
                    gridPositions.Add(position);
                } else {
                    // it's a Wall (0)
                    GameObject toInstantiate = outerWallTiles[Random.Range(0, outerWallTiles.Length)];
                    GameObject instance = Instantiate(toInstantiate, position, Quaternion.identity);
                    instance.transform.SetParent(boardHolder);
                }
            }
        }

        LayoutObjectAtRandom(wallTiles, 10, 20); // spawn wall tiles

        // find the player in the scene and move them to a random open tile
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            player.transform.position = RandomPosition();
        }

        // less food as the levels go up, but always at least 1 piece of food
        int minFood = Mathf.Max(3, 10 - level);
        int maxFood = Mathf.Max(5, 15 - level);
        LayoutObjectAtRandom(foodTiles, minFood, maxFood);

        // spawn the key and parent it to the board
        GameObject keyInstance = Instantiate(keyPrefab, RandomPosition(), Quaternion.identity);
        keyInstance.transform.SetParent(boardHolder);

        // spawn the exit and parent it to the board
        GameObject exitInstance = Instantiate(exit, RandomPosition(), Quaternion.identity);
        exitInstance.transform.SetParent(boardHolder);

        // Level 1 = 4 enemies. Level 5 = 20 enemies
        int enemyCount = level * 4;
        LayoutObjectAtRandom(enemyTiles, enemyCount, enemyCount); // spawn the enemies

        SpawnChests(); // spawn chests with loot
    }
}
