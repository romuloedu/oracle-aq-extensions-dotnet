using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace SquareLabs.OracleAQ.Extensions.Console.Messaging
{
    // Especifica o owner/schema se necessário. Formato: "OWNER.TIPO_MENSAGEM_TRIAGEM" ou apenas "TIPO_MENSAGEM_TRIAGEM"
    [OracleCustomTypeMapping("TIPO_MENSAGEM_TRIAGEM")]
    public class TriagemAtendimentoUdt : IOracleCustomType
    {
        [OracleObjectMapping("CD_TRIAGEM_ATENDIMENTO")]
        public decimal? CdTriagemAtendimento { get; set; }

        [OracleObjectMapping("SENHA")]
        public string? Senha { get; set; }

        [OracleObjectMapping("FILA_ID")]
        public decimal? FilaId { get; set; }

        [OracleObjectMapping("CLASSIFICACAO_NOME")]
        public string? ClassificacaoNome { get; set; }

        [OracleObjectMapping("STATUS")]
        public string? Status { get; set; }

        [OracleObjectMapping("DATA_EVENTO")]
        public DateTime? DataEvento { get; set; }

        // Método para converter do Oracle para C#
        public void ToCustomObject(OracleConnection con, object pUdt)
        {
            CdTriagemAtendimento = (decimal?)OracleUdt.GetValue(con, pUdt, "CD_TRIAGEM_ATENDIMENTO");
            Senha = (string?)OracleUdt.GetValue(con, pUdt, "SENHA");
            FilaId = (decimal?)OracleUdt.GetValue(con, pUdt, "FILA_ID");
            ClassificacaoNome = (string?)OracleUdt.GetValue(con, pUdt, "CLASSIFICACAO_NOME");
            Status = (string?)OracleUdt.GetValue(con, pUdt, "STATUS");
            DataEvento = (DateTime?)OracleUdt.GetValue(con, pUdt, "DATA_EVENTO");
        }

        // Método para converter do C# para Oracle
        public void FromCustomObject(OracleConnection con, object pUdt)
        {
            OracleUdt.SetValue(con, pUdt, "CD_TRIAGEM_ATENDIMENTO", CdTriagemAtendimento);
            OracleUdt.SetValue(con, pUdt, "SENHA", Senha);
            OracleUdt.SetValue(con, pUdt, "FILA_ID", FilaId);
            OracleUdt.SetValue(con, pUdt, "CLASSIFICACAO_NOME", ClassificacaoNome);
            OracleUdt.SetValue(con, pUdt, "STATUS", Status);
            OracleUdt.SetValue(con, pUdt, "DATA_EVENTO", DataEvento);
        }
    }

    public class TriagemAtendimentoUdtFactory : IOracleCustomTypeFactory
    {
        public IOracleCustomType CreateObject() => new TriagemAtendimentoUdt();
    }
}