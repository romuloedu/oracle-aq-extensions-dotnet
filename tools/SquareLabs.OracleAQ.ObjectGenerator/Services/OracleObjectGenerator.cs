using SquareLabs.OracleAQ.ObjectGenerator.Models;
using System.Text;

namespace SquareLabs.OracleAQ.ObjectGenerator.Services;

/// <summary>
/// Gera os scripts SQL de fila AQ (payload RAW/JSON) e da trigger que a alimenta, compatíveis com Oracle 10g ou superior.
/// </summary>
public class OracleObjectGenerator
{
    /// <summary>
    /// Gera o script da fila usando nomes padronizados a partir do nome-base.
    /// </summary>
    /// <param name="tableInfo">Tabela de origem.</param>
    /// <param name="objectBaseName">Nome-base dos objetos.</param>
    /// <returns>Script SQL.</returns>
    public string GenerateQueue(TableInfo tableInfo, string objectBaseName)
    {
        var options = new GenerationOptions
        {
            TableName = tableInfo.TableName,
            Schema = tableInfo.Owner,
            QueueName = $"FILA_EVENTOS_{objectBaseName}",
            QueueTableName = $"TB_FILA_{objectBaseName}",
            Columns = tableInfo.Columns
        };

        return GenerateQueue(options);
    }

    /// <summary>
    /// Gera o script da fila e da tabela de fila.
    /// </summary>
    /// <param name="options">Opções de geração.</param>
    /// <returns>Script SQL.</returns>
    public string GenerateQueue(GenerationOptions options)
    {
        var sb = new StringBuilder();
        sb.AppendLine("-- Criação da Queue Table e Queue para Oracle 10g");
        sb.AppendLine("-- Execute este script como usuário com privilégios de AQ_ADMINISTRATOR_ROLE");
        sb.AppendLine();
        sb.AppendLine("BEGIN");
        sb.AppendLine("  -- Criar Queue Table");
        sb.AppendLine("  DBMS_AQADM.CREATE_QUEUE_TABLE(");
        sb.AppendLine($"    queue_table        => '{options.QueueTableName}',");
        sb.AppendLine("    queue_payload_type => 'RAW' -- Compatível com Oracle 10g");
        sb.AppendLine("  );");
        sb.AppendLine();
        sb.AppendLine("  -- Criar Queue");
        sb.AppendLine("  DBMS_AQADM.CREATE_QUEUE(");
        sb.AppendLine($"    queue_name  => '{options.QueueName}',");
        sb.AppendLine($"    queue_table => '{options.QueueTableName}'");
        sb.AppendLine("  );");
        sb.AppendLine();
        sb.AppendLine("  -- Iniciar Queue");
        sb.AppendLine("  DBMS_AQADM.START_QUEUE(");
        sb.AppendLine($"    queue_name => '{options.QueueName}'");
        sb.AppendLine("  );");
        sb.AppendLine();
        sb.AppendLine($"  DBMS_OUTPUT.PUT_LINE('Queue {options.QueueName} criada e iniciada com sucesso.');");
        sb.AppendLine("END;");
        sb.AppendLine("/");

        return sb.ToString();
    }

    /// <summary>
    /// Gera o script da trigger (INSERT/UPDATE por linha) usando nomes padronizados.
    /// </summary>
    /// <param name="tableInfo">Tabela de origem.</param>
    /// <param name="objectBaseName">Nome-base dos objetos.</param>
    /// <returns>Script SQL.</returns>
    public string GenerateTrigger(TableInfo tableInfo, string objectBaseName)
    {
        var options = new GenerationOptions
        {
            TableName = tableInfo.TableName,
            Schema = tableInfo.Owner,
            SourceSchema = tableInfo.Owner,
            QueueName = $"FILA_EVENTOS_{objectBaseName}",
            TriggerName = $"TRG_EVENTO_{objectBaseName}",
            Columns = tableInfo.Columns,
            DmlTypes = new List<TriggerDmlType> { TriggerDmlType.Insert, TriggerDmlType.Update },
            ForEachRow = true
        };

        return GenerateTrigger(options);
    }

    /// <summary>
    /// Gera o script da trigger que publica o JSON da linha na fila.
    /// </summary>
    /// <param name="options">Opções de geração.</param>
    /// <returns>Script SQL.</returns>
    public string GenerateTrigger(GenerationOptions options)
    {
        var fullTableName = string.IsNullOrEmpty(options.SourceSchema)
            ? options.TableName
            : $"{options.SourceSchema}.{options.TableName}";

        var sb = new StringBuilder();
        sb.AppendLine($"-- Trigger para capturar eventos da tabela {fullTableName}");
        sb.AppendLine($"-- e enviar para a queue {options.QueueName}");
        sb.AppendLine();

        // Cabeçalho da trigger com tipos de DML
        var dmlTypes = string.Join(" OR ", options.DmlTypes.Select(t => t.ToString().ToUpper()));
        sb.AppendLine($"CREATE OR REPLACE TRIGGER {options.Schema}.{options.TriggerName}");
        sb.AppendLine($"AFTER {dmlTypes} ON {fullTableName}");

        if (options.ForEachRow)
        {
            sb.AppendLine("FOR EACH ROW");
        }

        sb.AppendLine("DECLARE");
        sb.AppendLine("  v_json_payload       CLOB;");
        sb.AppendLine("  v_raw_payload        RAW(4000);");
        sb.AppendLine("  v_enqueue_options    DBMS_AQ.ENQUEUE_OPTIONS_T;");
        sb.AppendLine("  v_message_properties DBMS_AQ.MESSAGE_PROPERTIES_T;");
        sb.AppendLine("  v_message_handle     RAW(16);");
        sb.AppendLine();
        sb.AppendLine("  FUNCTION escape_json_string(p_string IN VARCHAR2) RETURN VARCHAR2 IS");
        sb.AppendLine("  BEGIN");
        sb.AppendLine("    RETURN REPLACE(NVL(p_string, ''), '''', '''''');");
        sb.AppendLine("  END;");
        sb.AppendLine();
        sb.AppendLine("BEGIN");
        sb.AppendLine($"  -- DEBUG: Início da execução da Trigger {options.TriggerName}");
        sb.AppendLine($"  DBMS_OUTPUT.PUT_LINE('--- [DEBUG] Trigger {options.TriggerName} INICIADA ---');");

        // Adicionar debug para coluna primária se existir
        var primaryColumn = options.Columns.FirstOrDefault(c => c.Name.StartsWith("CD_"));
        if (primaryColumn != null)
        {
            sb.AppendLine($"  DBMS_OUTPUT.PUT_LINE('[DEBUG] {primaryColumn.Name}: ' || :NEW.{primaryColumn.Name});");
        }

        sb.AppendLine();

        // Adicionar condição para colunas específicas se especificadas
        if (options.SpecificColumns.Any() && options.DmlTypes.Contains(TriggerDmlType.Update))
        {
            sb.AppendLine("  -- Verificar se as colunas específicas foram alteradas");
            var columnConditions = options.SpecificColumns.Select(col =>
                $"UPDATING('{col}')").ToList();
            sb.AppendLine($"  IF {string.Join(" OR ", columnConditions)} THEN");
        }
        else
        {
            sb.AppendLine("  -- Condições para envio da mensagem (ajustar conforme necessário)");
            sb.AppendLine("  -- Exemplo: IF :NEW.DT_EXCLUSAO IS NULL THEN");
            sb.AppendLine("  IF TRUE THEN -- Remover esta condição ou ajustar conforme necessário");
        }

        sb.AppendLine();
        sb.AppendLine("    DBMS_OUTPUT.PUT_LINE('[DEBUG] Condição principal atendida. Montando payload JSON...');");
        sb.AppendLine();
        sb.AppendLine("    -- Construir JSON com os dados da tabela");
        sb.AppendLine("    v_json_payload := '{'");

        // Gerar campos do JSON baseado nas colunas
        for (int i = 0; i < options.Columns.Count; i++)
        {
            var column = options.Columns[i];
            var isLast = i == options.Columns.Count - 1;
            var jsonFieldName = ToCamelCase(column.Name);

            if (column.OracleType.Contains("DATE"))
            {
                sb.AppendLine($"                      || '\"{jsonFieldName}\":\"'           || TO_CHAR(:NEW.{column.Name}, 'YYYY-MM-DD\"T\"HH24:MI:SS') || '\"'{(isLast ? "" : " || ','")}");
            }
            else if (column.OracleType.Contains("NUMBER"))
            {
                sb.AppendLine($"                      || '\"{jsonFieldName}\":'                || NVL(TO_CHAR(:NEW.{column.Name}), 'null'){(isLast ? "" : " || ','")}");
            }
            else
            {
                sb.AppendLine($"                      || '\"{jsonFieldName}\":\"'               || escape_json_string(:NEW.{column.Name}) || '\"'{(isLast ? "" : " || ','")}");
            }
        }

        // Adicionar campo de timestamp do evento
        sb.AppendLine("                      || ',\"dataEvento\":\"'           || TO_CHAR(SYSDATE, 'YYYY-MM-DD\"T\"HH24:MI:SS') || '\"'");
        sb.AppendLine("                      || '}';");
        sb.AppendLine();
        sb.AppendLine("    DBMS_OUTPUT.PUT_LINE('[DEBUG] Payload JSON montado. Enfileirando...');");
        sb.AppendLine("    v_raw_payload := UTL_RAW.CAST_TO_RAW(v_json_payload);");
        sb.AppendLine();
        sb.AppendLine("    DBMS_AQ.ENQUEUE(");
        sb.AppendLine($"      queue_name         => '{options.QueueName}',");
        sb.AppendLine("      payload            => v_raw_payload,");
        sb.AppendLine("      enqueue_options    => v_enqueue_options,");
        sb.AppendLine("      message_properties => v_message_properties,");
        sb.AppendLine("      msgid              => v_message_handle");
        sb.AppendLine("    );");
        sb.AppendLine("    DBMS_OUTPUT.PUT_LINE('[DEBUG] Mensagem enfileirada com sucesso.');");
        sb.AppendLine();
        sb.AppendLine("  END IF; -- Fim da condição principal");
        sb.AppendLine();
        sb.AppendLine($"  DBMS_OUTPUT.PUT_LINE('--- [DEBUG] Trigger {options.TriggerName} FINALIZADA ---');");
        sb.AppendLine();
        sb.AppendLine("EXCEPTION");
        sb.AppendLine("  WHEN OTHERS THEN");
        sb.AppendLine("    DBMS_OUTPUT.PUT_LINE('[DEBUG] ERRO FATAL NA TRIGGER: ' || SQLERRM);");
        sb.AppendLine("    RAISE;");
        sb.AppendLine("END;");
        sb.AppendLine("/");

        return sb.ToString();
    }

    private string ToCamelCase(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        var parts = input.Split('_', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return input.ToLower();

        var result = parts[0].ToLower();

        for (int i = 1; i < parts.Length; i++)
        {
            if (parts[i].Length > 0)
            {
                result += char.ToUpper(parts[i][0]) + parts[i].Substring(1).ToLower();
            }
        }

        return result;
    }
}