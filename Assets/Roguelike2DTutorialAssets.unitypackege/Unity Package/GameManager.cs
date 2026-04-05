using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Collections;
using TMPro;

public class GameManager : MonoBehaviour
{

    public bool doingSetup = true; // flag to check if we're setting up the level, used to prevent player movement during setup

    public GameObject levelImage;
    public TMP_Text levelText;
    public TMP_Text foodText;
    public static GameManager instance;
    public BoardManager boardScript;
    // tracking turns
    [HideInInspector] public bool playersTurn = true;

    public int foodPoints = 200;
    private int level = 1;

    private List<Enemy> enemies = new List<Enemy>();
    public bool enemiesMoving;

    public void AddEnemyToList(Enemy script)
    {
        enemies.Add(script);
    }

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject); // make sure the GameManager persists across scene loads
        }

        else if (instance != this)
        {
            Destroy(gameObject);
            return; // exit so the code doesn't run on the fake manager
        }

        // attach the BoardManager script to our GameManager object and call the InitGame method to initialize the first level
        boardScript = GetComponent<BoardManager>();
    }

    void OnLevelFinishedLoading(Scene scene, LoadSceneMode mode)
    {
        InitGame();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnLevelFinishedLoading;

    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnLevelFinishedLoading;

    }

    public void RestartLevel()
    {
        level++;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void InitGame()
    {
        doingSetup = true;

        levelImage = GameObject.Find("LevelImage");
        levelText = GameObject.Find("LevelText").GetComponent<TMP_Text>();
        foodText = GameObject.Find("FoodText").GetComponent<TMP_Text>();

        levelText.text = "Day " + level;

        levelImage.SetActive(true);
        
        // hide the screen after 2 seconds
        Invoke("HideLevelImage", 2f);
        
        // clear the list of enemies to prepare for the new level
        enemies.Clear();
        // call the SetupScene method of the BoardManager script, pass it the current level number to set up the level
        boardScript.SetupScene(level);
        // update food count
        UpdateFoodText();
    }

    void HideLevelImage()
    {
        levelImage.SetActive(false);
        doingSetup = false; // allow player movement after setup is done
    }

    // player script will call this method after a successful move to end the player's turn and start the enemies' turn
    public void EndPlayerTurn()
    {
        UpdateFoodText();
        playersTurn = false;
        Debug.Log("Player's turn ended. Enemies' turn started.");
        StartCoroutine(MoveEnemies());

    }

    IEnumerator MoveEnemies()
    {
        enemiesMoving = true; // the enemies are taking their turn, so set this to true to prevent player movement

        // wait 0.1 seconds so the player can finish their walking animation!
        yield return new WaitForSeconds(0.1f);

        if (enemies.Count == 0)
        {
            Debug.Log("No enemies to move. Ending enemies' turn.");
            // give the turn back to the player after a short delay to simulate enemy actions
            yield return new WaitForSeconds(0.1f);
        }
        enemiesMoving = true;
        foreach (Enemy enemy in enemies)
        {
            enemy.MoveEnemy();
            yield return new WaitForSeconds(enemy.moveTime);
        }
        playersTurn = true;
        enemiesMoving = false;
    }

        void StartPlayerTurn()
    {
        Debug.Log("Enemies' turn ended. Player's turn started.");
        playersTurn = true;
    }

    public void GameOver()
    {
        Debug.Log("Game Over!");
        // turns off the game manager so that the player can't move anymore + disables the player's turn
        playersTurn=false;
        enabled = false;
    }

    void UpdateFoodText()
    {
        foodText.text = "Food: " + foodPoints;
    }
}
