# Oracle AQ Object Generator

Utilitário Windows Forms que gera, a partir de um `SELECT`, os scripts de fila Oracle AQ (payload `RAW` com JSON) e da trigger que a alimenta. Os scripts funcionam do Oracle 10g ao 19c e são consumidos pela biblioteca `SquareLabs.OracleAQ.Extensions` com `CompatibilityLevel = Oracle10g` ou `RegisterRawJsonQueue(...)`.

## Funcionalidades

Esta ferramenta permite gerar automaticamente os seguintes objetos Oracle compatíveis com Oracle 10g:

- **Queue Table e Queue**: Para mensageria usando Oracle Advanced Queuing (AQ)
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

#### Queue (compatível com Oracle 10g):
```sql
BEGIN
  DBMS_AQADM.CREATE_QUEUE_TABLE(
    queue_table        => 'TB_FILA_PEDIDO',
    queue_payload_type => 'RAW'
  );

  DBMS_AQADM.CREATE_QUEUE(
    queue_name  => 'FILA_EVENTOS_PEDIDO',
    queue_table => 'TB_FILA_PEDIDO'
  );

  DBMS_AQADM.START_QUEUE(
    queue_name => 'FILA_EVENTOS_PEDIDO'
  );
END;
/
```

#### Trigger:
```sql
CREATE OR REPLACE TRIGGER MEU_SCHEMA.TRG_EVENTO_PEDIDO
AFTER INSERT OR UPDATE ON VENDAS.PEDIDO
FOR EACH ROW
DECLARE
  v_json_payload       CLOB;
  v_raw_payload        RAW(4000);
  v_enqueue_options    DBMS_AQ.ENQUEUE_OPTIONS_T;
  v_message_properties DBMS_AQ.MESSAGE_PROPERTIES_T;
  v_message_handle     RAW(16);

  FUNCTION escape_json_string(p_string IN VARCHAR2) RETURN VARCHAR2 IS
  BEGIN
    RETURN REPLACE(NVL(p_string, ''), '''', '''''');
  END;

BEGIN
  -- Lógica de construção do JSON e enfileiramento da mensagem
  -- ...
END;
/
```

### Exemplo com colunas específicas:

Se você configurar **Colunas específicas** como `DS_STATUS, VL_TOTAL`, a trigger gerada incluirá:

```sql
-- Verificar se as colunas específicas foram alteradas
IF UPDATING('DS_STATUS') OR UPDATING('VL_TOTAL') THEN
  -- Construir JSON e enviar para fila...
END IF;
```

## Características

### Compatibilidade Oracle 10g – 19c
- Usa **RAW** como payload type (não depende de UDT)
- Scripts compatíveis com sintaxe Oracle 10g
- Utiliza UTL_RAW.CAST_TO_RAW para conversão

### Geração automática
- **Parser SQL**: Extrai automaticamente colunas e metadados da instrução SELECT
- **Inferência de tipos**: Sugere tipos Oracle baseados na nomenclatura das colunas
- **JSON payload**: Gera automaticamente a estrutura JSON baseada nas colunas

### Funcionalidades da interface
- **Abas separadas**: Cada tipo de objeto em sua própria aba
- **Botões de cópia**: Facilita a cópia individual de cada script
- **Validação**: Verifica se os campos obrigatórios foram preenchidos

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