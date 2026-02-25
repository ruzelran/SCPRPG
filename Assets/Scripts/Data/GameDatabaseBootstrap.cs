using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class GameDatabaseBootstrap : MonoBehaviour
{
    private void Awake()
    {
        GameDatabase.EnsureInitialized();
    }
}
