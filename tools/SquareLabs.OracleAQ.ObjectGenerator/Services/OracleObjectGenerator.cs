using System.Text;
using SquareLabs.OracleAQ.ObjectGenerator.Models;

namespace SquareLabs.OracleAQ.ObjectGenerator.Services;

/// <summary>
/// Gera os scripts SQL de uma fila Oracle AQ com payload UDT (tipo objeto) e da trigger que a alimenta.
/// Os scripts funcionam do Oracle 11g ao 19c e são consumidos pela biblioteca <c>SquareLabs.OracleAQ.Extensions</c>.
/// </summary>
public class OracleObjectGenerator
{
    private const string TextAttributeType = "VARCHAR2(4000)";

    /// <summary>
    /// Gera o script do tipo objeto, da tabela de fila e da fila.
    /// </summary>
    /// <param name="options">Opções de geração.</param>
    /// <returns>Script SQL.</returns>
    public string GenerateQueue(GenerationOptions options)
    {
        var sb = new StringBuilder();
        sb.AppendLine("-- Tipo objeto (payload), tabela de fila e fila Oracle AQ (compatível com Oracle 11g a 19c)");
        sb.AppendLine("-- Execute como usuário com a role AQ_ADMINISTRATOR_ROLE e privilégio de CREATE TYPE.");
        sb.AppendLine("-- Revise os tipos dos atributos conforme a tabela de origem (DESC) antes de executar:");
        sb.AppendLine("-- eles foram inferidos pelo nome das colunas.");
        sb.AppendLine();
        sb.AppendLine($"CREATE OR REPLACE TYPE {options.Schema}.{options.TypeName} AS OBJECT (");

        for (var i = 0; i < options.Columns.Count; i++)
        {
            var column = options.Columns[i];
            var separator = i == options.Columns.Count - 1 ? string.Empty : ",";
            sb.AppendLine($"  {column.Name} {ToAttributeType(column.OracleType)}{separator}");
        }

        sb.AppendLine(");");
        sb.AppendLine("/");
        sb.AppendLine();
        sb.AppendLine("BEGIN");
        sb.AppendLine("  DBMS_AQADM.CREATE_QUEUE_TABLE(");
        sb.AppendLine($"    queue_table        => '{options.Schema}.{options.QueueTableName}',");
        sb.AppendLine($"    queue_payload_type => '{options.Schema}.{options.TypeName}'");
        sb.AppendLine("  );");
        sb.AppendLine();
        sb.AppendLine("  -- max_retries: após 5 falhas de processamento a mensagem segue para a fila de exceção (AQ$_<tabela>_E).");
        sb.AppendLine("  DBMS_AQADM.CREATE_QUEUE(");
        sb.AppendLine($"    queue_name  => '{options.Schema}.{options.QueueName}',");
        sb.AppendLine($"    queue_table => '{options.Schema}.{options.QueueTableName}',");
        sb.AppendLine("    max_retries => 5,");
        sb.AppendLine("    retry_delay => 10");
        sb.AppendLine("  );");
        sb.AppendLine();
        sb.AppendLine("  DBMS_AQADM.START_QUEUE(");
        sb.AppendLine($"    queue_name => '{options.Schema}.{options.QueueName}'");
        sb.AppendLine("  );");
        sb.AppendLine("END;");
        sb.AppendLine("/");
        sb.AppendLine();
        sb.AppendLine("-- Na aplicação .NET:");
        sb.AppendLine($"--   [OracleUdt(\"{options.Schema}.{options.TypeName}\")] na classe da mensagem");
        sb.AppendLine($"--   [OracleAQListener(\"{options.Schema}.{options.QueueName}\")] no listener");

        return sb.ToString();
    }

    /// <summary>
    /// Gera o script da trigger que enfileira o objeto correspondente à linha afetada.
    /// </summary>
    /// <param name="options">Opções de geração.</param>
    /// <returns>Script SQL.</returns>
    /// <exception cref="NotSupportedException">A trigger não é <c>FOR EACH ROW</c>: sem linha afetada não há <c>:NEW</c>/<c>:OLD</c>.</exception>
    public string GenerateTrigger(GenerationOptions options)
    {
        if (!options.ForEachRow)
        {
            throw new NotSupportedException("O payload é montado a partir de :NEW/:OLD, que só existem em triggers FOR EACH ROW.");
        }

        var fullTableName = string.IsNullOrEmpty(options.SourceSchema)
            ? options.TableName
            : $"{options.SourceSchema}.{options.TableName}";
        var payloadType = $"{options.Schema}.{options.TypeName}";
        var hasDelete = options.DmlTypes.Contains(TriggerDmlType.Delete);

        var sb = new StringBuilder();
        sb.AppendLine($"-- Trigger que publica na fila {options.QueueName} os eventos da tabela {fullTableName}");
        sb.AppendLine();

        var dmlTypes = string.Join(" OR ", options.DmlTypes.Select(t => t.ToString().ToUpperInvariant()));
        sb.AppendLine($"CREATE OR REPLACE TRIGGER {options.Schema}.{options.TriggerName}");
        sb.AppendLine($"AFTER {dmlTypes} ON {fullTableName}");
        if (options.ForEachRow)
        {
            sb.AppendLine("FOR EACH ROW");
        }

        sb.AppendLine("DECLARE");
        sb.AppendLine("  l_enqueue_options    DBMS_AQ.ENQUEUE_OPTIONS_T;");
        sb.AppendLine("  l_message_properties DBMS_AQ.MESSAGE_PROPERTIES_T;");
        sb.AppendLine("  l_message_id         RAW(16);");
        sb.AppendLine($"  l_payload            {payloadType};");
        sb.AppendLine("BEGIN");

        var condition = BuildCondition(options);
        var indent = condition is null ? "  " : "    ";
        if (condition is not null)
        {
            sb.AppendLine($"  IF {condition} THEN");
        }

        if (hasDelete)
        {
            sb.AppendLine($"{indent}IF DELETING THEN");
            AppendPayload(sb, options, "OLD", indent + "  ", payloadType);
            sb.AppendLine($"{indent}ELSE");
            AppendPayload(sb, options, "NEW", indent + "  ", payloadType);
            sb.AppendLine($"{indent}END IF;");
        }
        else
        {
            AppendPayload(sb, options, "NEW", indent, payloadType);
        }

        sb.AppendLine();
        sb.AppendLine($"{indent}DBMS_AQ.ENQUEUE(");
        sb.AppendLine($"{indent}  queue_name         => '{options.Schema}.{options.QueueName}',");
        sb.AppendLine($"{indent}  enqueue_options    => l_enqueue_options,");
        sb.AppendLine($"{indent}  message_properties => l_message_properties,");
        sb.AppendLine($"{indent}  payload            => l_payload,");
        sb.AppendLine($"{indent}  msgid              => l_message_id);");

        if (condition is not null)
        {
            sb.AppendLine("  END IF;");
        }

        if (options.SwallowErrors)
        {
            sb.AppendLine("EXCEPTION");
            sb.AppendLine("  WHEN OTHERS THEN");
            sb.AppendLine("    -- Uma falha ao enfileirar não pode derrubar a transação da tabela monitorada.");
            sb.AppendLine("    -- Registre o erro (SQLERRM) em uma tabela de log se precisar auditar eventos perdidos.");
            sb.AppendLine("    NULL;");
        }

        sb.AppendLine("END;");
        sb.AppendLine("/");

        return sb.ToString();
    }

    /// <summary>
    /// Monta a condição que decide se o evento deve ser enviado, ou <see langword="null"/> quando todo evento é enviado.
    /// </summary>
    private static string? BuildCondition(GenerationOptions options)
    {
        var restrictsUpdate = options.SpecificColumns.Count > 0 && options.DmlTypes.Contains(TriggerDmlType.Update);
        if (!restrictsUpdate)
        {
            return null;
        }

        var parts = new List<string>();
        if (options.DmlTypes.Contains(TriggerDmlType.Insert))
        {
            parts.Add("INSERTING");
        }

        if (options.DmlTypes.Contains(TriggerDmlType.Delete))
        {
            parts.Add("DELETING");
        }

        parts.AddRange(options.SpecificColumns.Select(column => $"UPDATING('{column}')"));
        return string.Join(" OR ", parts);
    }

    private static void AppendPayload(StringBuilder sb, GenerationOptions options, string row, string indent, string payloadType)
    {
        sb.AppendLine($"{indent}l_payload := {payloadType}(");
        for (var i = 0; i < options.Columns.Count; i++)
        {
            var separator = i == options.Columns.Count - 1 ? ");" : ",";
            sb.AppendLine($"{indent}  :{row}.{options.Columns[i].Name}{separator}");
        }
    }

    /// <summary>
    /// Converte o tipo inferido da coluna em um tipo de atributo permissivo (sem precisão/tamanho que possa causar overflow).
    /// </summary>
    private static string ToAttributeType(string oracleType)
    {
        var type = oracleType.ToUpperInvariant();
        if (type.StartsWith("NUMBER", StringComparison.Ordinal))
        {
            return "NUMBER";
        }

        if (type.StartsWith("VARCHAR2", StringComparison.Ordinal) || type.StartsWith("CHAR", StringComparison.Ordinal))
        {
            return TextAttributeType;
        }

        return type;
    }
}
