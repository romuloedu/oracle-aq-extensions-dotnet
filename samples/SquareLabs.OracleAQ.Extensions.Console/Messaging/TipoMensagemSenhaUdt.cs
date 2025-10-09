using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace SquareLabs.OracleAQ.Extensions.Console.Messaging
{
    [OracleCustomTypeMapping("TIPO_MENSAGEM_SENHA")]
    public class TipoMensagemSenhaUdt : IOracleCustomType
    {
        [OracleObjectMapping("ID_SENHA")]
        public decimal? Id { get; set; }

        [OracleObjectMapping("NUMERO_SENHA")]
        public string? NumeroSenha { get; set; }

        [OracleObjectMapping("GUICHE")]
        public string? Guiche { get; set; }

        public void ToCustomObject(OracleConnection con, object udt)
        {
            Id = (decimal?)OracleUdt.GetValue(con, udt, "ID_SENHA");
            NumeroSenha = (string?)OracleUdt.GetValue(con, udt, "NUMERO_SENHA");
            Guiche = (string?)OracleUdt.GetValue(con, udt, "GUICHE");
        }

        public void FromCustomObject(OracleConnection con, object udt)
        {
            OracleUdt.SetValue(con, udt, "ID_SENHA", Id);
            OracleUdt.SetValue(con, udt, "NUMERO_SENHA", NumeroSenha);
            OracleUdt.SetValue(con, udt, "GUICHE", Guiche);
        }
    }

    public class TipoMensagemSenhaUdtFactory : IOracleCustomTypeFactory
    {
        public IOracleCustomType CreateObject() => new TipoMensagemSenhaUdt();
    }
}