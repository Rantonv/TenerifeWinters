# Logic Apps - Notificaciones Automáticas

## Descripción

Logic App que escucha eventos de Service Bus y envía notificaciones automáticas por email usando SendGrid.

## Arquitectura

```
Service Bus Queue (pedidos-queue)
    ?
Logic App Trigger
    ?
Parse JSON Message
    ?
Condition: ¿Es "PEDIDO_CREADO"?
    ?? Sí ? Send Email (SendGrid)
    ?? No ? Log & Skip
    ?
Complete Service Bus Message
```

## Deploy con ARM Template

### 1. Crear parámetros

Crear archivo `parameters.json`:

```json
{
  "$schema": "https://schema.management.azure.com/schemas/2019-04-01/deploymentParameters.json#",
  "contentVersion": "1.0.0.0",
  "parameters": {
    "logicAppName": {
      "value": "tiendaropa-notifications-logicapp"
    },
    "serviceBusConnectionString": {
      "value": "Endpoint=sb://..."
    },
    "sendGridApiKey": {
      "value": "SG.xxxxx"
    }
  }
}
```

### 2. Deploy

```bash
# Con Azure CLI
az deployment group create \
  --resource-group rg-tiendaropa \
  --template-file notification-logicapp-template.json \
  --parameters parameters.json

# Con PowerShell
New-AzResourceGroupDeployment `
  -ResourceGroupName rg-tiendaropa `
  -TemplateFile notification-logicapp-template.json `
  -TemplateParameterFile parameters.json
```

## Configuración Manual (Portal Azure)

### 1. Crear Logic App

1. Ir a Azure Portal
2. Crear recurso ? Logic App
3. Nombre: `tiendaropa-notifications-logicapp`
4. Region: West Europe
5. Plan: Consumption

### 2. Configurar Trigger

1. Diseñador ? "When a message is received in a queue (auto-complete)"
2. Connection:
   - Name: `ServiceBusConnection`
   - Connection String: Tu Service Bus connection string
3. Queue Name: `pedidos-queue`
4. Frequency: 1 minute

### 3. Agregar Parse JSON

1. New Step ? "Parse JSON"
2. Content: `@base64ToString(triggerBody()?['ContentData'])`
3. Schema:
```json
{
  "type": "object",
  "properties": {
    "OperationType": { "type": "string" },
    "Timestamp": { "type": "string" },
    "PedidoId": { "type": "integer" },
    "Cliente": { "type": "string" },
    "Email": { "type": "string" },
    "Total": { "type": "number" },
    "CantidadItems": { "type": "integer" }
  }
}
```

### 4. Agregar Condition

1. New Step ? "Condition"
2. Condición: `@body('Parse_JSON')?['OperationType']` equals `PEDIDO_CREADO`

### 5. Agregar SendGrid (True branch)

1. True ? Add action ? "SendGrid - Send email (V4)"
2. Connection:
   - Name: `SendGridConnection`
   - API Key: Tu SendGrid API Key
3. Configurar email:
   - From: `noreply@tiendaropa.com`
   - To: `@{body('Parse_JSON')?['Email']}`
   - Subject: `Confirmación de Pedido #@{body('Parse_JSON')?['PedidoId']}`
   - Body (HTML):
```html
<h1>¡Gracias por tu pedido!</h1>
<p>Hola @{body('Parse_JSON')?['Cliente']},</p>
<p>Tu pedido <strong>#@{body('Parse_JSON')?['PedidoId']}</strong> ha sido confirmado.</p>
<p><strong>Total:</strong> €@{body('Parse_JSON')?['Total']}</p>
<p>Cantidad de items: @{body('Parse_JSON')?['CantidadItems']}</p>
<br>
<p>Te enviaremos un email cuando tu pedido sea enviado.</p>
<p>Gracias por confiar en TiendaRopa</p>
```

### 6. Guardar y Probar

1. Save
2. Run Trigger
3. Crear un pedido en el API
4. Ver ejecución en "Run History"

## Variantes de Logic Apps

### Logic App #2: Notificación de Estado Actualizado

```
Trigger: Service Bus Topic "pedidos-topic"
Filter: OperationType = "PEDIDO_ESTADO_ACTUALIZADO"
Action: 
  - Parse JSON
  - Condition on EstadoNuevo
    - "Enviado" ? Email "Tu pedido ha sido enviado"
    - "Entregado" ? Email "Tu pedido ha sido entregado"
    - "Cancelado" ? Email "Tu pedido ha sido cancelado"
```

### Logic App #3: Alertas de Stock Bajo

```
Trigger: Service Bus Topic "productos-topic"
Filter: OperationType = "ACTUALIZACION_PRODUCTO"
Action:
  - Parse JSON
  - Condition: Stock < 10
  - True ? Send Teams Message to #inventory-alerts
```

### Logic App #4: Integración con CRM

```
Trigger: Service Bus Topic "pedidos-topic"
Filter: OperationType = "PEDIDO_CREADO"
Action:
  - Parse JSON
  - Dynamics 365 - Create Order
  - Salesforce - Create Opportunity
```

## Conectores Útiles

### Email
- **SendGrid**: Emails transaccionales
- **Office 365 Outlook**: Para uso interno
- **Gmail**: Alternativa

### SMS
- **Twilio**: SMS, WhatsApp
- **Azure Communication Services**: SMS nativo Azure

### Notificaciones Push
- **Azure Notification Hubs**: Push notifications
- **OneSignal**: Multi-plataforma

### CRM / ERP
- **Dynamics 365**: Microsoft CRM
- **Salesforce**: Sales CRM
- **SAP**: ERP integration

### Comunicación Interna
- **Microsoft Teams**: Alertas al equipo
- **Slack**: Notificaciones a canales
- **Discord**: Webhooks

### Storage / Database
- **Azure Cosmos DB**: NoSQL
- **Azure SQL Database**: Relational
- **Azure Blob Storage**: Files

### Analytics
- **Azure Event Hubs**: Streaming
- **Power BI**: Dashboards
- **Azure Data Explorer**: Time series

## Monitoring

### Run History

Ver en Azure Portal:
- Logic App ? Overview ? Runs history
- Ver inputs/outputs de cada step
- Ver errores y duración

### Application Insights

Habilitar diagnostic settings:
```bash
az monitor diagnostic-settings create \
  --resource-id $(az logic workflow show --name tiendaropa-notifications-logicapp --resource-group rg-tiendaropa --query id -o tsv) \
  --name LogicAppLogs \
  --logs '[{"category":"WorkflowRuntime","enabled":true}]' \
  --workspace $(az monitor log-analytics workspace show --workspace-name tiendaropa-workspace --resource-group rg-tiendaropa --query id -o tsv)
```

### Queries útiles (Log Analytics)

```kusto
// Todas las ejecuciones en la última hora
AzureDiagnostics
| where Category == "WorkflowRuntime"
| where TimeGenerated > ago(1h)
| project TimeGenerated, status_s, workflowName_s

// Ejecuciones fallidas
AzureDiagnostics
| where Category == "WorkflowRuntime"
| where status_s == "Failed"
| project TimeGenerated, resource_runId_s, error_message_s

// Duración promedio
AzureDiagnostics
| where Category == "WorkflowRuntime"
| summarize avg(duration_d) by bin(TimeGenerated, 1h)
```

## Costos

**Consumption Plan**:
- Primeras 4,000 acciones: Gratis
- Después: $0.000025 por acción
- Conectores estándar: Incluidos
- Conectores premium: $0.08 - $0.16 por acción

**Ejemplo**:
- 1,000 pedidos/día
- 5 acciones por pedido = 5,000 acciones/día
- Costo mensual: ~$40

## Mejores Prácticas

1. **Idempotencia**: Verificar que el email no se haya enviado
2. **Error Handling**: Usar "Configure run after" para manejar errores
3. **Retry Policy**: Configurar reintentos automáticos
4. **Timeout**: Establecer timeouts apropiados
5. **Logging**: Agregar "Compose" actions para logging
6. **Testing**: Usar el portal para testear con datos reales
7. **Versioning**: Mantener versiones del workflow

## Testing Local

No es posible ejecutar Logic Apps localmente, pero puedes:

1. **Designer en VS Code**: 
   ```bash
   code --install-extension ms-azuretools.vscode-logicapps
   ```

2. **Mockear con Postman**:
   - Obtener callback URL del Logic App
   - Enviar requests de prueba

3. **Ambiente de Dev**:
   - Crear Logic App en suscripción de dev
   - Usar queues de prueba

## Alternativas

### Azure Functions
- Más control y flexibilidad
- Mejor para lógica compleja
- Requiere más código

### Power Automate
- No-code/Low-code
- Perfecto para automatizaciones simples
- Límites de API calls

### Durable Functions
- Workflows complejos con estado
- Mejor performance
- Más complejo de mantener

## Referencias

- [Logic Apps Docs](https://docs.microsoft.com/azure/logic-apps/)
- [Connectors Reference](https://docs.microsoft.com/connectors/)
- [ARM Template Schema](https://docs.microsoft.com/azure/templates/microsoft.logic/workflows)
- [Pricing](https://azure.microsoft.com/pricing/details/logic-apps/)
