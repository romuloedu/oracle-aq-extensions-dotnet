# Changelog

## 2.0.0

- Plataforma: **.NET 10 (LTS)**, `Microsoft.Extensions.Hosting` 10 e `Oracle.ManagedDataAccess.Core` 23.26.
- Compatibilidade **Oracle 10g a 19c** pela opção `CompatibilityLevel`. Todas as versões usam filas com payload UDT:
  - 10g: dequeue via PL/SQL (`DBMS_AQ`), sem depender da resolução de UDT pelo driver.
  - 11g, 12c, 18c e 19c: dequeue nativo com `OracleAQQueue`.
- Arquitetura em camadas Domain / Application / Infrastructure (DDD + SOLID), com contratos pequenos e substituíveis (`IDequeueStrategy`, `IUdtMapper`, `IMessageDispatcher`, `IQueueConsumer`, `IOracleConnectionFactory`...).
- Entrega transacional: *commit* quando o listener conclui, *rollback* (a mensagem volta para a fila) quando lança exceção; cada mensagem roda em um escopo de DI próprio.
- Listeners são validados na inicialização (atributo e nomes de fila/tipo). O tipo UDT de cada fila é descoberto no catálogo do banco (`ALL_QUEUES`/`ALL_QUEUE_TABLES`), com `UdtType` no atributo e `RegisterQueueUdt` como sobrescritas opcionais.
- Mapeamento com conversão automática de tipos e suporte a `[OracleUdtProperty]`.
- Dequeue com espera limitada (`DequeueWaitSeconds`), permitindo encerramento limpo.
- Ferramenta geradora: gera tipo objeto, fila e trigger enxuta (enqueue do objeto).
- Documentação XML em toda a API pública.
