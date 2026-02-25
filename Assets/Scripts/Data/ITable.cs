public interface ITable
{
    string TableName { get; }
    bool IsLoaded { get; }
    void Load();
}
