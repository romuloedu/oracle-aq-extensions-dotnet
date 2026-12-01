# Changelog

## 2.0.0

### Plataforma
- Migração para **.NET 10 (LTS)**; `Microsoft.Extensions.Hosting` 10 e `Oracle.ManagedDataAccess.Core` 23.26.

### Compatibilidade Oracle
- Nova opção `CompatibilityLevel` (`Oracle10g`, `Oracle11g`, `Oracle12c`, `Oracle18c`, `Oracle19c`). A versão escolhe a estratégia de dequeue.
- `UseOracle10gCompatibilityMode` continua funcionando, mas está **obsoleto** (equivale a `CompatibilityLevel = Oracle10g`).
- A estratégia RAW/JSON do Oracle 10g foi reescrita: usa variáveis de bind nomeadas (`BindByName`), trata o timeout ORA-25228 no próprio PL/SQL e faz *rollback* quando o listener falha.
- Nova `RegisterRawJsonQueue(fila)` para consumir filas RAW/JSON em qualquer versão.

### Arquitetura
- Reorganização em camadas Domain / Application / Infrastructure (DDD + SOLID).
- Novos contratos: `IDequeueStrategy`, `IDequeueStrategyFactory`, `IMessageDispatcher`, `IQueueConsumer`, `IOracleConnectionFactory`, `IListenerRegistry`, `IJsonMessageMapper`, `IUdtTypeRegistrar`.
- Novo objeto de valor `OracleIdentifier` (validação de nomes de fila/tipo).
- Listeners são descobertos uma única vez no registro; a invocação não usa mais reflexão por mensagem.

### Mudanças que quebram compatibilidade
- `IOracleAQListenerMarker` foi removido; `IOracleAQListener<T>` não herda mais de nada.
- `OracleAQListenerOptions` agora está em `SquareLabs.OracleAQ.Extensions.Application.Options`; `QueueToUdtMap` é somente leitura.
- `IUdtMapper` ganhou `Map(object, Type)`.
- `AddOracleAQListeners` aceita vários assemblies (`params Assembly[]`); a classe de extensão agora se chama `OracleAQServiceCollectionExtensions` (mesmo namespace).
- Listeners sem `[OracleAQListener]`, com fila inválida ou fila UDT sem tipo registrado agora **falham na inicialização** em vez de apenas registrar um aviso.
- `Wait = -1` (bloqueio infinito) foi substituído por `DequeueWaitSeconds` (padrão 5 s), permitindo encerramento limpo.

### Outros
- Mapeamento com conversão automática de tipos e suporte a `[OracleUdtProperty]`.
- Documentação XML em toda a API pública e README reescrito.
