using UnityEngine;

public class Wall : MonoBehaviour
{
    public Sprite dmgSprite; // cracked wall
    public int hp = 2; // hit points for the wall

    private SpriteRenderer spriteRenderer; // reference to the SpriteRenderer component

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>(); // get the SpriteRenderer component attached to the wall
    }

    public void DamageWall(int loss)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = dmgSprite; // change the wall's sprite to the damaged version
        }
        hp -= loss; // reduce hit points by the damage taken
        if (hp <= 0) // if hit points are depleted
        {
            gameObject.SetActive(false); // deactivate the wall object
        }
    }
}
