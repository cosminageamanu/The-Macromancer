using UnityEngine;

[CreateAssetMenu(fileName = "New Item", menuName = "Roguelike/Item")]
public class ItemData : ScriptableObject
{
    public string itemName;
    public Sprite itemIcon;
    public string description;

    [Header("Stat Modifiers")]
    public int maxHealthModifier;
    public float speedModifier;
    public int attackDamageModifier;
}
