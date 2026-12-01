# Changelog

## 2.0.0

- Plataforma: **.NET 10 (LTS)**, `Microsoft.Extensions.Hosting` 10 e `Oracle.ManagedDataAccess.Core` 23.26. Oracle **11g a 19c**, com filas de payload objeto (UDT).
- **Source generator** embutido no pacote: a partir de `[OracleUdt("SCHEMA.TIPO")]` na mensagem, gera a classe do driver ODP.NET (`IOracleCustomType` + `IOracleCustomTypeFactory` + `[OracleCustomTypeMapping]`) e a conversão tipada para a mensagem, sem reflexão em tempo de execução. Diagnósticos `OAQ001` a `OAQ004`.
- Arquitetura em camadas Domain / Application / Infrastructure (DDD + SOLID), com contratos pequenos e substituíveis (`IDequeueStrategy`, `IMessageDispatcher`, `IQueueConsumer`, `IOracleConnectionFactory`, `IUdtClassValidator`...).
- Entrega transacional: *commit* quando o listener conclui, *rollback* (a mensagem volta para a fila) quando lança exceção; cada mensagem roda em um escopo de DI próprio.
- Configuração validada na inicialização (atributos, nomes de fila/tipo e existência da classe UDT gerada).
- Dequeue com espera limitada (`DequeueWaitSeconds`), permitindo encerramento limpo.
- Ferramenta geradora: gera tipo objeto, fila e trigger enxuta (enqueue do objeto).
- Documentação XML em toda a API pública.
