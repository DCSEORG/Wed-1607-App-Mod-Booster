# Deployment Guide - Azure Expense Management System

## 🎯 Quick Deployment

### Prerequisites
- Azure CLI: `az login` (authenticated)
- Python 3.x with pip
- .NET 8.0 SDK (for building)
- bash shell

### Option 1: Basic (No AI) - 5 minutes
```bash
bash deploy.sh
```

### Option 2: Full (With AI Chat) - 10 minutes
```bash
bash deploy-with-chat.sh
```

## 📋 What Gets Deployed

### Basic Deployment (`deploy.sh`)
- ✅ Resource Group
- ✅ User-Assigned Managed Identity
- ✅ App Service Plan (S1)
- ✅ App Service (Linux, .NET 8.0)
- ✅ Azure SQL Server (Entra ID only)
- ✅ SQL Database (Basic tier)
- ✅ Database schema + seed data
- ✅ Stored procedures
- ✅ .NET application

**Chat UI**: Shows dummy responses explaining GenAI not deployed

### Full Deployment (`deploy-with-chat.sh`)
All of the above, plus:
- ✅ Azure OpenAI (GPT-4o in swedencentral)
- ✅ Azure AI Search (Basic tier)
- ✅ Role assignments for managed identity
- ✅ Configured app settings for AI

**Chat UI**: Fully functional AI assistant with function calling

## 🔧 Detailed Steps

### What the script does:

1. **Validates Azure Login**
   - Checks `az account show`
   - Gets your Object ID and email for SQL admin

2. **Creates Resource Group**
   ```bash
   az group create --name rg-expensemgmt-demo --location uksouth
   ```

3. **Deploys Infrastructure (Bicep)**
   - Managed Identity with timestamp name
   - App Service with user-assigned identity
   - SQL Server with Entra ID admin (you)
   - SQL Database (ExpensesDB)
   - GenAI resources (if deploy-with-chat.sh)

4. **Configures App Settings**
   - Connection string with managed identity
   - Client ID for authentication
   - OpenAI endpoint and model (if GenAI)
   - Search endpoint (if GenAI)

5. **Waits for SQL Server** (30 seconds)

6. **Configures SQL Firewall**
   - Gets your public IP
   - Adds Azure services rule (0.0.0.0)
   - Adds your IP for deployment

7. **Waits for Firewall** (15 seconds)

8. **Installs Python Dependencies**
   ```bash
   pip3 install pyodbc azure-identity
   ```

9. **Updates Python Scripts**
   - Replaces placeholder server name with actual FQDN

10. **Imports Database Schema**
    ```bash
    python3 run-sql.py
    ```
    - Connects using your Azure AD credential
    - Executes database_schema.sql
    - Creates tables and seed data

11. **Configures Managed Identity DB Access**
    ```bash
    python3 run-sql-dbrole.py
    ```
    - Creates user for managed identity
    - Grants db_datareader, db_datawriter, execute

12. **Deploys Stored Procedures**
    ```bash
    python3 run-sql-stored-procs.py
    ```
    - Creates all stored procedures for app

13. **Builds Application**
    ```bash
    cd src/ExpenseManagement
    dotnet publish -c Release -o ../../publish
    ```

14. **Creates Deployment Package**
    ```bash
    cd publish
    zip -r ../app.zip .
    ```
    - Files at root of zip (not in subfolder)

15. **Deploys to Azure**
    ```bash
    az webapp deploy --src-path ./app.zip
    ```

## 🌐 Access Your Application

After deployment completes, you'll see:

```
✅ Deployment Complete!
🌐 Application URL: https://app-expensemgmt-xxxxx.azurewebsites.net/Index
```

### URLs:
- **Home**: `/Index` - Add expenses
- **List**: `/Expenses` - View all expenses
- **Approve**: `/Approve` - Manager approval
- **Chat**: `/Chat` - AI assistant (if deployed)
- **API Docs**: `/swagger` - OpenAPI documentation

## 🔐 Security Configuration

### Azure SQL Authentication
- **Method**: Azure AD Only (no SQL authentication)
- **Admin**: Your user account (from az login)
- **App Access**: Managed identity

### Managed Identity Permissions
- **SQL Database**: db_datareader, db_datawriter, execute
- **Azure OpenAI**: Cognitive Services OpenAI User
- **AI Search**: Search Index Data Contributor

### Firewall Rules
- **Azure Services**: 0.0.0.0 (allows App Service)
- **Your IP**: Added automatically for deployment
- **Production**: Add specific IPs as needed

## 🛠️ Customization

### Environment Variables
```bash
export RESOURCE_GROUP="my-custom-rg"
export LOCATION="westeurope"
./deploy.sh
```

### Modify Resources
Edit files in `infra/`:
- `main.bicep` - Overall template
- `modules/app-service.bicep` - App Service SKU
- `modules/azure-sql.bicep` - Database tier
- `modules/genai.bicep` - AI model/capacity

### Change Database
Replace `Database-Schema/database_schema.sql` with your schema

### Add Features
Edit `src/ExpenseManagement/`:
- Models, Services, Controllers, Pages

## 🧪 Testing Deployment

### 1. Check Resources Created
```bash
az resource list --resource-group rg-expensemgmt-demo --output table
```

Expected:
- serverfarm (App Service Plan)
- site (App Service)
- userAssignedIdentities (Managed Identity)
- servers (SQL Server)
- servers/databases (SQL Database)
- accounts (OpenAI) - if GenAI
- searchServices - if GenAI

### 2. Test Web App
```bash
# Get app URL
APP_URL=$(az webapp show --resource-group rg-expensemgmt-demo --name app-expensemgmt-xxxxx --query defaultHostName -o tsv)
curl https://$APP_URL/Index
```

### 3. Test API
```bash
curl https://$APP_URL/api/expenses
```

### 4. Test Database Connection
Check App Service logs:
```bash
az webapp log tail --resource-group rg-expensemgmt-demo --name app-expensemgmt-xxxxx
```

Look for successful database connections

### 5. Test Chat (if deployed)
Navigate to `https://$APP_URL/Chat` and ask:
- "Show me all submitted expenses"
- "What's the total of approved expenses?"

## 🐛 Troubleshooting

### Issue: Script fails at "Creating resource group"
```
Error: Please run: az login
```
**Fix**: Run `az login` and set subscription
```bash
az login
az account set --subscription "Your Subscription"
```

### Issue: SQL connection fails
```
Error: Cannot open server
```
**Fix**: Check firewall rules
```bash
az sql server firewall-rule list --resource-group rg-expensemgmt-demo --server sql-expensemgmt-xxxxx
```

### Issue: Managed identity not working
```
Error: Login failed for user 'mid-appmodassist-xxxxx'
```
**Fix**: Verify DB user was created
```bash
# Reconnect and run:
python3 run-sql-dbrole.py
```

### Issue: App shows error banner
```
Error: Unable to connect to database
```
**Fix**: Check App Service settings
```bash
az webapp config appsettings list --resource-group rg-expensemgmt-demo --name app-expensemgmt-xxxxx
```

Verify:
- `ConnectionStrings__DefaultConnection` is set
- `ManagedIdentityClientId` matches managed identity
- `AZURE_CLIENT_ID` is set

### Issue: Chat not working
```
Chat shows dummy responses
```
**Fix**: 
1. Check if GenAI was deployed: `az cognitiveservices account list`
2. If not, run `deploy-with-chat.sh`
3. Check `OpenAI__Endpoint` setting exists

### Issue: Build fails
```
Error: dotnet command not found
```
**Fix**: Install .NET 8.0 SDK
```bash
# On Ubuntu/Debian
wget https://packages.microsoft.com/config/ubuntu/$(lsb_release -rs)/packages-microsoft-prod.deb
sudo dpkg -i packages-microsoft-prod.deb
sudo apt-get update
sudo apt-get install -y dotnet-sdk-8.0
```

## 🔄 Redeployment

### Update Infrastructure
```bash
# Just redeploy Bicep
az deployment group create \
  --resource-group rg-expensemgmt-demo \
  --template-file infra/main.bicep \
  --parameters location=uksouth \
  --parameters adminObjectId=$(az ad signed-in-user show --query id -o tsv) \
  --parameters adminLogin=$(az ad signed-in-user show --query userPrincipalName -o tsv) \
  --parameters deployGenAI=true
```

### Update Application Only
```bash
cd src/ExpenseManagement
dotnet publish -c Release -o ../../publish
cd ../../publish
zip -r ../app.zip .
cd ..

az webapp deploy \
  --resource-group rg-expensemgmt-demo \
  --name app-expensemgmt-xxxxx \
  --src-path ./app.zip
```

### Update Database Schema
```bash
# Update stored procedures
python3 run-sql-stored-procs.py

# Or add new tables (careful with existing data!)
python3 run-sql.py
```

## 🗑️ Cleanup

### Delete Everything
```bash
az group delete --name rg-expensemgmt-demo --yes --no-wait
```

### Delete Just GenAI (keep app/db)
```bash
az cognitiveservices account delete --resource-group rg-expensemgmt-demo --name aoai-expensemgmt-xxxxx
az search service delete --resource-group rg-expensemgmt-demo --name search-expensemgmt-xxxxx
```

## 📊 Cost Estimation

### Basic Deployment
- App Service S1: ~£50/month
- SQL Basic: ~£3.80/month
- **Total**: ~£54/month

### Full Deployment
- App Service S1: ~£50/month
- SQL Basic: ~£3.80/month
- Azure OpenAI S0: ~£0.002/1K tokens (usage-based)
- AI Search Basic: ~£56/month
- **Total**: ~£110/month + usage

### Cost Optimization
- Use B1 tier for App Service (dev): ~£10/month
- Use serverless SQL (dev): Pay per use
- Delete GenAI when not testing: Save £56/month

## 📚 Next Steps

After deployment:
1. ✅ Test all pages (/Index, /Expenses, /Approve, /Chat)
2. ✅ Review API documentation (/swagger)
3. ✅ Add your own data
4. ✅ Customize UI in wwwroot/css/site.css
5. ✅ Add authentication/authorization
6. ✅ Configure custom domain
7. ✅ Set up Application Insights
8. ✅ Configure scaling rules

## 🎓 Learn More

- [Azure App Service](https://learn.microsoft.com/en-us/azure/app-service/)
- [Azure SQL Managed Identity](https://learn.microsoft.com/en-us/azure/azure-sql/database/authentication-azure-ad-user-assigned-managed-identity)
- [Azure OpenAI](https://learn.microsoft.com/en-us/azure/ai-services/openai/)
- [Bicep Templates](https://learn.microsoft.com/en-us/azure/azure-resource-manager/bicep/)

---

**Need Help?** Check [ARCHITECTURE.md](./ARCHITECTURE.md) for system design details.
