# ================================================
# Script de configuración de recursos Azure
# TiendaRopa API
# ================================================

param(
    [Parameter(Mandatory=$true)]
    [string]$ResourceGroupName = "rg-tiendaropa",
    
    [Parameter(Mandatory=$false)]
    [string]$Location = "westeurope",
    
    [Parameter(Mandatory=$true)]
    [string]$SqlAdminPassword,
    
    [Parameter(Mandatory=$false)]
    [string]$Environment = "dev"
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Configurando recursos Azure para TiendaRopa API" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Nombres de recursos
$sqlServerName = "sqlserver-tiendaropa-$Environment"
$databaseName = "TiendaRopaDb"
$keyVaultName = "kv-tiendaropa-$Environment"
$serviceBusNamespace = "sb-tiendaropa-$Environment"
$queueName = "productos-queue"
$appServicePlanName = "plan-tiendaropa-$Environment"
$webAppName = "app-tiendaropa-$Environment"

Write-Host "Nombres de recursos:" -ForegroundColor Yellow
Write-Host "  Resource Group: $ResourceGroupName"
Write-Host "  SQL Server: $sqlServerName"
Write-Host "  Database: $databaseName"
Write-Host "  Key Vault: $keyVaultName"
Write-Host "  Service Bus: $serviceBusNamespace"
Write-Host "  Web App: $webAppName"
Write-Host ""

# 1. Crear Resource Group
Write-Host "[1/7] Creando Resource Group..." -ForegroundColor Green
az group create --name $ResourceGroupName --location $Location
Write-Host "? Resource Group creado" -ForegroundColor Green
Write-Host ""

# 2. Crear SQL Server y Database
Write-Host "[2/7] Creando Azure SQL Server y Database..." -ForegroundColor Green
az sql server create `
    --name $sqlServerName `
    --resource-group $ResourceGroupName `
    --location $Location `
    --admin-user sqladmin `
    --admin-password $SqlAdminPassword

# Permitir servicios de Azure
az sql server firewall-rule create `
    --resource-group $ResourceGroupName `
    --server $sqlServerName `
    --name AllowAzureServices `
    --start-ip-address 0.0.0.0 `
    --end-ip-address 0.0.0.0

# Crear base de datos
az sql db create `
    --resource-group $ResourceGroupName `
    --server $sqlServerName `
    --name $databaseName `
    --service-objective S0 `
    --backup-storage-redundancy Local

Write-Host "? SQL Server y Database creados" -ForegroundColor Green
Write-Host ""

# 3. Crear Key Vault
Write-Host "[3/7] Creando Azure Key Vault..." -ForegroundColor Green
az keyvault create `
    --name $keyVaultName `
    --resource-group $ResourceGroupName `
    --location $Location `
    --enable-rbac-authorization false

Write-Host "? Key Vault creado" -ForegroundColor Green
Write-Host ""

# 4. Crear Service Bus
Write-Host "[4/7] Creando Azure Service Bus..." -ForegroundColor Green
az servicebus namespace create `
    --name $serviceBusNamespace `
    --resource-group $ResourceGroupName `
    --location $Location `
    --sku Standard

az servicebus queue create `
    --name $queueName `
    --namespace-name $serviceBusNamespace `
    --resource-group $ResourceGroupName

Write-Host "? Service Bus creado" -ForegroundColor Green
Write-Host ""

# 5. Obtener connection strings
Write-Host "[5/7] Obteniendo connection strings..." -ForegroundColor Green

$sqlConnectionString = "Server=tcp:$sqlServerName.database.windows.net,1433;Initial Catalog=$databaseName;Persist Security Info=False;User ID=sqladmin;Password=$SqlAdminPassword;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"

$serviceBusConnectionString = az servicebus namespace authorization-rule keys list `
    --resource-group $ResourceGroupName `
    --namespace-name $serviceBusNamespace `
    --name RootManageSharedAccessKey `
    --query primaryConnectionString `
    --output tsv

Write-Host "? Connection strings obtenidos" -ForegroundColor Green
Write-Host ""

# 6. Almacenar secretos en Key Vault
Write-Host "[6/7] Almacenando secretos en Key Vault..." -ForegroundColor Green

az keyvault secret set `
    --vault-name $keyVaultName `
    --name "SqlDatabase--ConnectionString" `
    --value $sqlConnectionString

az keyvault secret set `
    --vault-name $keyVaultName `
    --name "ServiceBus--ConnectionString" `
    --value $serviceBusConnectionString

az keyvault secret set `
    --vault-name $keyVaultName `
    --name "ServiceBus--QueueName" `
    --value $queueName

Write-Host "? Secretos almacenados en Key Vault" -ForegroundColor Green
Write-Host ""

# 7. Crear App Service (opcional)
Write-Host "[7/7] Creando App Service..." -ForegroundColor Green

az appservice plan create `
    --name $appServicePlanName `
    --resource-group $ResourceGroupName `
    --sku B1 `
    --is-linux

az webapp create `
    --resource-group $ResourceGroupName `
    --plan $appServicePlanName `
    --name $webAppName `
    --runtime "DOTNETCORE:8.0"

# Habilitar Managed Identity
Write-Host "Habilitando Managed Identity..." -ForegroundColor Yellow
$principalId = az webapp identity assign `
    --name $webAppName `
    --resource-group $ResourceGroupName `
    --query principalId `
    --output tsv

# Dar permisos al Key Vault
Write-Host "Configurando permisos de Key Vault..." -ForegroundColor Yellow
az keyvault set-policy `
    --name $keyVaultName `
    --object-id $principalId `
    --secret-permissions get list

# Configurar App Settings
Write-Host "Configurando App Settings..." -ForegroundColor Yellow
az webapp config appsettings set `
    --name $webAppName `
    --resource-group $ResourceGroupName `
    --settings KeyVault__Uri="https://$keyVaultName.vault.azure.net/"

Write-Host "? App Service creado y configurado" -ForegroundColor Green
Write-Host ""

# Resumen
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Configuración completada exitosamente" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Información importante:" -ForegroundColor Yellow
Write-Host "  SQL Server: $sqlServerName.database.windows.net"
Write-Host "  Database: $databaseName"
Write-Host "  Key Vault: https://$keyVaultName.vault.azure.net/"
Write-Host "  Service Bus: $serviceBusNamespace.servicebus.windows.net"
Write-Host "  Queue: $queueName"
Write-Host "  Web App: https://$webAppName.azurewebsites.net"
Write-Host ""
Write-Host "Próximos pasos:" -ForegroundColor Yellow
Write-Host "  1. Ejecutar el script Database/AzureSqlSetup.sql en la base de datos"
Write-Host "  2. Desplegar la aplicación con: az webapp deploy"
Write-Host "  3. Configurar tu firewall local para acceder a SQL Server"
Write-Host ""
Write-Host "Comando para configurar firewall:" -ForegroundColor Cyan
Write-Host "  az sql server firewall-rule create --resource-group $ResourceGroupName --server $sqlServerName --name MyIP --start-ip-address YOUR_IP --end-ip-address YOUR_IP"
Write-Host ""
