namespace SquareLabs.OracleAQ.Extensions.Console.Models
{
    public class TriagemMessage
    {
    // Os nomes aqui devem corresponder aos da classe UDT para o mapeador funcionar.
    public decimal? CdTriagemAtendimento { get; set; }
    public string? Senha { get; set; }
    public decimal? FilaId { get; set; }
    public string? ClassificacaoNome { get; set; }
    public string? Status { get; set; }
    public DateTime? DataEvento { get; set; }
}
}