# Azure Expense Management System - Architecture Diagram

```
┌─────────────────────────────────────────────────────────────────────┐
│                         USERS / BROWSERS                             │
│                    (Access via HTTPS)                                 │
└───────────────────────────────┬─────────────────────────────────────┘
                                │
                                │ HTTPS
                                ▼
┌─────────────────────────────────────────────────────────────────────┐
│                    AZURE APP SERVICE (Linux)                         │
│                    ┌───────────────────────┐                         │
│                    │  ASP.NET Core 8.0     │                         │
│                    │  Razor Pages + APIs   │                         │
│                    │  + Chat UI            │                         │
│                    └───────────────────────┘                         │
│                                                                       │
│      ┌────────────────────────────────────────────────────┐         │
│      │        USER-ASSIGNED MANAGED IDENTITY              │         │
│      │        mid-appmodassist-{timestamp}                │         │
│      └────────────────────────────────────────────────────┘         │
└───────┬──────────────────────┬─────────────────────┬────────────────┘
        │                      │                     │
        │ Managed Identity     │ Managed Identity    │ Managed Identity
        │ Authentication       │ Authentication      │ Authentication
        ▼                      ▼                     ▼
┌──────────────────┐  ┌──────────────────┐  ┌─────────────────────┐
│   AZURE SQL DB   │  │  AZURE OPENAI    │  │  AZURE AI SEARCH    │
│                  │  │  (swedencentral) │  │                     │
│  Server:         │  │                  │  │  Basic Tier         │
│  sql-expensemgmt │  │  Model:          │  │                     │
│                  │  │  GPT-4o          │  │  For RAG            │
│  Database:       │  │                  │  │  Document Search    │
│  ExpensesDB      │  │  Capacity: 8     │  │                     │
│                  │  │                  │  │                     │
│  Basic Tier      │  │  Role: Cognitive │  │  Role: Search Index │
│                  │  │  Services OpenAI │  │  Data Contributor   │
│  Features:       │  │  User            │  │                     │
│  • Entra ID only │  │                  │  │                     │
│  • Firewall rules│  │                  │  │                     │
│  • Stored Procs  │  │                  │  │                     │
└──────────────────┘  └──────────────────┘  └─────────────────────┘

┌─────────────────────────────────────────────────────────────────────┐
│                         KEY FEATURES                                 │
├─────────────────────────────────────────────────────────────────────┤
│                                                                       │
│  ✓ Managed Identity Authentication (No secrets in code)              │
│  ✓ Azure AD Only for SQL (MCAPS Governance compliant)                │
│  ✓ Stored Procedures Only (SQL injection prevention)                 │
│  ✓ REST APIs with Swagger documentation                              │
│  ✓ AI-Powered Chat with Function Calling                             │
│  ✓ Modern Responsive UI (Razor Pages)                                │
│  ✓ Comprehensive Error Handling with Dummy Data Fallback             │
│                                                                       │
└─────────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────────┐
│                      DATA FLOW                                       │
├─────────────────────────────────────────────────────────────────────┤
│                                                                       │
│  1. User accesses App Service via browser                            │
│  2. App Service authenticates to Azure SQL using Managed Identity    │
│  3. All database operations use stored procedures                    │
│  4. Chat UI connects to Azure OpenAI using Managed Identity          │
│  5. AI uses function calling to interact with expense data           │
│  6. Azure AI Search provides RAG for contextual responses            │
│                                                                       │
└─────────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────────┐
│                      DEPLOYMENT                                      │
├─────────────────────────────────────────────────────────────────────┤
│                                                                       │
│  Option 1: deploy.sh                                                 │
│  • Deploys App Service + SQL Database                                │
│  • No GenAI resources                                                │
│  • Chat UI shows dummy responses                                     │
│                                                                       │
│  Option 2: deploy-with-chat.sh                                       │
│  • Deploys App Service + SQL Database + GenAI                        │
│  • Full AI-powered chat experience                                   │
│  • Function calling for database interactions                        │
│                                                                       │
└─────────────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────────────┐
│                      SECURITY                                        │
├─────────────────────────────────────────────────────────────────────┤
│                                                                       │
│  • Azure AD Only Authentication (No SQL auth)                        │
│  • Managed Identity (No connection strings with passwords)           │
│  • HTTPS Only (HTTP disabled)                                        │
│  • SQL Injection Prevention (Stored procedures only)                 │
│  • XSS Prevention (HTML escaping in chat)                            │
│  • Firewall Rules (Azure services + deployment IP)                   │
│  • TLS 1.2 Minimum                                                   │
│                                                                       │
└─────────────────────────────────────────────────────────────────────┘
```

## Resource Naming Convention

All resources use lowercase names with unique suffixes:

- **Resource Group**: `rg-expensemgmt-demo`
- **App Service Plan**: `plan-expensemgmt-{uniqueString}`
- **App Service**: `app-expensemgmt-{uniqueString}`
- **Managed Identity**: `mid-appmodassist-{timestamp}`
- **SQL Server**: `sql-expensemgmt-{uniqueString}`
- **Database**: `ExpensesDB`
- **Azure OpenAI**: `aoai-expensemgmt-{uniqueString}`
- **AI Search**: `search-expensemgmt-{uniqueString}`

## Region Configuration

- **Primary Region**: UK South (uksouth)
- **Azure OpenAI Region**: Sweden Central (swedencentral) - Required for GPT-4o quota
- **AI Search**: UK South (co-located with app)
- **SQL Database**: UK South (co-located with app)

## Cost Optimization

- **App Service**: S1 tier (prevents cold start)
- **SQL Database**: Basic tier (5 DTU)
- **Azure OpenAI**: S0 tier with capacity 8
- **AI Search**: Basic tier

Estimated monthly cost: ~£50-100 depending on usage
