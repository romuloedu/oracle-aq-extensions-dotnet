# Oracle AQ Object Generator

Utilitário Windows Forms que gera, a partir de um `SELECT`, os scripts do tipo objeto, da fila Oracle AQ e da trigger que a alimenta. Os scripts funcionam do Oracle 11g ao 19c e são consumidos pela biblioteca `SquareLabs.OracleAQ.Extensions`.

## Funcionalidades

Esta ferramenta permite gerar automaticamente os seguintes objetos Oracle (11g a 19c):

- **Tipo objeto, Queue Table e Queue**: Para mensageria usando Oracle Advanced Queuing (AQ)
- **Trigger**: Para capturar eventos da tabela e enviar mensagens para a queue

## Como usar

1. **Execute a aplicação**: 
   ```bash
   dotnet run
   ```

2. **Preencha os campos**:
   - **Instrução SELECT**: Cole a query que acessa a tabela desejada
   - **Nome do Objeto**: Nome base que será usado para gerar os objetos (ex: PEDIDO)
   - **Owner**: Schema owner dos objetos (ex: MEU_SCHEMA)

3. **Configure as opções da trigger**:
   - **Tipos de DML**: Selecione quais operações devem disparar a trigger:
     - **INSERT**: Captura inserções de novos registros
     - **UPDATE**: Captura atualizações de registros existentes
     - **DELETE**: Captura exclusões de registros
   - **FOR EACH ROW**: 
     - **Marcado** (padrão): Trigger dispara uma vez para cada linha afetada
     - **Desmarcado**: Trigger dispara uma única vez por statement
   - **Colunas específicas**: (opcional, aplicável apenas para UPDATE)
     - Deixe vazio para monitorar todas as colunas
     - Informe colunas específicas separadas por vírgula (ex: `COLUNA1, COLUNA2`)
     - Gera condições `UPDATING('COLUNA_NOME')` na trigger

4. **Clique em "Gerar"** para criar os scripts

5. **Copie os scripts** individualmente usando os botões "Copiar" em cada aba

## Novas funcionalidades v2.0

### Configuração avançada da trigger
- **Múltiplos tipos de DML**: Escolha entre INSERT, UPDATE e/ou DELETE
- **Controle FOR EACH ROW**: Opção para trigger a nível de statement ou linha
- **Monitoramento de colunas específicas**: Para UPDATE, monitore apenas colunas específicas
- **Geração inteligente**: A trigger adapta automaticamente sua lógica conforme as opções selecionadas

## Exemplo de uso

### SELECT de entrada:
```sql
SELECT 
    CD_PEDIDO,
    NM_CLIENTE,
    VL_TOTAL,
    DS_STATUS,
    DT_PEDIDO
FROM VENDAS.PEDIDO
```

### Objetos gerados:

#### Tipo objeto, tabela de fila e fila (Oracle 11g a 19c):
```sql
CREATE OR REPLACE TYPE MEU_SCHEMA.TIPO_EVENTO_PEDIDO AS OBJECT (
  CD_PEDIDO NUMBER,
  NM_CLIENTE VARCHAR2(4000),
  VL_TOTAL NUMBER,
  DS_STATUS VARCHAR2(4000),
  DT_PEDIDO DATE
);
/

BEGIN
  DBMS_AQADM.CREATE_QUEUE_TABLE(
    queue_table        => 'MEU_SCHEMA.TB_FILA_PEDIDO',
    queue_payload_type => 'MEU_SCHEMA.TIPO_EVENTO_PEDIDO');

  DBMS_AQADM.CREATE_QUEUE(
    queue_name  => 'MEU_SCHEMA.FILA_EVENTOS_PEDIDO',
    queue_table => 'MEU_SCHEMA.TB_FILA_PEDIDO',
    max_retries => 5,
    retry_delay => 10);

  DBMS_AQADM.START_QUEUE(queue_name => 'MEU_SCHEMA.FILA_EVENTOS_PEDIDO');
END;
/
```

#### Trigger:
```sql
CREATE OR REPLACE TRIGGER MEU_SCHEMA.TRG_EVENTO_PEDIDO
AFTER INSERT OR UPDATE ON VENDAS.PEDIDO
FOR EACH ROW
DECLARE
  l_enqueue_options    DBMS_AQ.ENQUEUE_OPTIONS_T;
  l_message_properties DBMS_AQ.MESSAGE_PROPERTIES_T;
  l_message_id         RAW(16);
  l_payload            MEU_SCHEMA.TIPO_EVENTO_PEDIDO;
BEGIN
  l_payload := MEU_SCHEMA.TIPO_EVENTO_PEDIDO(:NEW.CD_PEDIDO, :NEW.NM_CLIENTE, :NEW.VL_TOTAL, :NEW.DS_STATUS, :NEW.DT_PEDIDO);

  DBMS_AQ.ENQUEUE(
    queue_name         => 'MEU_SCHEMA.FILA_EVENTOS_PEDIDO',
    enqueue_options    => l_enqueue_options,
    message_properties => l_message_properties,
    payload            => l_payload,
    msgid              => l_message_id);
EXCEPTION
  WHEN OTHERS THEN
    NULL; -- uma falha ao enfileirar não derruba a transação da tabela monitorada
END;
/
```

### Exemplo com colunas específicas:

Se você configurar **Colunas específicas** como `DS_STATUS, VL_TOTAL`, a trigger gerada só enfileira quando uma delas é alterada (inserções continuam sendo enviadas):

```sql
IF INSERTING OR UPDATING('DS_STATUS') OR UPDATING('VL_TOTAL') THEN
  -- monta o objeto e enfileira
END IF;
```

### Uso na aplicação .NET

```csharp
[OracleUdt("MEU_SCHEMA.TIPO_EVENTO_PEDIDO")]
public class PedidoMessage
{
    public int CdPedido { get; set; }        // CD_PEDIDO
    public string? NmCliente { get; set; }   // NM_CLIENTE
    public decimal? VlTotal { get; set; }    // VL_TOTAL
    public string? DsStatus { get; set; }    // DS_STATUS
    public DateTime? DtPedido { get; set; }  // DT_PEDIDO
}

[OracleAQListener("MEU_SCHEMA.FILA_EVENTOS_PEDIDO")]
public sealed class PedidoListener : IOracleAQListener<PedidoMessage> { /* ... */ }
```

A classe do driver ODP.NET para o tipo objeto é gerada automaticamente pela biblioteca.

## Características

- **Fila UDT em qualquer versão**: o payload é um tipo objeto; a trigger enfileira o objeto, sem montar texto.
- **Trigger enxuta**: sem logs de depuração e, por padrão, com a exceção do enqueue ignorada para nunca derrubar a transação do ERP.
- **Parser SQL**: extrai tabela e colunas da instrução SELECT.
- **Inferência de tipos**: sugere tipos Oracle pelo nome das colunas (`CD_*` → `NUMBER`, `DT_*` → `DATE`...). **Revise os tipos** com `DESC` na tabela antes de executar: um tipo incompatível faz o enqueue falhar (silenciosamente, se a exceção estiver sendo ignorada).
- **DML**: INSERT, UPDATE e/ou DELETE (em DELETE o objeto é montado com `:OLD`). Apenas triggers `FOR EACH ROW` são suportadas.
- **Interface**: abas separadas, botões de cópia e validação dos campos.

## Estrutura do projeto

```
SquareLabs.OracleAQ.ObjectGenerator/
├── Forms/
│   ├── MainForm.cs
│   └── MainForm.Designer.cs
├── Models/
│   └── TableInfo.cs
├── Services/
│   ├── SqlParser.cs
│   └── OracleObjectGenerator.cs
└── Program.cs
```

## Requisitos

- .NET 10.0 SDK
- Windows (Windows Forms)
- Privilégios de AQ_ADMINISTRATOR_ROLE no Oracle para executar os scripts gerados

## Notas importantes

1. **Edite a lógica da trigger**: Os scripts gerados incluem comentários indicando onde adicionar suas condições específicas de negócio

2. **Teste antes de usar em produção**: Sempre teste os scripts em ambiente de desenvolvimento primeiro

3. **Privilégios necessários**: Certifique-se de que o usuário Oracle tem os privilégios necessários para criar queues e triggers

4. **Backup**: Sempre faça backup antes de executar scripts DDL em produção