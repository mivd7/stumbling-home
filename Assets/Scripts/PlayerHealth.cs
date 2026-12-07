using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] int maxHealth = 3;
    public int CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;

    void Awake()
    {
        CurrentHealth = maxHealth;
   
    }

    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        CurrentHealth = Mathf.Max(CurrentHealth - amount, 0);
        Debug.Log("Ouch! Health: " + CurrentHealth + "/" + maxHealth);
        if (IsDead) Debug.Log("Game over");
    }
}