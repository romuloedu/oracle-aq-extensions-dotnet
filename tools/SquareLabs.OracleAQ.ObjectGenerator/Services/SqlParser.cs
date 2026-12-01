using System.Text.RegularExpressions;
using SquareLabs.OracleAQ.ObjectGenerator.Models;

namespace SquareLabs.OracleAQ.ObjectGenerator.Services;

/// <summary>
/// Extrai tabela e colunas de uma instrução SELECT simples.
/// </summary>
public class SqlParser
{
    /// <summary>
    /// Analisa a instrução SELECT informada.
    /// </summary>
    /// <param name="selectStatement">Instrução SELECT completa.</param>
    /// <returns>A tabela de origem e suas colunas.</returns>
    public TableInfo ParseSelectStatement(string selectStatement)
    {
        if (string.IsNullOrWhiteSpace(selectStatement))
            throw new ArgumentException("SELECT statement cannot be empty");

        var tableInfo = new TableInfo();
        
        // Remove comentários e quebras de linha desnecessárias
        var cleanSql = CleanSql(selectStatement);
        
        // Extrair owner e table name do FROM
        ExtractTableInfo(cleanSql, tableInfo);
        
        // Extrair colunas do SELECT
        ExtractColumns(cleanSql, tableInfo);
        
        return tableInfo;
    }
    
    private string CleanSql(string sql)
    {
        // Remove comentários de linha
        sql = Regex.Replace(sql, @"--.*$", "", RegexOptions.Multiline);
        
        // Remove comentários de bloco
        sql = Regex.Replace(sql, @"/\*.*?\*/", "", RegexOptions.Singleline);
        
        // Normaliza espaços
        sql = Regex.Replace(sql, @"\s+", " ");
        
        return sql.Trim();
    }
    
    private void ExtractTableInfo(string sql, TableInfo tableInfo)
    {
        // Pattern para capturar FROM owner.table ou FROM table
        var fromPattern = @"FROM\s+((\w+)\.)?(\w+)";
        var match = Regex.Match(sql, fromPattern, RegexOptions.IgnoreCase);
        
        if (match.Success)
        {
            tableInfo.Owner = match.Groups[2].Value;
            tableInfo.TableName = match.Groups[3].Value;
        }
    }
    
    private void ExtractColumns(string sql, TableInfo tableInfo)
    {
        // Extrair a parte do SELECT até o FROM
        var selectPattern = @"SELECT\s+(.*?)\s+FROM";
        var match = Regex.Match(sql, selectPattern, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        
        if (!match.Success)
            return;
            
        var columnsText = match.Groups[1].Value;
        
        // Se for SELECT *, precisamos simular algumas colunas básicas
        if (columnsText.Trim() == "*")
        {
            // Para SELECT *, vamos criar algumas colunas padrão baseadas no nome da tabela
            var tableName = tableInfo.TableName.ToUpper();
            
            // Coluna ID padrão
            tableInfo.Columns.Add(new ColumnInfo
            {
                Name = $"CD_{tableName}",
                OracleType = "NUMBER",
                IsNullable = false
            });
            
            return;
        }
        
        // Dividir por vírgulas, mas respeitando parênteses
        var columns = SplitColumns(columnsText);
        
        foreach (var column in columns)
        {
            var columnInfo = ParseColumn(column.Trim());
            if (columnInfo != null)
            {
                tableInfo.Columns.Add(columnInfo);
            }
        }
    }
    
    private List<string> SplitColumns(string columnsText)
    {
        var columns = new List<string>();
        var current = "";
        var parenthesesLevel = 0;
        
        foreach (char c in columnsText)
        {
            if (c == '(')
                parenthesesLevel++;
            else if (c == ')')
                parenthesesLevel--;
            else if (c == ',' && parenthesesLevel == 0)
            {
                columns.Add(current);
                current = "";
                continue;
            }
            
            current += c;
        }
        
        if (!string.IsNullOrWhiteSpace(current))
            columns.Add(current);
            
        return columns;
    }
    
    private ColumnInfo? ParseColumn(string columnText)
    {
        // Remove alias (AS nome ou apenas nome no final)
        var aliasPattern = @"^(.*?)(?:\s+AS\s+(\w+)|\s+(\w+))?$";
        var match = Regex.Match(columnText, aliasPattern, RegexOptions.IgnoreCase);
        
        if (!match.Success)
            return null;
            
        var expression = match.Groups[1].Value.Trim();
        var alias = match.Groups[2].Value + match.Groups[3].Value; // Um dos dois será vazio
        
        // Se for uma função ou expressão complexa, usar o alias ou gerar um nome
        if (IsComplexExpression(expression))
        {
            var columnName = !string.IsNullOrEmpty(alias) ? alias : GenerateColumnName(expression);
            return new ColumnInfo
            {
                Name = columnName.ToUpper(),
                OracleType = "VARCHAR2(100)", // Tipo padrão para expressões
                IsNullable = true
            };
        }
        
        // Se for uma coluna simples (pode ter owner.table.column)
        var simpleColumnPattern = @"(?:(\w+)\.)?(?:(\w+)\.)?(\w+)$";
        var columnMatch = Regex.Match(expression, simpleColumnPattern);
        
        if (columnMatch.Success)
        {
            var columnName = columnMatch.Groups[3].Value;
            return new ColumnInfo
            {
                Name = columnName.ToUpper(),
                OracleType = InferOracleType(columnName),
                IsNullable = true
            };
        }
        
        return null;
    }
    
    private bool IsComplexExpression(string expression)
    {
        // Verifica se contém funções ou operadores
        return expression.Contains("(") || 
               expression.Contains("+") || 
               expression.Contains("-") || 
               expression.Contains("*") || 
               expression.Contains("/") ||
               expression.Contains("||");
    }
    
    private string GenerateColumnName(string expression)
    {
        // Gerar um nome baseado na expressão
        if (expression.ToUpper().Contains("COUNT"))
            return "TOTAL_COUNT";
        if (expression.ToUpper().Contains("SUM"))
            return "TOTAL_SUM";
        if (expression.ToUpper().Contains("DATE"))
            return "DATA_EVENTO";
            
        return "CAMPO_CALCULADO";
    }
    
    private string InferOracleType(string columnName)
    {
        var name = columnName.ToUpper();
        
        // Inferir tipo baseado no nome da coluna
        if (name.StartsWith("CD_") || name.StartsWith("ID_") || name.EndsWith("_ID"))
            return "NUMBER";
        if (name.StartsWith("DT_") || name.StartsWith("DH_") || name.Contains("DATA"))
            return "DATE";
        if (name.StartsWith("VL_") || name.Contains("VALOR"))
            return "NUMBER(15,2)";
        if (name.StartsWith("DS_") || name.StartsWith("NM_") || name.Contains("NOME") || name.Contains("DESCRICAO"))
            return "VARCHAR2(255)";
        if (name.StartsWith("FL_") || name.StartsWith("IN_"))
            return "VARCHAR2(1)";
            
        return "VARCHAR2(100)"; // Tipo padrão
    }
}