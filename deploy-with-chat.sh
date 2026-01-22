#!/bin/bash
set -e

echo "========================================="
echo "Azure Expense Management System Deployment with GenAI"
echo "========================================="
echo ""

# Check if user is logged in to Azure
if ! az account show &> /dev/null; then
    echo "❌ Error: Not logged in to Azure CLI"
    echo "Please run: az login"
    exit 1
fi

# Get current user information for SQL admin
CURRENT_USER_OBJECT_ID=$(az ad signed-in-user show --query id -o tsv)
CURRENT_USER_EMAIL=$(az ad signed-in-user show --query userPrincipalName -o tsv)

echo "📋 Current User: $CURRENT_USER_EMAIL"
echo "📋 Object ID: $CURRENT_USER_OBJECT_ID"
echo ""

# Set variables
RESOURCE_GROUP="${RESOURCE_GROUP:-rg-expensemgmt-demo}"
LOCATION="${LOCATION:-uksouth}"

echo "🔧 Configuration:"
echo "   Resource Group: $RESOURCE_GROUP"
echo "   Location: $LOCATION"
echo ""

# Create resource group
echo "📦 Creating resource group..."
az group create \
    --name "$RESOURCE_GROUP" \
    --location "$LOCATION" \
    --output none

echo "✅ Resource group created"
echo ""

# Deploy infrastructure with GenAI
echo "🚀 Deploying infrastructure (App Service + SQL Database + GenAI)..."
DEPLOYMENT_OUTPUT=$(az deployment group create \
    --resource-group "$RESOURCE_GROUP" \
    --template-file infra/main.bicep \
    --parameters location="$LOCATION" \
    --parameters adminObjectId="$CURRENT_USER_OBJECT_ID" \
    --parameters adminLogin="$CURRENT_USER_EMAIL" \
    --parameters deployGenAI=true \
    --output json)

echo "✅ Infrastructure deployed"
echo ""

# Extract outputs
APP_SERVICE_NAME=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.properties.outputs.appServiceName.value')
APP_SERVICE_URL=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.properties.outputs.appServiceUrl.value')
MANAGED_IDENTITY_NAME=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.properties.outputs.managedIdentityName.value')
MANAGED_IDENTITY_CLIENT_ID=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.properties.outputs.managedIdentityClientId.value')
SQL_SERVER_FQDN=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.properties.outputs.sqlServerFqdn.value')
SQL_SERVER_NAME=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.properties.outputs.sqlServerName.value')
DATABASE_NAME=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.properties.outputs.databaseName.value')
OPENAI_ENDPOINT=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.properties.outputs.openAIEndpoint.value')
OPENAI_MODEL_NAME=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.properties.outputs.openAIModelName.value')
SEARCH_ENDPOINT=$(echo "$DEPLOYMENT_OUTPUT" | jq -r '.properties.outputs.searchEndpoint.value')

echo "📊 Deployment outputs:"
echo "   App Service: $APP_SERVICE_NAME"
echo "   App URL: $APP_SERVICE_URL"
echo "   Managed Identity: $MANAGED_IDENTITY_NAME"
echo "   SQL Server: $SQL_SERVER_NAME"
echo "   Database: $DATABASE_NAME"
echo "   OpenAI Endpoint: $OPENAI_ENDPOINT"
echo "   OpenAI Model: $OPENAI_MODEL_NAME"
echo "   Search Endpoint: $SEARCH_ENDPOINT"
echo ""

# Configure App Service settings with GenAI
echo "⚙️  Configuring App Service settings..."
az webapp config appsettings set \
    --name "$APP_SERVICE_NAME" \
    --resource-group "$RESOURCE_GROUP" \
    --settings \
        "ConnectionStrings__DefaultConnection=Server=tcp:${SQL_SERVER_FQDN},1433;Database=${DATABASE_NAME};Authentication=Active Directory Managed Identity;User Id=${MANAGED_IDENTITY_CLIENT_ID};" \
        "ManagedIdentityClientId=$MANAGED_IDENTITY_CLIENT_ID" \
        "AZURE_CLIENT_ID=$MANAGED_IDENTITY_CLIENT_ID" \
        "OpenAI__Endpoint=$OPENAI_ENDPOINT" \
        "OpenAI__DeploymentName=$OPENAI_MODEL_NAME" \
        "AzureSearch__Endpoint=$SEARCH_ENDPOINT" \
    --output none

echo "✅ App Service settings configured"
echo ""

# Wait for SQL Server to be fully ready
echo "⏳ Waiting 30 seconds for SQL Server to be fully ready..."
sleep 30

# Add current IP to SQL firewall
echo "🔥 Adding current IP to SQL firewall..."
MY_IP=$(curl -s https://api.ipify.org)
echo "   Your IP: $MY_IP"

# Allow Azure services access
az sql server firewall-rule create \
    --resource-group "$RESOURCE_GROUP" \
    --server "$SQL_SERVER_NAME" \
    --name "AllowAllAzureIPs" \
    --start-ip-address 0.0.0.0 \
    --end-ip-address 0.0.0.0 \
    --output none

# Add deployment IP
az sql server firewall-rule create \
    --resource-group "$RESOURCE_GROUP" \
    --server "$SQL_SERVER_NAME" \
    --name "AllowDeploymentIP" \
    --start-ip-address "$MY_IP" \
    --end-ip-address "$MY_IP" \
    --output none

echo "✅ Firewall rules configured"
echo "⏳ Waiting 15 seconds for firewall rules to propagate..."
sleep 15
echo ""

# Install Python dependencies
echo "🐍 Installing Python dependencies..."
pip3 install --quiet pyodbc azure-identity
echo "✅ Python dependencies installed"
echo ""

# Update Python scripts with actual server name
echo "🔧 Updating Python scripts with server details..."
sed -i.bak "s/sql-expensemgmt-placeholder.database.windows.net/${SQL_SERVER_FQDN}/g" run-sql.py && rm -f run-sql.py.bak
sed -i.bak "s/sql-expensemgmt-placeholder.database.windows.net/${SQL_SERVER_FQDN}/g" run-sql-dbrole.py && rm -f run-sql-dbrole.py.bak
sed -i.bak "s/sql-expensemgmt-placeholder.database.windows.net/${SQL_SERVER_FQDN}/g" run-sql-stored-procs.py && rm -f run-sql-stored-procs.py.bak
echo "✅ Python scripts updated"
echo ""

# Import database schema
echo "📊 Importing database schema..."
python3 run-sql.py
echo "✅ Database schema imported"
echo ""

# Configure database roles for managed identity
echo "🔐 Configuring database roles for managed identity..."
sed -i.bak "s/MANAGED-IDENTITY-NAME/${MANAGED_IDENTITY_NAME}/g" script.sql && rm -f script.sql.bak
python3 run-sql-dbrole.py
echo "✅ Database roles configured"
echo ""

# Deploy stored procedures
echo "📝 Deploying stored procedures..."
python3 run-sql-stored-procs.py
echo "✅ Stored procedures deployed"
echo ""

# Build and deploy application
if [ -d "src/ExpenseManagement" ]; then
    echo "🔨 Building application..."
    cd src/ExpenseManagement
    dotnet publish -c Release -o ../../publish
    cd ../../

    echo "📦 Creating deployment package..."
    cd publish
    zip -r ../app.zip . > /dev/null
    cd ..

    echo "🚀 Deploying application to Azure..."
    az webapp deploy \
        --resource-group "$RESOURCE_GROUP" \
        --name "$APP_SERVICE_NAME" \
        --src-path ./app.zip \
        --type zip \
        --output none

    echo "✅ Application deployed"
    echo ""
else
    echo "⚠️  Application source not found. Skipping build and deployment."
    echo "   Please build the application manually and deploy using:"
    echo "   az webapp deploy --resource-group $RESOURCE_GROUP --name $APP_SERVICE_NAME --src-path ./app.zip"
    echo ""
fi

echo "========================================="
echo "✅ Deployment Complete!"
echo "========================================="
echo ""
echo "🌐 Application URL: $APP_SERVICE_URL/Index"
echo "   (Note: Navigate to /Index, not just the root URL)"
echo ""
echo "🤖 Chat UI URL: $APP_SERVICE_URL/chat"
echo ""
echo "📊 Resources created:"
echo "   • Resource Group: $RESOURCE_GROUP"
echo "   • App Service: $APP_SERVICE_NAME"
echo "   • SQL Server: $SQL_SERVER_NAME"
echo "   • Database: $DATABASE_NAME"
echo "   • Managed Identity: $MANAGED_IDENTITY_NAME"
echo "   • Azure OpenAI: Deployed in swedencentral"
echo "   • AI Search: Deployed"
echo ""
echo "💡 To run locally:"
echo "   1. Update appsettings.json with:"
echo "      ConnectionStrings__DefaultConnection=\"Server=tcp:${SQL_SERVER_FQDN},1433;Database=${DATABASE_NAME};Authentication=Active Directory Default;\""
echo "   2. Run: az login"
echo "   3. Run: dotnet run"
echo ""
