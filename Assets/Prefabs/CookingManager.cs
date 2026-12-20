using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum IngredientType
{
    Protein, // Raw Cutlet
    Carb,    // Dungeon Grain
    Fat      // Slime Tallow
}

[Serializable]
public struct CookingRecipe
{
    public string dishName;
    public IngredientType firstIngredient;
    public IngredientType secondIngredient;
    public int hpGain;
    public int proteinGain;
    public int carbGain;
    public int fatGain;
    public string bonusNote;

    public CookingRecipe(
        string name,
        IngredientType first,
        IngredientType second,
        int hp,
        int protein,
        int carb,
        int fat,
        string note)
    {
        dishName = name;
        firstIngredient = first;
        secondIngredient = second;
        hpGain = hp;
        proteinGain = protein;
        carbGain = carb;
        fatGain = fat;
        bonusNote = note;
    }
}

/// <summary>
/// Manages raw ingredient counts, 2-ingredient recipes, a 3-slot packed meals pouch,
/// and a built-in prototype Cooking UI (press C to cook, 1/2/3 to eat mid-fight).
/// </summary>
public class CookingManager : MonoBehaviour
{
    public static CookingManager instance;

    [Header("Raw Ingredient Counts")]
    public int rawProtein = 0;
    public int rawCarb = 0;
    public int rawFat = 0;

    [Header("Packed Meals Pouch")]
    public int maxPackedMeals = 3;
    public List<CookingRecipe> packedMeals = new List<CookingRecipe>();

    [Header("Prototype UI Settings")]
    [Tooltip("Show the built-in prototype cooking window when pressing C.")]
    public bool usePrototypeOnGUI = true;

    public bool IsMenuOpen { get; private set; }
    public event Action OnIngredientsChanged;

    private string statusMessage = "";
    private float statusMessageTimer = 0f;

    // 6 core 2-ingredient recipes for the MVP
    public readonly CookingRecipe[] recipes = new CookingRecipe[]
    {
        new CookingRecipe("Seared Steak",   IngredientType.Protein, IngredientType.Protein, 15, 30,  0,  0, "Heavy Protein boost"),
        new CookingRecipe("Trail Bread",    IngredientType.Carb,    IngredientType.Carb,    10,  0, 30,  0, "Heavy Carb boost"),
        new CookingRecipe("Ghee Elixir",    IngredientType.Fat,     IngredientType.Fat,     10,  0,  0, 30, "Heavy Fat boost"),
        new CookingRecipe("Warrior Stew",   IngredientType.Protein, IngredientType.Carb,    20, 18, 18,  0, "Balanced P + C"),
        new CookingRecipe("Keto Broth",     IngredientType.Protein, IngredientType.Fat,     20, 18,  0, 18, "Balanced P + F"),
        new CookingRecipe("Fried Dumpling", IngredientType.Carb,    IngredientType.Fat,     20,  0, 18, 18, "Balanced C + F"),
    };

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else if (instance != this)
        {
            Destroy(this);
        }
    }

    private void Update()
    {
        if (statusMessageTimer > 0f)
        {
            statusMessageTimer -= Time.unscaledDeltaTime;
            if (statusMessageTimer <= 0f) statusMessage = "";
        }

        if (GameManager.instance != null && (GameManager.instance.isGameOver || GameManager.instance.doingSetup))
        {
            if (IsMenuOpen) SetMenuOpen(false);
            return;
        }

        if (WasCookKeyPressed())
        {
            SetMenuOpen(!IsMenuOpen);
        }

        // Allow eating packed meals mid-fight with hotkeys 1, 2, 3
        if (!IsMenuOpen)
        {
            if (WasMealHotkeyPressed(0)) EatPackedMeal(0);
            else if (WasMealHotkeyPressed(1)) EatPackedMeal(1);
            else if (WasMealHotkeyPressed(2)) EatPackedMeal(2);
        }
    }

    private bool WasCookKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.C);
#endif
    }

    private bool WasMealHotkeyPressed(int slotIndex)
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null) return false;
        return slotIndex switch
        {
            0 => Keyboard.current.digit1Key.wasPressedThisFrame,
            1 => Keyboard.current.digit2Key.wasPressedThisFrame,
            2 => Keyboard.current.digit3Key.wasPressedThisFrame,
            _ => false
        };
#else
        return slotIndex switch
        {
            0 => Input.GetKeyDown(KeyCode.Alpha1),
            1 => Input.GetKeyDown(KeyCode.Alpha2),
            2 => Input.GetKeyDown(KeyCode.Alpha3),
            _ => false
        };
#endif
    }

    public void SetMenuOpen(bool open)
    {
        IsMenuOpen = open;
        Time.timeScale = open ? 0f : 1f;
    }

    public void AddIngredient(IngredientType type, int amount = 1)
    {
        if (amount <= 0) return;

        switch (type)
        {
            case IngredientType.Protein: rawProtein += amount; break;
            case IngredientType.Carb: rawCarb += amount; break;
            case IngredientType.Fat: rawFat += amount; break;
        }

        ShowStatus($"+{amount} {GetIngredientDisplayName(type)}");
        OnIngredientsChanged?.Invoke();
    }

    public int GetCount(IngredientType type)
    {
        return type switch
        {
            IngredientType.Protein => rawProtein,
            IngredientType.Carb => rawCarb,
            IngredientType.Fat => rawFat,
            _ => 0
        };
    }

    public bool CanCook(CookingRecipe recipe)
    {
        if (recipe.firstIngredient == recipe.secondIngredient)
        {
            return GetCount(recipe.firstIngredient) >= 2;
        }

        return GetCount(recipe.firstIngredient) >= 1 && GetCount(recipe.secondIngredient) >= 1;
    }

    public bool CookRecipe(int recipeIndex)
    {
        if (recipeIndex < 0 || recipeIndex >= recipes.Length) return false;

        if (packedMeals.Count >= maxPackedMeals)
        {
            ShowStatus("Meal pouch full! Eat a meal (1-3) first.");
            return false;
        }

        CookingRecipe recipe = recipes[recipeIndex];
        if (!CanCook(recipe))
        {
            ShowStatus("Not enough ingredients!");
            return false;
        }

        ConsumeIngredient(recipe.firstIngredient);
        ConsumeIngredient(recipe.secondIngredient);

        packedMeals.Add(recipe);
        ShowStatus($"Packed {recipe.dishName} into Slot {packedMeals.Count}!");
        Debug.Log($"Cooked & packed {recipe.dishName} (Slot {packedMeals.Count})");
        OnIngredientsChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Eats a previously cooked meal from the pouch (0-based slot index) and applies its HP & macro gains.
    /// </summary>
    public bool EatPackedMeal(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= packedMeals.Count) return false;

        CookingRecipe meal = packedMeals[slotIndex];
        packedMeals.RemoveAt(slotIndex);

        if (GameManager.instance != null)
        {
            GameManager.instance.EatFood(meal.hpGain, meal.proteinGain, meal.carbGain, meal.fatGain);
        }

        ShowStatus($"Ate {meal.dishName}!");
        Debug.Log($"Ate {meal.dishName}: +{meal.hpGain} HP, +{meal.proteinGain}P, +{meal.carbGain}C, +{meal.fatGain}F");
        OnIngredientsChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Emergency fallback: eat a raw ingredient uncooked for a small macro boost at the cost of 5 HP.
    /// </summary>
    public bool EatRaw(IngredientType type)
    {
        if (GetCount(type) < 1) return false;

        ConsumeIngredient(type);

        if (GameManager.instance != null)
        {
            int p = (type == IngredientType.Protein) ? 10 : 0;
            int c = (type == IngredientType.Carb) ? 10 : 0;
            int f = (type == IngredientType.Fat) ? 10 : 0;
            GameManager.instance.EatFood(-5, p, c, f);
        }

        ShowStatus($"Ate raw {GetIngredientDisplayName(type)} (-5 HP, +10 {type})");
        OnIngredientsChanged?.Invoke();
        return true;
    }

    public void ResetIngredients()
    {
        rawProtein = 0;
        rawCarb = 0;
        rawFat = 0;
        packedMeals.Clear();
        SetMenuOpen(false);
        OnIngredientsChanged?.Invoke();
    }

    private void ConsumeIngredient(IngredientType type)
    {
        switch (type)
        {
            case IngredientType.Protein: rawProtein = Mathf.Max(0, rawProtein - 1); break;
            case IngredientType.Carb: rawCarb = Mathf.Max(0, rawCarb - 1); break;
            case IngredientType.Fat: rawFat = Mathf.Max(0, rawFat - 1); break;
        }
    }

    private void ShowStatus(string message)
    {
        statusMessage = message;
        statusMessageTimer = 2.5f;
    }

    public static string GetIngredientDisplayName(IngredientType type)
    {
        return type switch
        {
            IngredientType.Protein => "Raw Cutlet (P)",
            IngredientType.Carb => "Dungeon Grain (C)",
            IngredientType.Fat => "Slime Tallow (F)",
            _ => type.ToString()
        };
    }

    private void OnDestroy()
    {
        if (IsMenuOpen) Time.timeScale = 1f;
    }

    // --- BUILT-IN PROTOTYPE UI (Zero Canvas Setup Needed!) ---

    private void OnGUI()
    {
        if (!usePrototypeOnGUI) return;
        if (GameManager.instance != null && (GameManager.instance.isGameOver || GameManager.instance.doingSetup)) return;

        // Compact top-right ingredient & packed meal HUD
        float hudHeight = 82f + (maxPackedMeals * 20f);
        GUI.Box(new Rect(Screen.width - 255, 10, 245, hudHeight), "");
        GUI.Label(new Rect(Screen.width - 245, 14, 230, 22), "Pouch  [Press C to Cook]");
        GUI.Label(new Rect(Screen.width - 245, 36, 230, 22), $"Meat: {rawProtein}   Grain: {rawCarb}   Tallow: {rawFat}");

        float mealHudY = 58f;
        for (int i = 0; i < maxPackedMeals; i++)
        {
            string slotLabel = (i < packedMeals.Count) ? packedMeals[i].dishName : "(empty)";
            GUI.Label(new Rect(Screen.width - 245, mealHudY, 230, 20), $"[{i + 1}] {slotLabel}");
            mealHudY += 20f;
        }

        if (!string.IsNullOrEmpty(statusMessage))
        {
            GUI.Label(new Rect(Screen.width - 245, mealHudY + 2f, 230, 22), statusMessage);
        }

        if (!IsMenuOpen) return;

        // Centered Cooking Cauldron modal
        float width = 460f;
        float height = 475f;
        Rect panelRect = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUI.Box(panelRect, "Pocket Cauldron — Combine 2 Ingredients");

        float y = panelRect.y + 32f;
        float x = panelRect.x + 16f;
        float innerWidth = width - 32f;

        GUI.Label(new Rect(x, y, innerWidth, 24f),
            $"Ingredients:  Cutlet(P): {rawProtein}   |   Grain(C): {rawCarb}   |   Tallow(F): {rawFat}");
        y += 28f;

        // 6 Cooked Recipes (packs into meal pouch)
        bool hasRoom = packedMeals.Count < maxPackedMeals;
        for (int i = 0; i < recipes.Length; i++)
        {
            CookingRecipe r = recipes[i];
            GUI.enabled = hasRoom && CanCook(r);

            string cost = $"{r.firstIngredient} + {r.secondIngredient}";
            string label = $"{r.dishName}  ({cost})  ->  +{r.hpGain} HP, +{r.proteinGain}P +{r.carbGain}C +{r.fatGain}F";

            if (GUI.Button(new Rect(x, y, innerWidth, 34f), label))
            {
                CookRecipe(i);
            }
            y += 40f;
        }

        // Packed Meals Row (click to eat now, or close menu and press 1/2/3 in combat)
        GUI.enabled = true;
        y += 6f;
        GUI.Label(new Rect(x, y, innerWidth, 22f), $"Packed Meals ({packedMeals.Count}/{maxPackedMeals}) — Click to Eat or Press 1/2/3 in Combat:");
        y += 22f;

        float mealBtnW = (innerWidth - 16f) / 3f;
        for (int i = 0; i < maxPackedMeals; i++)
        {
            bool hasMeal = i < packedMeals.Count;
            GUI.enabled = hasMeal;
            string btnText = hasMeal ? $"[{i + 1}] {packedMeals[i].dishName}" : $"[{i + 1}] Empty";
            if (GUI.Button(new Rect(x + (mealBtnW + 8f) * i, y, mealBtnW, 30f), btnText))
            {
                EatPackedMeal(i);
            }
        }

        GUI.enabled = true;
        y += 40f;
        GUI.Label(new Rect(x, y, innerWidth, 22f), "Emergency Eat Raw (-5 HP, +10 Macro):");
        y += 22f;

        float btnW = (innerWidth - 16f) / 3f;
        GUI.enabled = rawProtein > 0;
        if (GUI.Button(new Rect(x, y, btnW, 28f), "Raw Cutlet")) EatRaw(IngredientType.Protein);

        GUI.enabled = rawCarb > 0;
        if (GUI.Button(new Rect(x + btnW + 8f, y, btnW, 28f), "Raw Grain")) EatRaw(IngredientType.Carb);

        GUI.enabled = rawFat > 0;
        if (GUI.Button(new Rect(x + (btnW + 8f) * 2f, y, btnW, 28f), "Raw Tallow")) EatRaw(IngredientType.Fat);

        GUI.enabled = true;
        y += 38f;

        if (GUI.Button(new Rect(x + innerWidth - 110f, y, 110f, 30f), "Close (C)"))
        {
            SetMenuOpen(false);
        }
    }
}