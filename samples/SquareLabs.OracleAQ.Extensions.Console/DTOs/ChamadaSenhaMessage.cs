namespace SquareLabs.OracleAQ.Extensions.Console.DTOs
{
    public class ChamadaSenhaMessage
    {
        // O UdtMapper da biblioteca espera que os nomes das propriedades sejam os mesmos
        public decimal? Id { get; set; }
        public string? NumeroSenha { get; set; }
        public string? Guiche { get; set; }
    }
}