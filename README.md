# SquareLabs.OracleAQ.Extensions

[![NuGet](https://img.shields.io/nuget/v/SquareLabs.OracleAQ.Extensions?style=for-the-badge&logo=nuget)](https://www.nuget.org/packages/SquareLabs.OracleAQ.Extensions/)
[![Build](https://img.shields.io/github/actions/workflow/status/romuloedu/oracle-aq-extensions-dotnet/build.yml?style=for-the-badge&logo=github)](https://github.com/romuloedu/oracle-aq-extensions-dotnet/actions/workflows/build.yml)
[![.NET](https://img.shields.io/badge/.NET-10%20LTS-512BD4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg?style=for-the-badge)](LICENSE)

**Consuma filas Oracle Advanced Queuing (AQ) com a mesma simplicidade de um `IHostedService`.**
Escreva uma classe, implemente uma interface e deixe a biblioteca cuidar de conexão, transação, mapeamento e reconexão — do **Oracle 10g ao 19c**.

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
| Uma classe POCO para a mensagem | Mapeamento UDT → POCO, com conversão de tipos |
| `AddOracleAQListeners(...)` | Descoberta dos listeners e ciclo de vida do *Hosted Service* |
| Nada | Reconexão automática, cancelamento limpo e logs estruturados |

## Principais recursos

- **Descoberta automática** — qualquer classe com `[OracleAQListener]` e `IOracleAQListener<T>` é registrada e executada.
- **Injeção de dependência nativa** — cada mensagem roda em um escopo próprio: injete `DbContext`, `HttpClient`, repositórios etc.
- **Entrega transacional** — *commit* quando o listener conclui; *rollback* (a mensagem volta para a fila) quando ele lança exceção.
- **Compatibilidade Oracle 10g → 19c** com uma única opção (`CompatibilityLevel`), usando o mesmo modelo de fila UDT em todas as versões.
- **Mapeamento flexível** — por nome (`CD_PEDIDO` ⇄ `CdPedido`), por atributo (`[OracleUdtProperty]`) e com conversão automática (`decimal` → `int`, texto → data, `"S"`/`"N"` → `bool`...).
- **Resiliente** — reconecta sozinho após falhas e respeita o `CancellationToken` no encerramento da aplicação.
- **Seguro** — nomes de fila/tipo são validados como identificadores Oracle; nada é concatenado em SQL sem validação.
- **Moderno** — .NET 10 (LTS), *nullable reference types*, logging com `LoggerMessage` e documentação XML completa (IntelliSense).

## Instalação

```bash
dotnet add package SquareLabs.OracleAQ.Extensions
```

Requisitos: **.NET 10** ou superior e um banco Oracle **10g – 19c** com o AQ habilitado.

## Início rápido

### 1. Defina a mensagem

A mensagem é um POCO com construtor público sem parâmetros. As propriedades são preenchidas pelo nome do campo Oracle, ignorando maiúsculas/minúsculas e o `_`.

```csharp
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

O tipo UDT que a fila transporta é descoberto automaticamente no catálogo do banco; não é preciso configurá-lo.

```csharp
using SquareLabs.OracleAQ.Extensions.Domain.Enums;
using SquareLabs.OracleAQ.Extensions.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);   // ou WebApplication.CreateBuilder(args)

builder.Services.AddScoped<IPedidoService, PedidoService>();

builder.Services.AddOracleAQListeners(options =>
{
    options.ConnectionStringName = "OracleDb";
    options.CompatibilityLevel   = OracleCompatibilityLevel.Oracle19c;   // padrão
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

### 4. Declare a classe UDT do driver (Oracle 11g ou superior)

No dequeue nativo o driver ODP.NET precisa conhecer o tipo Oracle. **No Oracle 10g esta etapa não é necessária** — veja a seção de compatibilidade. Declare a classe e a *factory* uma vez; a biblioteca valida os dois na inicialização e avisa no log se faltar algo.

```csharp
[OracleCustomTypeMapping("TIPO_PEDIDO")]
public class PedidoUdt : IOracleCustomType
{
    [OracleObjectMapping("CD_PEDIDO")]   public decimal? CdPedido   { get; set; }
    [OracleObjectMapping("CLIENTE")]     public string?  Cliente    { get; set; }
    [OracleObjectMapping("VALOR")]       public decimal? Valor      { get; set; }
    [OracleObjectMapping("DATA_EVENTO")] public DateTime? DataEvento { get; set; }
    [OracleObjectMapping("DS_STATUS")]   public string?  Situacao   { get; set; }

    public void ToCustomObject(OracleConnection con, object udt)
    {
        CdPedido   = (decimal?)OracleUdt.GetValue(con, udt, "CD_PEDIDO");
        Cliente    = (string?)OracleUdt.GetValue(con, udt, "CLIENTE");
        Valor      = (decimal?)OracleUdt.GetValue(con, udt, "VALOR");
        DataEvento = (DateTime?)OracleUdt.GetValue(con, udt, "DATA_EVENTO");
        Situacao   = (string?)OracleUdt.GetValue(con, udt, "DS_STATUS");
    }

    public void FromCustomObject(OracleConnection con, object udt) { /* só necessário para enfileirar */ }
}

public class PedidoUdtFactory : IOracleCustomTypeFactory
{
    public IOracleCustomType CreateObject() => new PedidoUdt();
}
```

> Um exemplo completo e executável está em [`samples/SquareLabs.OracleAQ.Extensions.Console`](samples/SquareLabs.OracleAQ.Extensions.Console).

## Compatibilidade com Oracle 10g a 19c

Em todas as versões a fila transporta um **tipo objeto (UDT)**. O que muda é como a biblioteca faz o dequeue, escolhido por `CompatibilityLevel`:

| `CompatibilityLevel` | Banco | Dequeue | Precisa de classe `IOracleCustomType`? |
| --- | --- | --- | --- |
| `Oracle10g` | 10g | PL/SQL (`DBMS_AQ.DEQUEUE`), lendo os atributos do objeto como valores escalares | Não |
| `Oracle11g` | 11g | Nativo (`OracleAQQueue`) | Sim |
| `Oracle12c` | 12c | Nativo | Sim |
| `Oracle18c` | 18c | Nativo | Sim |
| `Oracle19c` *(padrão)* | 19c | Nativo | Sim |

No Oracle 10g o driver não consegue resolver UDTs (erro `PLS-00306 ... GET_TYPE_SHAPE`). Por isso a biblioteca executa o dequeue em PL/SQL e nunca entrega o objeto ao driver. Os atributos são descobertos em `ALL_TYPE_ATTRS` e casados com as propriedades da sua mensagem pelas mesmas regras de nome do mapeamento. Basta a mensagem POCO e o listener:

```csharp
builder.Services.AddOracleAQListeners(options =>
{
    options.ConnectionStringName = "OracleDb";
    options.CompatibilityLevel   = OracleCompatibilityLevel.Oracle10g;
});
```

Requisitos e limites do modo 10g: o usuário da aplicação precisa enxergar a fila no catálogo e o tipo em `ALL_TYPE_ATTRS` (privilégio `EXECUTE` no tipo) e os atributos lidos devem ser `NUMBER`, `VARCHAR2`/`CHAR`, `DATE` ou `TIMESTAMP`; atributos de outros tipos são ignorados com um aviso no log.

> A pasta [`tools/SquareLabs.OracleAQ.ObjectGenerator`](tools/SquareLabs.OracleAQ.ObjectGenerator) traz um utilitário Windows Forms que, a partir de um `SELECT`, gera o tipo objeto, a fila e a trigger que enfileira as alterações de uma tabela.

## Opções de configuração

| Opção | Padrão | Descrição |
| --- | --- | --- |
| `ConnectionStringName` | `"DefaultConnection"` | Nome da connection string em `ConnectionStrings`. |
| `ConnectionString` | `null` | Connection string explícita; tem precedência sobre o nome. |
| `CompatibilityLevel` | `Oracle19c` | Versão do Oracle (10g, 11g, 12c, 18c ou 19c). |
| `DequeueWaitSeconds` | `5` | Quanto cada tentativa de dequeue espera por uma mensagem antes de checar o cancelamento. |
| `RetryDelay` | `5 s` | Espera antes de reconectar após uma falha. |
| `RegisterQueueUdt(fila, tipo)` | — | Opcional. Define o tipo UDT de uma fila, sobrepondo o atributo e o catálogo (aceita `SCHEMA.NOME`). |
| `RegisterQueueUdtWithSchema(fila, tipo, schema)` | — | Igual ao anterior, com o schema separado. |

### Como o tipo UDT da fila é descoberto

A biblioteca precisa saber qual tipo objeto a fila transporta. A ordem de precedência é:

1. `options.RegisterQueueUdt("FILA", "SCHEMA.TIPO")`;
2. `[OracleAQListener("FILA", UdtType = "SCHEMA.TIPO")]`;
3. o **catálogo do banco** (`ALL_QUEUES` + `ALL_QUEUE_TABLES`) — é o comportamento padrão e não exige configuração.

Use as opções 1 ou 2 apenas se o usuário da aplicação não enxergar a fila nas views de catálogo (por exemplo, sem privilégio sobre a fila).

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
                       └─ mensagem ─► mapeia ─► seu listener
                                         ├─ sucesso ─► COMMIT   (mensagem removida da fila)
                                         └─ exceção ─► ROLLBACK (mensagem volta para a fila)
```

- **Falha de conexão ou listener?** O erro é registrado em log, a biblioteca aguarda `RetryDelay` e reconecta. Defina `max_retries` na fila Oracle para que mensagens problemáticas sigam para a *exception queue*.
- **Mensagem com formato inesperado?** Um `MessageMappingException` informa qual campo falhou e a mensagem é tratada como uma falha de listener.
- **Configuração incorreta** (listener sem `[OracleAQListener]`, nome de fila ou de tipo inválido) falha **na inicialização**; fila inexistente, invisível ou sem payload objeto falha ao conectar, com uma mensagem objetiva.
- **Paralelismo:** cada listener consome sua fila em uma conexão própria. Para escalar o consumo de uma mesma fila, execute mais instâncias da aplicação.

## Arquitetura

O código segue DDD/Clean Architecture em um único pacote:

```
Domain          Atributos, IOracleAQListener<T>, OracleIdentifier, OracleCompatibilityLevel, exceções
Application     Contratos (IDequeueStrategy, IUdtMapper, IMessageDispatcher...), opções, descoberta de listeners
Infrastructure  ODP.NET: estratégias de dequeue, mapeadores, consumidor, Hosted Service e extensões de DI
```

Os pontos de extensão são interfaces registradas no contêiner (`TryAdd`): você pode substituir, por exemplo, `IUdtMapper` ou `IDequeueStrategyFactory` registrando sua implementação **antes** de chamar `AddOracleAQListeners`.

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
