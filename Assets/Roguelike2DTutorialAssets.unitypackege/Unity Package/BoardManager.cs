using UnityEngine;
using System.Collections.Generic; //lists
using Random = UnityEngine.Random;

public class BoardManager : MonoBehaviour
{
    public GameObject exit;

    public int columns = 8;
    public int rows = 8;

    public GameObject[] floorTiles;
    public GameObject[] outerWallTiles;
    public GameObject[] foodTiles;
    public GameObject[] enemyTiles;
    public GameObject[] wallTiles;

    private Transform boardHolder;

    private List<Vector3> gridPositions = new List<Vector3>();

    // clears our list gridPositions and prepares it to generate a new board
    void InitializeList()
    {
        gridPositions.Clear();
        //loop inside the board
        for (int x = 1; x < columns - 1; x++)
        {
            for (int y = 1; y < rows - 1; y++)
            {
                gridPositions.Add(new Vector3(x, y, 0f));
            }
        }
    }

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
            Instantiate(tileChoice, randomPosition, Quaternion.identity);
        }
    }

    public void SetupScene(int level)
    {
        // build floors and outer walls
        BoardSetup();
        // reset our list of grid positions
        InitializeList();
        LayoutObjectAtRandom(wallTiles, 5, 9); // spawn between 5 and 9 wall tiles
        // spawn food tiles based on the current level number, between 1 and 5
        LayoutObjectAtRandom(foodTiles, 1, 5);
        // instantiate the exit tile in the upper right hand corner of our game board
        Instantiate(exit, new Vector3(columns - 1, rows - 1, 0f), Quaternion.identity);

        int enemyCount = (int)Mathf.Log(level, 2f); // calculate the number of enemies based on the current level number, using a logarithmic function
        LayoutObjectAtRandom(enemyTiles, enemyCount, enemyCount); // spawn the enemies
        //LayoutObjectAtRandom(enemyTiles, 3, 3); // spawn the enemies
    }

    void BoardSetup()
    {
        // empty container object
        boardHolder = new GameObject("Board").transform;

        // loop through the columns and rows: start at -1 and go to +1 to create an outer ring for the walls
        for (int x = -1; x < columns + 1; x++)
        {
            for(int y = -1; y < rows + 1; y++)
            {
                // default to a random floor tile
                GameObject toInstantiate = floorTiles[Random.Range(0, floorTiles.Length)];

                // if we are on the outer edge we switch to a wall tile
                if (x == -1 || x == columns || y == -1 || y == rows)
                {
                    toInstantiate = outerWallTiles[Random.Range(0, outerWallTiles.Length)];
                }

                // spawn the tile at the (x, y) coordinates
                GameObject instance = Instantiate(toInstantiate, new Vector3(x, y, 0f), Quaternion.identity);

                // add the tile to the "Board" container
                instance.transform.SetParent(boardHolder);
            }
        }
    }
}
