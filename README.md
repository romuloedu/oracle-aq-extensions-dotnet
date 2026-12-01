# SquareLabs.OracleAQ.Extensions

[![NuGet](https://img.shields.io/nuget/v/SquareLabs.OracleAQ.Extensions?style=for-the-badge&logo=nuget)](https://www.nuget.org/packages/SquareLabs.OracleAQ.Extensions/)
[![Build](https://img.shields.io/github/actions/workflow/status/romuloedu/oracle-aq-extensions-dotnet/build.yml?style=for-the-badge&logo=github)](https://github.com/romuloedu/oracle-aq-extensions-dotnet/actions/workflows/build.yml)
[![.NET](https://img.shields.io/badge/.NET-10%20LTS-512BD4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg?style=for-the-badge)](LICENSE)

**Consuma filas Oracle Advanced Queuing (AQ) com a mesma simplicidade de um `IHostedService`.**
Escreva uma classe, implemente uma interface e deixe a biblioteca cuidar de conexão, transação, mapeamento do tipo Oracle e reconexão — do **Oracle 11g ao 19c**.

```csharp
[OracleAQListener("FILA_PEDIDOS")]
public sealed class PedidoListener(IPedidoService pedidos) : IOracleAQListener<PedidoMessage>
{
    public Task HandleMessageAsync(PedidoMessage message, CancellationToken cancellationToken)
        => pedidos.ProcessarAsync(message, cancellationToken);
}
```

---

## Por que usar

Consumir o Oracle AQ direto com ODP.NET exige abrir conexões, controlar transações, tratar *timeouts* de dequeue, reconectar após quedas de rede e converter *User-Defined Types* (UDT) em objetos de negócio. Tudo isso se repete em cada projeto. Esta biblioteca resolve esse código de infraestrutura uma única vez:

| Você escreve | A biblioteca cuida de |
| --- | --- |
| A regra de negócio no `HandleMessageAsync` | Conexão, transação e *commit/rollback* por mensagem |
| Uma classe POCO com `[OracleUdt]` | A classe do driver ODP.NET (gerada) e a conversão tipada para o POCO |
| `AddOracleAQListeners(...)` | Descoberta dos listeners e ciclo de vida do *Hosted Service* |
| Nada | Reconexão automática, cancelamento limpo e logs estruturados |

## Principais recursos

- **Descoberta automática** — qualquer classe com `[OracleAQListener]` e `IOracleAQListener<T>` é registrada e executada.
- **Sem boilerplate de UDT** — um *source generator* cria em tempo de compilação a classe do driver ODP.NET (`IOracleCustomType` + factory) a partir da sua mensagem. Basta um atributo.
- **Injeção de dependência nativa** — cada mensagem roda em um escopo próprio: injete `DbContext`, `HttpClient`, repositórios etc.
- **Entrega transacional** — *commit* quando o listener conclui; *rollback* (a mensagem volta para a fila) quando ele lança exceção.
- **Resiliente** — reconecta sozinho após falhas e respeita o `CancellationToken` no encerramento da aplicação.
- **Rápido e seguro** — conversão gerada em compilação (sem reflexão por mensagem) e nomes de fila/tipo validados como identificadores Oracle.
- **Moderno** — .NET 10 (LTS), *nullable reference types*, logging com `LoggerMessage` e documentação XML completa (IntelliSense).

## Instalação

```bash
dotnet add package SquareLabs.OracleAQ.Extensions
```

Requisitos: **.NET 10** ou superior e um banco Oracle **11g a 19c** com o AQ habilitado e filas com payload do tipo objeto (UDT). O pacote já inclui o source generator; não é preciso instalar mais nada.

## Início rápido

### 1. Defina a mensagem

A mensagem é um POCO com construtor público sem parâmetros. O atributo `[OracleUdt]` informa o tipo objeto Oracle que ela representa; cada propriedade é preenchida pelo atributo de mesmo nome (`CdPedido` ⇄ `CD_PEDIDO`).

```csharp
using SquareLabs.OracleAQ.Extensions.Domain.Attributes;

[OracleUdt("VENDAS.TIPO_PEDIDO")]
public class PedidoMessage
{
    public int CdPedido { get; set; }          // CD_PEDIDO
    public string? Cliente { get; set; }       // CLIENTE
    public decimal? Valor { get; set; }        // VALOR
    public DateTime? DataEvento { get; set; }  // DATA_EVENTO

    [OracleUdtProperty("DS_STATUS")]           // quando o nome Oracle for diferente
    public string? Situacao { get; set; }
}
```

Ao compilar, o gerador cria `PedidoMessageUdt` (a classe do driver) no mesmo namespace. Você não escreve nem referencia essa classe.

### 2. Implemente o listener

```csharp
using SquareLabs.OracleAQ.Extensions.Domain.Attributes;
using SquareLabs.OracleAQ.Extensions.Domain.Interfaces;

[OracleAQListener("FILA_PEDIDOS")]
public sealed class PedidoListener(IPedidoService pedidos, ILogger<PedidoListener> logger)
    : IOracleAQListener<PedidoMessage>
{
    public async Task HandleMessageAsync(PedidoMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation("Processando pedido {Pedido}", message.CdPedido);

        // Se lançar exceção, a transação sofre rollback e a mensagem volta para a fila.
        await pedidos.ProcessarAsync(message, cancellationToken);
    }
}
```

### 3. Registre na aplicação

```csharp
using SquareLabs.OracleAQ.Extensions.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);   // ou WebApplication.CreateBuilder(args)

builder.Services.AddScoped<IPedidoService, PedidoService>();

builder.Services.AddOracleAQListeners(options =>
{
    options.ConnectionStringName = "OracleDb";
});

await builder.Build().RunAsync();
```

```json
{
  "ConnectionStrings": {
    "OracleDb": "Data Source=meu-host:1521/meu_servico;User Id=app;Password=***;"
  }
}
```

> Um exemplo completo e executável está em [`samples/SquareLabs.OracleAQ.Extensions.Console`](samples/SquareLabs.OracleAQ.Extensions.Console).

## Mapeamento da mensagem

O gerador considera as propriedades públicas com `set` (ou `init`), inclusive as herdadas. O nome do atributo Oracle é o nome da propriedade em `UPPER_SNAKE_CASE` (`CdPedido` → `CD_PEDIDO`, `XMLParserId` → `XML_PARSER_ID`) ou o valor de `[OracleUdtProperty("CAMPO")]`.

| Propriedade C# | Atributo Oracle |
| --- | --- |
| `string` | `VARCHAR2`, `CHAR` |
| `int`, `long`, `short`, `byte`, `decimal`, `double`, `float` (e `u*`) | `NUMBER` |
| `bool` | `NUMBER` (0/1) |
| `enum` | `NUMBER` (valor numérico) |
| `DateTime`, `DateTimeOffset` | `DATE`, `TIMESTAMP` |

Tipos nuláveis (`int?`, `string?`...) recebem `null`; os não nuláveis recebem o valor padrão quando o atributo é nulo. Propriedades com tipo não suportado geram o aviso `OAQ001` e são ignoradas.

Diagnósticos do gerador: `OAQ001` (tipo de propriedade não suportado), `OAQ002` (nome de tipo Oracle inválido), `OAQ003` (a classe deve ser de nível superior, não abstrata, estática ou genérica) e `OAQ004` (falta construtor sem parâmetros).

> Precisa de tipos aninhados, coleções ou LOBs dentro do UDT? Isso ainda não é gerado — abra uma *issue* descrevendo o caso.

## Opções de configuração

| Opção | Padrão | Descrição |
| --- | --- | --- |
| `ConnectionStringName` | `"DefaultConnection"` | Nome da connection string em `ConnectionStrings`. |
| `ConnectionString` | `null` | Connection string explícita; tem precedência sobre o nome. |
| `DequeueWaitSeconds` | `5` | Quanto cada tentativa de dequeue espera por uma mensagem antes de checar o cancelamento. |
| `RetryDelay` | `5 s` | Espera antes de reconectar após uma falha. |

Registro de listeners:

```csharp
services.AddOracleAQListeners(o => { ... });                              // assembly de entrada
services.AddOracleAQListeners(o => { ... }, typeof(Marker).Assembly);     // um ou mais assemblies
services.AddOracleAQListener<PedidoListener>(o => { ... });              // um listener explícito
```

## Como funciona

Para cada listener a biblioteca mantém um laço de consumo:

```
conecta ─► BEGIN ─► dequeue (espera até DequeueWaitSeconds)
                       │
                       ├─ fila vazia ──────────────► ROLLBACK ─► repete
                       └─ mensagem ─► converte ─► seu listener
                                         ├─ sucesso ─► COMMIT   (mensagem removida da fila)
                                         └─ exceção ─► ROLLBACK (mensagem volta para a fila)
```

- **Falha de conexão ou listener?** O erro é registrado em log, a biblioteca aguarda `RetryDelay` e reconecta. Defina `max_retries` na fila Oracle para que mensagens problemáticas sigam para a *exception queue*.
- **Configuração incorreta** (listener sem `[OracleAQListener]`, mensagem sem `[OracleUdt]`, nome de fila ou tipo inválido, classe UDT não gerada) falha **na inicialização**, com uma mensagem objetiva.
- **Paralelismo:** cada listener consome sua fila em uma conexão própria. Para escalar o consumo de uma mesma fila, execute mais instâncias da aplicação.

### Alimentando a fila

A biblioteca só **consome**. A fila pode ser alimentada por qualquer origem que faça `DBMS_AQ.ENQUEUE` do tipo objeto: uma trigger, uma procedure ou um job. A pasta [`tools/SquareLabs.OracleAQ.ObjectGenerator`](tools/SquareLabs.OracleAQ.ObjectGenerator) traz um utilitário Windows Forms que, a partir de um `SELECT`, gera o tipo objeto, a fila e a trigger que enfileira as alterações de uma tabela.

## Arquitetura

O código segue DDD/Clean Architecture em um único pacote:

```
Domain          Atributos, IOracleAQListener<T>, OracleIdentifier, exceções
Application     Contratos (IDequeueStrategy, IMessageDispatcher, IQueueConsumer...), opções, descoberta de listeners
Infrastructure  ODP.NET: dequeue, consumidor, Hosted Service e extensões de DI
Generators      Source generator das classes UDT (analyzer embutido no pacote)
```

Os pontos de extensão são interfaces registradas no contêiner (`TryAdd`): você pode substituir, por exemplo, `IDequeueStrategy` ou `IOracleConnectionFactory` registrando sua implementação **antes** de chamar `AddOracleAQListeners`.

## Contribuindo

Contribuições são bem-vindas!

1. Faça um *fork* e crie uma branch para a sua alteração.
2. Rode `dotnet test` — todos os testes devem passar.
3. Use [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`).
4. Abra um *Pull Request* descrevendo a motivação.

## Autor e licença

Criado por **Rômulo Eduardo** ([@romuloedu](https://github.com/romuloedu)) — [SquareLabs](https://github.com/romuloedu/oracle-aq-extensions-dotnet).
Distribuído sob a licença [MIT](LICENSE).

Se a biblioteca ajudou o seu projeto, deixe uma ⭐ no [GitHub](https://github.com/romuloedu/oracle-aq-extensions-dotnet).
