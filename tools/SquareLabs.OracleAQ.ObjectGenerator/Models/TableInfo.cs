namespace SquareLabs.OracleAQ.ObjectGenerator.Models;

public class ColumnInfo
{
    public string Name { get; set; } = string.Empty;
    public string OracleType { get; set; } = string.Empty;
    public bool IsNullable { get; set; }
    public string? DefaultValue { get; set; }
    public string CSharpPropertyName => ToPascalCase(Name);

    private static string ToPascalCase(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        var parts = input.Split('_', StringSplitOptions.RemoveEmptyEntries);
        var result = string.Empty;

        foreach (var part in parts)
        {
            if (part.Length > 0)
            {
                result += char.ToUpper(part[0]) + part.Substring(1).ToLower();
            }
        }

        return result;
    }
}

public class TableInfo
{
    public string Owner { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public List<ColumnInfo> Columns { get; set; } = new();
    public string ObjectBaseName { get; set; } = string.Empty;
}

public class GenerationOptions
{
    public string SelectStatement { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string QueueName { get; set; } = string.Empty;
    public string QueueTableName { get; set; } = string.Empty;
    public string TriggerName { get; set; } = string.Empty;
    public string Schema { get; set; } = string.Empty;
    public string SourceSchema { get; set; } = string.Empty;
    public List<ColumnInfo> Columns { get; set; } = new List<ColumnInfo>();

    // Novas opções para a trigger
    public List<TriggerDmlType> DmlTypes { get; set; } = new List<TriggerDmlType> { TriggerDmlType.Insert, TriggerDmlType.Update };
    public bool ForEachRow { get; set; } = true;
    public List<string> SpecificColumns { get; set; } = new List<string>();
}

public enum TriggerDmlType
{
    Insert,
    Update,
    Delete
}