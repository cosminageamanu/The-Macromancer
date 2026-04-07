using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Collections;
using TMPro;

public class GameManager : MonoBehaviour
{

    public bool doingSetup = true; // flag to check if we're setting up the level, used to prevent player movement during setup
    public bool isGameOver = true; // flag to check if the game is over, used to prevent player movement after game over
    private bool gameHasStarted = false; // flag to check if the game has started, used to prevent restarting the level before the first level is set up

    public GameObject levelImage;
    public TMP_Text levelText;
    public TMP_Text foodText;

    public GameObject startPanel;
    public GameObject gameOverPanel;
    public GameObject winPanel;

    public static GameManager instance;
    public BoardManager boardScript;

    public int foodPoints = 200;

    private int level = 1;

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
        UnityEngine.EventSystems.EventSystem[] eventSystems = FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include);

        // If there is more than one, destroy the "new" ones that just spawned with the scene
        if (eventSystems.Length > 1)
        {
            for (int i = 0; i < eventSystems.Length; i++)
            {
                // If this EventSystem is NOT the one attached to the GameManager, delete it!
                if (eventSystems[i].transform.parent != transform)
                {
                    Destroy(eventSystems[i].gameObject);
                }
            }
        }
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
        if (level >= 5)
        {
            GameWon();
        }
        else
        {
            level++;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    void InitGame()
    {
        doingSetup = true;

        // hide end screens
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);

        levelText.text = "Level " + level;
        // update food count
        UpdateFoodText();

        if (!gameHasStarted)
        {
            // main menu
            isGameOver = true;
            startPanel.SetActive(true);
            levelImage.SetActive(false);
        }
        else
        {
            startPanel.SetActive(false);
            levelImage.SetActive(true);
            Invoke("HideLevelImage", 2f);
        }

        // call the SetupScene method of the BoardManager script, pass it the current level number to set up the level
        boardScript.SetupScene(level);
    }

    void HideLevelImage()
    {
        levelImage.SetActive(false);
        doingSetup = false; // allow player movement after setup is done
    }

    // player script will call this method after a successful move to end the player's turn and start the enemies' turn

    public void GameWon()
    {
        Debug.Log("Game Won!");
        isGameOver = true;
        winPanel.SetActive(true);
        enabled = false; // disable the GameManager to stop the game loop
    }

    public void GameOver()
    {
        Debug.Log("Game Over!");
        isGameOver = true;
        gameOverPanel.SetActive(true);
        enabled = false;
    }

    void UpdateFoodText()
    {
        if (foodText != null) foodText.text = "HP: " + foodPoints;
    }

    public void ChangeFood(int amount)
    {
        foodPoints += amount;
        UpdateFoodText();

        if (foodPoints <= 0 && !isGameOver)
        {
            GameOver();
        }
    }

    public void Button_StartGame()
    {
        gameHasStarted = true;
        isGameOver = false;
        startPanel.SetActive(false);

        levelImage.SetActive(true);
        Invoke("HideLevelImage", 2f);
    }

    public void Button_RestartGame()
    {
        level = 1;
        foodPoints = 200; // reset starting HP
        isGameOver = false;
        gameHasStarted = true;
        enabled = true; // turn the script back on

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Button_ExitGame()
    {
        Debug.Log("Exiting Game...");
        Application.Quit(); // close the game
    }
}