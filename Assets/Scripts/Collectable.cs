using UnityEngine;

public class Collectable : MonoBehaviour
{
    public CollectibleTpe type;

    public void OnCollected()
    {
        // Add animation
        
        gameObject.SetActive(false);
    }
}

public enum CollectibleTpe
{
    Key, 
    Star
}
