using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CoinPickUp : MonoBehaviour
{
    public bool Collected { get; private set; }

    // Note: Since 'Is Trigger' is enabled on the collider, 
    // we must use OnTriggerEnter instead of OnCollisionEnter.
    void OnTriggerEnter(Collider other)
    {
        // Check if the object entering the trigger is tagged as "Player"
        if (!Collected && other.GetComponentInParent<PlayerHealth>() != null)
        {
            Collected = true;
            // --- Logic for Economy System ---
            // Call the AddCoin function from the UICoinsAmount singleton instance.
            // This increments the player's total coin count by 5.
            if (UICoinsAmount.Instance != null)
            {
                UICoinsAmount.Instance.AddCoin(5);
            }

            // Destroy the coin object after it is collected to remove it from the scene.
            Destroy(gameObject);
        }
    }
}