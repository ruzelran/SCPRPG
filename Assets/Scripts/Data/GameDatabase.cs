using System.Collections.Generic;
using UnityEngine;

public class GameDatabase : MonoBehaviour
{
    private static GameDatabase _instance;
    private bool _isLoading;
    private bool _isLoaded;
    private bool _hasLoadFailed;
    private readonly List<ITable> _tables = new();
    private readonly HashSet<string> _registeredTableNames = new(System.StringComparer.Ordinal);

    public static GameDatabase Instance
    {
        get
        {
            if (_instance == null)
            {
                Debug.LogError("[GameDatabase] Instance is null. Call GameDatabase.EnsureInitialized() or add GameDatabaseBootstrap to the scene.");
            }

            return _instance;
        }
    }

    public TextKeyTable TextKey { get; private set; }
    public TextGroupTable TextGroup { get; private set; }
    public TraitGroupTable TraitGroup { get; private set; }
    public TraitTable Trait { get; private set; }
    public RaceTable Race { get; private set; }
    public JobClassTable JobClass { get; private set; }
    public AttributeTable Attributes { get; private set; }
    public bool IsInitialized => _isLoaded;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Debug.LogWarning("[GameDatabase] Duplicate instance detected. Destroying new one.");
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public static bool TryGetInstance(out GameDatabase db)
    {
        db = _instance;
        if (db == null)
        {
            Debug.LogError("[GameDatabase] TryGetInstance failed: Instance is null.");
            return false;
        }

        return true;
    }

    public static bool EnsureInitialized()
    {
        GameDatabase db = _instance;
        if (db == null)
        {
            GameObject existing = GameObject.Find("GameDatabase");
            if (existing != null)
            {
                db = existing.GetComponent<GameDatabase>();
            }

            if (db == null)
            {
                var go = new GameObject("GameDatabase");
                db = go.AddComponent<GameDatabase>();
            }
        }

        return db.LoadAll();
    }

    public bool LoadAll()
    {
        if (_isLoaded)
        {
            return true;
        }

        if (_isLoading)
        {
            Debug.LogWarning("[GameDatabase] LoadAll is already in progress.");
            return false;
        }

        if (_hasLoadFailed)
        {
            Debug.LogWarning("[GameDatabase] Previous LoadAll failed. Retrying load.");
        }

        _isLoading = true;
        _hasLoadFailed = false;
        Debug.Log("[GameDatabase] Init");

        BuildTableRegistry();

        for (int i = 0; i < _tables.Count; i++)
        {
            ITable table = _tables[i];
            if (table == null)
            {
                continue;
            }

            Debug.Log("[GameDatabase] Loading " + table.TableName);
            table.Load();

            if (!table.IsLoaded)
            {
                Debug.LogError("[GameDatabase] Failed to load table: " + table.TableName);
                _isLoading = false;
                _hasLoadFailed = true;
                _isLoaded = false;
                return false;
            }
        }

        _isLoaded = true;
        _isLoading = false;
        return true;
    }

    public bool RegisterTable(ITable table)
    {
        if (table == null)
        {
            Debug.LogWarning("[GameDatabase] RegisterTable failed: table is null.");
            return false;
        }

        if (string.IsNullOrEmpty(table.TableName))
        {
            Debug.LogWarning("[GameDatabase] RegisterTable failed: table name is empty.");
            return false;
        }

        if (!_registeredTableNames.Add(table.TableName))
        {
            Debug.LogWarning("[GameDatabase] Duplicate table registration skipped: " + table.TableName);
            return false;
        }

        _tables.Add(table);
        return true;
    }

    private void BuildTableRegistry()
    {
        if (_tables.Count > 0)
        {
            return;
        }

        // Registration order defines load order.
        TextKey = new TextKeyTable();
        TextGroup = new TextGroupTable();
        TraitGroup = new TraitGroupTable();
        Trait = new TraitTable();
        Race = new RaceTable();
        JobClass = new JobClassTable();
        Attributes = new AttributeTable();

        RegisterTable(TextKey);
        RegisterTable(TextGroup);
        RegisterTable(TraitGroup);
        RegisterTable(Trait);
        RegisterTable(Race);
        RegisterTable(JobClass);
        RegisterTable(Attributes);
    }
}
