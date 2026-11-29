namespace Core.Configuration;

public sealed class AppOptions
{
    public string EnvironmentName { get; init; } = "Development";
    public StorageOptions Storage { get; init; } = new();
    public WarehouseOptions Warehouse { get; init; } = new();
    public LoggingOptions Logging { get; init; } = new();
}

public sealed class StorageOptions
{
    // "AppBase" — каталог поруч із програмою; "LocalAppData" — системний каталог даних користувача.
    public string Root { get; init; } = "AppBase";
    public string DataPath { get; init; } = "data";
    public string FileName { get; init; } = "items.json";

    public string ResolveFullPath(string baseDir)
    {
        var root = Path.IsPathRooted(DataPath)
            ? DataPath
            : Path.Combine(ResolveBase(baseDir), DataPath);
        Directory.CreateDirectory(root);
        return Path.GetFullPath(Path.Combine(root, FileName));
    }

    private string ResolveBase(string baseDir) =>
        string.Equals(Root, "LocalAppData", StringComparison.OrdinalIgnoreCase)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrossApp")
            : baseDir;
}

public sealed class WarehouseOptions
{
    public string DefaultUnit { get; init; } = "шт";
}

public sealed class LoggingOptions
{
    public string MinimumLevel { get; init; } = "Information";
}
