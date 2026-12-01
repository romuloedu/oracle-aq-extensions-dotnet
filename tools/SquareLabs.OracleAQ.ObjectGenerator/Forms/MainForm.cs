using SquareLabs.OracleAQ.ObjectGenerator.Services;
using SquareLabs.OracleAQ.ObjectGenerator.Models;

namespace SquareLabs.OracleAQ.ObjectGenerator.Forms;

/// <summary>
/// Janela principal: recebe um SELECT e gera os scripts de fila e trigger.
/// </summary>
public partial class MainForm : Form
{
    private readonly SqlParser _sqlParser;
    private readonly OracleObjectGenerator _objectGenerator;

    /// <summary>
    /// Inicializa a janela com valores de exemplo.
    /// </summary>
    public MainForm()
    {
        InitializeComponent();
        _sqlParser = new SqlParser();
        _objectGenerator = new OracleObjectGenerator();

        // Valores padrão
        txtOwner.Text = "MEU_SCHEMA";
        txtObjectName.Text = "PEDIDO";

        // Exemplo de SELECT
        txtSelect.Text = @"SELECT 
    CD_PEDIDO,
    NM_CLIENTE,
    VL_TOTAL,
    DS_STATUS,
    DT_PEDIDO
FROM VENDAS.PEDIDO";
    }

    /// <summary>
    /// Valida os campos, interpreta o SELECT e preenche as abas com os scripts gerados.
    /// </summary>
    private void btnGenerate_Click(object sender, EventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(txtSelect.Text))
            {
                MessageBox.Show("Por favor, informe a instrução SELECT.", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtObjectName.Text))
            {
                MessageBox.Show("Por favor, informe o nome do objeto.", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Verificar se pelo menos um tipo de DML foi selecionado
            if (!chkInsert.Checked && !chkUpdate.Checked && !chkDelete.Checked)
            {
                MessageBox.Show("Por favor, selecione pelo menos um tipo de DML (INSERT, UPDATE ou DELETE).", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Parse do SELECT
            var tableInfo = _sqlParser.ParseSelectStatement(txtSelect.Text);

            // Se o owner não foi preenchido no form, usar o do SELECT
            if (!string.IsNullOrWhiteSpace(txtOwner.Text))
            {
                tableInfo.Owner = txtOwner.Text;
            }

            var objectBaseName = txtObjectName.Text.ToUpper();

            // Criar opções de geração
            var options = new GenerationOptions
            {
                SelectStatement = txtSelect.Text,
                TableName = tableInfo.TableName,
                Schema = tableInfo.Owner,
                SourceSchema = tableInfo.Owner,
                QueueName = $"FILA_EVENTOS_{objectBaseName}",
                TypeName = $"TIPO_EVENTO_{objectBaseName}",
                QueueTableName = $"TB_FILA_{objectBaseName}",
                TriggerName = $"TRG_EVENTO_{objectBaseName}",
                Columns = tableInfo.Columns,
                ForEachRow = chkForEachRow.Checked
            };

            // Adicionar tipos de DML selecionados (substitui os padrões)
            options.DmlTypes.Clear();
            if (chkInsert.Checked) options.DmlTypes.Add(TriggerDmlType.Insert);
            if (chkUpdate.Checked) options.DmlTypes.Add(TriggerDmlType.Update);
            if (chkDelete.Checked) options.DmlTypes.Add(TriggerDmlType.Delete);

            // Processar colunas específicas
            if (!string.IsNullOrWhiteSpace(txtSpecificColumns.Text))
            {
                var specificColumns = txtSpecificColumns.Text
                    .Split(',')
                    .Select(c => c.Trim().ToUpper())
                    .Where(c => !string.IsNullOrEmpty(c))
                    .ToList();
                options.SpecificColumns = specificColumns;
            }

            // Gerar objetos
            var queueScript = _objectGenerator.GenerateQueue(options);
            var triggerScript = _objectGenerator.GenerateTrigger(options);

            // Exibir nos campos
            txtQueue.Text = queueScript;
            txtTrigger.Text = triggerScript;

            // Ir para a primeira aba
            tabControl.SelectedIndex = 0;

            MessageBox.Show("Objetos gerados com sucesso!", "Sucesso",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao gerar objetos: {ex.Message}", "Erro",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void btnCopyQueue_Click(object sender, EventArgs e)
    {
        CopyToClipboard(txtQueue.Text, "Script da Queue");
    }

    private void btnCopyTrigger_Click(object sender, EventArgs e)
    {
        CopyToClipboard(txtTrigger.Text, "Script da Trigger");
    }

    /// <summary>
    /// Copia o conteúdo para a área de transferência, avisando o usuário do resultado.
    /// </summary>
    /// <param name="content">Texto a copiar.</param>
    /// <param name="objectName">Nome amigável usado nas mensagens.</param>
    private void CopyToClipboard(string content, string objectName)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            MessageBox.Show($"{objectName} está vazio.", "Aviso",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Clipboard.SetText(content);
            MessageBox.Show($"{objectName} copiado para a área de transferência!", "Sucesso",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao copiar {objectName}: {ex.Message}", "Erro",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}