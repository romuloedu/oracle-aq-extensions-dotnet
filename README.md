# Oracle AQ Extensions for .NET

![NuGet](https://img.shields.io/nuget/v/RomuloEdu.OracleAQ.Extensions?style=for-the-badge)
![Build Status](https://img.shields.io/github/actions/workflow/status/romuloedu/oracle-aq-extensions-dotnet/dotnet.yml?style=for-the-badge)
![License](https://img.shields.io/github/license/romuloedu/oracle-aq-extensions-dotnet?style=for-the-badge)

Uma biblioteca .NET leve e resiliente para criar listeners (Hosted Services) para o Oracle Advanced Queuing (AQ). Integra-se com injeção de dependência para descobrir e gerenciar seus processadores de mensagens de forma automática, com lógica de reconexão e mapeamento de UDTs embutidos.

---

### 🤔 Por que usar esta biblioteca?

Interagir com o Oracle Advanced Queuing em uma aplicação .NET moderna pode ser verboso e complexo, especialmente ao tentar criar serviços de background robustos e resilientes. Esta biblioteca abstrai toda a complexidade de gerenciamento de conexões, transações de fila, mapeamento de objetos e descoberta de serviços, permitindo que você foque no que realmente importa: **a sua lógica de negócio.**

### ✨ Principais Recursos

* **🚀 Descoberta Automática:** Apenas implemente a interface `IOracleAQListener<T>` e a biblioteca irá descobrir, registrar e executar seu listener automaticamente.
* **🔌 Integração com DI:** Desenhado desde o início para funcionar perfeitamente com o container de injeção de dependência do .NET. Injete qualquer serviço (como um `DbContext` do EF Core ou um `IHubContext` do SignalR) em seus listeners.
* **💪 Resiliência Embutida:** O serviço de escuta lida automaticamente com perdas de conexão com o Oracle, esperando um tempo e tentando se reconectar, garantindo que sua aplicação continue funcionando.
* **🔄 Mapeamento de UDT:** Mapeie os User-Defined Types (UDT) do Oracle para classes C# (POCOs) de forma limpa e declarativa usando atributos.
* **🏗️ Arquitetura Limpa:** Construído com os princípios da Clean Architecture para garantir um código desacoplado, testável e de fácil manutenção.
* **🕊️ Leve e Sem Dependências Externas:** Além do driver oficial da Oracle, a biblioteca não adiciona dependências desnecessárias ao seu projeto.

### 📦 Instalação

A instalação é feita através do gerenciador de pacotes NuGet.

```bash
dotnet add package RomuloEdu.OracleAQ.Extensions
```