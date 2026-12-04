using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour {
    public static GameManager instance;

    private SaveManager saveManager;
    private Inventory inventory;
    public BoardManager boardScript;

    [Header("Game State")]
    public int level = 1;
    public bool doingSetup = true;
    public bool isGameOver = true;
    private bool gameHasStarted = false;

    [Header("UI References")]
    public GameObject levelImage;
    public TMP_Text levelText;
    public TMP_Text foodText;
    public TMP_Text macroText;
    public GameObject startPanel;
    public GameObject gameOverPanel;
    public GameObject winPanel;
    public GameObject relicPanel;

    [Header("Macromancer Stats")]
    public int maxHp = 100;
    public int hp = 100;
    public int protein = 50; // 0-100: Structural integrity & melee damage
    public int carbs = 50;   // 0-100: Stamina, move speed & dash cooldown
    public int fats = 50;    // 0-100: Spellcasting stability & metabolic insulation

    // --- UNITY LIFECYCLE ---

    void Awake() {
        if (instance == null) {
            instance = this;
            DontDestroyOnLoad(gameObject);
        } else if (instance != this) {
            Destroy(gameObject);
            return;
        }

        boardScript = GetComponent<BoardManager>();
        saveManager = GetComponent<SaveManager>();
        inventory = GetComponent<Inventory>();
    }

    private void OnEnable() {
        SceneManager.sceneLoaded += OnLevelFinishedLoading;
    }

    private void OnDisable() {
        SceneManager.sceneLoaded -= OnLevelFinishedLoading;
    }

    private void LoadLevelWithTransition() {
        if (levelText != null) levelText.text = "Level " + level;
        if (levelImage != null) levelImage.SetActive(true);
        SetHUDActive(false);

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnLevelFinishedLoading(Scene scene, LoadSceneMode mode) {
        var eventSystems = FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include);
        if (eventSystems.Length > 1) {
            for (int i = 0; i < eventSystems.Length; i++) {
                if (eventSystems[i].transform.parent != transform) {
                    Destroy(eventSystems[i].gameObject);
                }
            }
        }

        if (gameHasStarted) {
            InitGame();
        } else {
            doingSetup = true;
            if (startPanel != null) startPanel.SetActive(true);
            if (levelImage != null) levelImage.SetActive(false);
            SetHUDActive(false);
        }
    }

    // --- LEVEL & GAME FLOW ---

    void InitGame() {
        doingSetup = true;
        if (levelImage != null) levelImage.SetActive(true);
        SetHUDActive(false);

        if (levelText != null) levelText.text = "Level " + level;

        boardScript.SetupScene(level);

        BSPDungeonGenerator generator = GetComponent<BSPDungeonGenerator>();
        Pathfinder pathfinder = GetComponent<Pathfinder>();
        if (pathfinder != null && generator != null) {
            pathfinder.InitializeGrid(generator.boardWidth, generator.boardHeight);
        }

        UpdateMacroUI();
        Invoke(nameof(HideLevelImage), 2f);
    }

    void HideLevelImage() {
        if (levelImage != null) levelImage.SetActive(false);
        SetHUDActive(true);
        doingSetup = false;
    }

    void SetHUDActive(bool isActive) {
        if (relicPanel != null) relicPanel.SetActive(isActive);
        if (foodText != null) foodText.gameObject.SetActive(isActive);
        if (macroText != null) macroText.gameObject.SetActive(isActive);
    }

    public void RestartLevel() {
        if (level >= 5) {
            GameWon();
            return;
        }

        level++;
        if (inventory != null && saveManager != null) {
            saveManager.SaveGameState(level, hp, protein, carbs, fats, inventory);
        }

        LoadLevelWithTransition();
    }

    public void GameWon() {
        Debug.Log("Game Won!");
        isGameOver = true;
        if (saveManager != null) saveManager.DeleteSave();
        if (winPanel != null) winPanel.SetActive(true);
        enabled = false;
    }

    public void GameOver() {
        Debug.Log("Game Over!");
        isGameOver = true;
        if (saveManager != null) saveManager.DeleteSave();
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        enabled = false;
    }

    // --- MACROMANCER STATS & CALCULATORS ---

    public void ResetStats() {
        level = 1;
        hp = maxHp;
        protein = 50;
        carbs = 50;
        fats = 50;
        UpdateMacroUI();
    }

    public void ChangeMacros(int dProtein, int dCarbs, int dFats) {
        protein = Mathf.Clamp(protein + dProtein, 0, 100);
        carbs = Mathf.Clamp(carbs + dCarbs, 0, 100);
        fats = Mathf.Clamp(fats + dFats, 0, 100);

        if (protein == 0 && carbs == 0 && fats == 0 && !isGameOver) {
            Debug.Log("Total Metabolic Collapse!");
            GameOver();
        }
        UpdateMacroUI();
    }

    public void ChangeHP(int amount) {
        int effectiveMaxHp = (protein < 30) ? Mathf.RoundToInt(maxHp * 0.7f) : maxHp;
        hp = Mathf.Clamp(hp + amount, 0, effectiveMaxHp);

        if (hp <= 0 && !isGameOver) {
            GameOver();
        }
        UpdateMacroUI();
    }

    public void EatFood(int hpGain, int p, int c, int f) {
        ChangeMacros(p, c, f);
        ChangeHP(hpGain);
    }

    public bool IsInHomeostasis() {
        return protein >= 30 && protein <= 70 &&
               carbs >= 30 && carbs <= 70 &&
               fats >= 30 && fats <= 70;
    }

    public void ApplyMetabolicTick(int drainAmount) {
        ChangeMacros(-drainAmount, -drainAmount, -drainAmount);

        if (!isGameOver && IsInHomeostasis()) {
            ChangeHP(2);
        }
    }

    public float GetSpeedMultiplier() {
        float mult = 1f;
        if (carbs < 30) mult *= 0.65f;      // Bonking: 35% slower
        else if (carbs > 85) mult *= 0.85f; // Sugar crash: 15% slower

        if (fats > 85) mult *= 0.8f;        // Lethargic: 20% slower
        return mult;
    }

    public float GetMeleeMultiplier() {
        if (protein < 30) return 0.6f;                    // Catabolic noodle arms
        if (protein >= 50 && protein <= 80) return 1.25f; // Anabolic sweet spot
        return 1f;
    }

    public float GetSpellJitterAngle() {
        return (fats < 30) ? Random.Range(-22f, 22f) : 0f; // Neurological misfire
    }

    public float GetBeamLengthMultiplier() {
        if (fats < 30) return 0.6f;                    // Beam fizzles early
        if (fats >= 50 && fats <= 80) return 1.25f;    // Empowered spell range
        return 1f;
    }

    public float GetDrainIntervalMultiplier() {
        float mult = 1f;
        if (fats < 30) mult *= 0.6f;     // Low insulation: drains 40% faster
        if (protein > 85) mult *= 0.75f; // Thermic overload: faster burn
        return mult;
    }

    public void UpdateMacroUI() {
        if (foodText != null) foodText.text = $"HP: {hp}";
        if (macroText != null) macroText.text = $"P: {protein} | C: {carbs} | F: {fats}";
    }

    // --- UI BUTTON HANDLERS ---

    public void Button_StartGame() {
        gameHasStarted = true;
        isGameOver = false;

        if (inventory != null) inventory.Clear();
        ResetStats();

        if (startPanel != null) startPanel.SetActive(false);
        LoadLevelWithTransition();
    }

    public void Button_RestartGame() {
        if (inventory != null) inventory.Clear();
        ResetStats();

        isGameOver = false;
        gameHasStarted = true;
        enabled = true;

        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);

        LoadLevelWithTransition();
    }

    public void Button_ContinueGame() {
        if (saveManager != null && saveManager.LoadGameState(out level, out hp, out protein, out carbs, out fats, inventory)) {
            gameHasStarted = true;
            isGameOver = false;

            if (startPanel != null) startPanel.SetActive(false);
            UpdateMacroUI();

            LoadLevelWithTransition();
        } else {
            Debug.Log("No save found, starting new game.");
            Button_StartGame();
        }
    }
}