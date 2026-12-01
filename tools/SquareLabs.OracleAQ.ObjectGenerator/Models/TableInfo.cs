namespace SquareLabs.OracleAQ.ObjectGenerator.Models;

/// <summary>
/// Descreve uma coluna extraída da instrução SELECT.
/// </summary>
public class ColumnInfo
{
    /// <summary>Nome da coluna em Oracle.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Tipo Oracle inferido pelo nome da coluna.</summary>
    public string OracleType { get; set; } = string.Empty;
}

/// <summary>
/// Tabela de origem identificada na instrução SELECT.
/// </summary>
public class TableInfo
{
    /// <summary>Schema (owner) da tabela.</summary>
    public string Owner { get; set; } = string.Empty;
    /// <summary>Nome da tabela.</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Colunas selecionadas.</summary>
    public List<ColumnInfo> Columns { get; set; } = new();

}

/// <summary>
/// Parâmetros usados para gerar a fila, a tabela de fila e a trigger.
/// </summary>
public class GenerationOptions
{
    /// <summary>Instrução SELECT original.</summary>
    public string SelectStatement { get; set; } = string.Empty;
    /// <summary>Tabela monitorada pela trigger.</summary>
    public string TableName { get; set; } = string.Empty;

    /// <summary>Nome da fila AQ.</summary>
    public string QueueName { get; set; } = string.Empty;
    /// <summary>Nome do tipo objeto (UDT) usado como payload da fila.</summary>
    public string TypeName { get; set; } = string.Empty;

    /// <summary>Nome da tabela de fila (queue table).</summary>
    public string QueueTableName { get; set; } = string.Empty;
    /// <summary>Nome da trigger.</summary>
    public string TriggerName { get; set; } = string.Empty;
    /// <summary>Schema onde a trigger será criada.</summary>
    public string Schema { get; set; } = string.Empty;

    /// <summary>Schema da tabela monitorada.</summary>
    public string SourceSchema { get; set; } = string.Empty;
    /// <summary>Colunas que compõem o tipo objeto enviado à fila.</summary>
    public List<ColumnInfo> Columns { get; set; } = new List<ColumnInfo>();

    /// <summary>Operações DML que disparam a trigger.</summary>
    public List<TriggerDmlType> DmlTypes { get; set; } = new List<TriggerDmlType> { TriggerDmlType.Insert, TriggerDmlType.Update };
    /// <summary>Quando verdadeiro, a trigger dispara para cada linha afetada.</summary>
    public bool ForEachRow { get; set; } = true;
    /// <summary>
    /// Quando verdadeiro, falhas ao enfileirar são ignoradas para nunca derrubar a transação da tabela monitorada.
    /// </summary>
    public bool SwallowErrors { get; set; } = true;

    /// <summary>Colunas que, quando alteradas em um UPDATE, disparam a mensagem (vazio = todas).</summary>
    public List<string> SpecificColumns { get; set; } = new List<string>();
}

/// <summary>
/// Operações DML suportadas pela trigger gerada.
/// </summary>
public enum TriggerDmlType
{
    /// <summary>Inserções.</summary>
    Insert,

    /// <summary>Atualizações.</summary>
    Update,

    /// <summary>Exclusões.</summary>
    Delete
}