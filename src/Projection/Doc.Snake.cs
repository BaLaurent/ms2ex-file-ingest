using System.Text.RegularExpressions;

namespace Maple2.File.Ingest.Projection;

public static partial class Doc {
    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex SnakeRegex();

    /// <summary>PascalCase -> snake_case, matching ms2ex stat atoms (PhysicalAtk -> physical_atk).</summary>
    public static string ToSnake(string name) => SnakeRegex().Replace(name, "_$1").ToLowerInvariant();
}
