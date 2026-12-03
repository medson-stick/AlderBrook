using System.Collections.Generic;
using UnityEngine;

// Keeps a root UI object alive across scene loads and removes duplicates.
public class PersistentUI : MonoBehaviour
{
    private static readonly HashSet<string> RegisteredIds = new HashSet<string>();

    [Tooltip("Unique id shared by this UI root in every scene.")]
    [SerializeField] private string persistentId;

    private void Awake()
    {
        if (string.IsNullOrEmpty(persistentId)) persistentId = gameObject.name;

        if (!RegisteredIds.Add(persistentId))
        {
            Destroy(gameObject);
            return;
        }

        DontDestroyOnLoad(gameObject);
    }
}
