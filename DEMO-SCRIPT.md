# ?? Script de Demo Completo - "Más Allá de la IA: Integración Moderna"

## ?? Pre-requisitos para la Demo

### Recursos Azure necesarios:
- ? Azure SQL Database con datos
- ? Azure Key Vault con secretos configurados
- ? Azure Service Bus con colas creadas
- ? Azure OpenAI (opcional)
- ? Logic App desplegado (opcional)
- ? Azure Functions desplegadas (opcional)

### Herramientas en tu máquina:
- Postman o Insomnia (para requests)
- Azure Portal abierto en otra ventana
- VS Code con el proyecto abierto
- SQL Server Management Studio / Azure Data Studio

---

## ?? PARTE 1: Introducción (2-3 minutos)

### Mensaje Clave
> "Hoy vamos a ver cómo diseñar arquitecturas modernas que integren sistemas reales, usando Azure como plataforma, y demostrando que **la IA es un componente más**, no el centro de la solución."

### Diagrama a mostrar

```
???????????????????????????????????????????????????????????
?             Cliente (Postman / Frontend)                 ?
???????????????????????????????????????????????????????????
                        ?
            ????????????????????????
            ?   API Gateway        ?
            ?   (TiendaRopa API)   ?
            ????????????????????????
                        ?
        ?????????????????????????????????
        ?               ?               ?
???????????????  ???????????????  ?????????????
? Productos   ?  ?  Pedidos    ?  ?   IA      ?
? Service     ?  ?  Service    ?  ? (OpenAI)  ?
???????????????  ???????????????  ?????????????
       ?                ?
       ??????????????????
                ?
    ??????????????????????????
    ?   Service Bus          ?
    ?  (Event Backbone)      ?
    ??????????????????????????
                ?
    ??????????????????????????
    ?           ?            ?
??????????  ???????????  ?????????????
?Functions?  ?Logic App?  ?Analytics  ?
???????????  ???????????  ?????????????
```

---

## ?? PARTE 2: Arquitectura Base - Event-Driven (5-7 minutos)

### Demo 1: Crear un Producto y Ver el Evento

**1. Abrir Swagger UI** (`https://localhost:5001`)

**2. POST `/api/productos`**
```json
{
  "nombre": "Camiseta Tech Demo",
  "descripcion": "Producto creado en la demo en vivo",
  "precio": 29.99,
  "stock": 100,
  "categoria": "Camisetas"
}
```

**3. Mostrar respuesta** ? 201 Created

**4. Ir a Azure Portal ? Service Bus ? productos-queue**
- Mostrar el mensaje en la cola
- **Punto clave**: "El API no espera a que se procese el mensaje. Es completamente asíncrono."

**5. Ver logs en la consola del API**
```
info: TiendaRopaApi.Services.ServiceBusService[0]
      Mensaje enviado a Service Bus. Operación: CREACION_PRODUCTO
```

### Demo 2: Consultar Productos

**1. GET `/api/productos`**

**2. Mostrar la lista de productos**

**3. Explicar**:
> "Cada consulta también genera un evento. Esto nos permite hacer analytics en tiempo real sin impactar la performance del API."

---

## ?? PARTE 3: Microservicio de Pedidos - Saga Pattern (5-7 minutos)

### Demo 3: Crear un Pedido Completo

**1. POST `/api/pedidos`**
```json
{
  "clienteNombre": "Juan Pérez",
  "clienteEmail": "juan@example.com",
  "detalles": [
    {
      "productoId": 1,
      "cantidad": 2
    },
    {
      "productoId": 5,
      "cantidad": 1
    }
  ]
}
```

**2. Mostrar respuesta** con el pedido creado

**3. Abrir Azure SQL Database** en otra ventana

**4. Ejecutar query**:
```sql
-- Ver el pedido recién creado
SELECT * FROM Pedidos ORDER BY Id DESC;

-- Ver los detalles
SELECT * FROM DetallesPedido WHERE PedidoId = (SELECT MAX(Id) FROM Pedidos);

-- Ver que el stock se redujo
SELECT Id, Nombre, Stock FROM Productos WHERE Id IN (1, 5);
```

**5. Explicar el flujo**:
> "Esto es un **Saga Pattern**: 
> 1. Validamos stock
> 2. Creamos el pedido
> 3. Reducimos el stock automáticamente
> 4. Si algo falla, rollback completo
> 5. Publicamos evento a Service Bus
> Todo en una transacción."

**6. Ir a Service Bus ? Ver mensaje "PEDIDO_CREADO"**

---

## ?? PARTE 4: Logic App - Integración Sin Código (3-5 minutos)

### Demo 4: Notificación Automática

**1. Abrir Azure Portal ? Logic App ? Run History**

**2. Mostrar la última ejecución**
- Input: El mensaje de Service Bus
- Steps: Parse JSON ? Condition ? Send Email
- Output: Email enviado

**3. (Opcional) Mostrar email recibido** en Gmail/Outlook

**4. Punto clave**:
> "Logic Apps nos permite integrar con +400 servicios sin escribir código. Es perfecto para:
> - Notificaciones (Email, SMS, Teams)
> - Integración con CRM (Salesforce, Dynamics)
> - Workflows de aprobación
> - Sincronización de datos"

---

## ? PARTE 5: Azure Functions - Procesamiento de Eventos (3-5 minutos)

### Demo 5: Function procesando eventos en tiempo real

**1. Si tienes Functions desplegadas**:
- Abrir Azure Portal ? Function App
- Ir a Monitor ? Logs en vivo
- Crear otro producto
- Ver el log de la Function procesando el evento

**2. Si no están desplegadas, mostrar el código**:

```csharp
[Function("ProcessProductEvents")]
public async Task Run(
    [ServiceBusTrigger("productos-queue")] string message)
{
    _logger.LogInformation("Procesando: {Message}", message);
    
    // Aquí podríamos:
    // - Guardar en Cosmos DB para analytics
    // - Indexar en Azure Search
    // - Enviar a un Data Lake
    // - Calcular métricas en tiempo real
}
```

**3. Explicar**:
> "Las Functions nos dan **flexibilidad total**. Podemos procesar eventos, hacer transformaciones, conectarnos a cualquier sistema. Y se escalan automáticamente."

---

## ?? PARTE 6: IA como Servicio (NO como centro) (5-7 minutos)

### Demo 6: Generar Descripción con IA

**1. POST `/api/productos/1/generar-descripcion`**

**2. Mostrar la descripción generada**

**3. Punto clave**:
> "¿Ven esto? La IA **enriquece** el producto, pero:
> - El API funciona sin ella
> - No depende de ella para operaciones críticas
> - Es un servicio más en nuestra arquitectura"

### Demo 7: Recomendaciones de Productos

**1. POST `/api/productos/recomendaciones`**
```json
[1, 2, 5]
```

**2. Mostrar recomendaciones generadas**

**3. Explicar**:
> "Esto es útil para e-commerce, pero imaginen que OpenAI tiene downtime. ¿Qué pasa?
> - **Mi tienda sigue funcionando** ?
> - Solo este endpoint falla, el resto operativo
> - Puedo cambiar el provider de IA sin tocar la arquitectura"

### Demo 8: Chatbot de Soporte

**1. POST `/api/productos/chatbot`**
```json
"¿Cuál es su política de devoluciones?"
```

**2. Mostrar respuesta del chatbot**

**3. Contraste**:
> "Esto es **IA aplicada correctamente**:
> - Mejora la experiencia
> - Reduce carga de soporte
> - Pero no es crítico para el negocio"

---

## ?? PARTE 7: Observabilidad y Resiliencia (3-5 minutos)

### Demo 9: Health Checks

**1. GET `/health`**
```json
{
  "status": "Healthy",
  "results": {
    "database": {
      "status": "Healthy"
    }
  }
}
```

**2. Explicar**:
> "En producción, esto es crítico:
> - Kubernetes/AKS usa health checks
> - Load balancers detectan servicios caídos
> - Alertas automáticas"

### Demo 10: Logs Estructurados

**1. Abrir consola del API**

**2. Crear un producto y mostrar logs**:
```
info: Producto 123 creado exitosamente por Usuario
info: Mensaje enviado a Service Bus. Operación: CREACION_PRODUCTO
```

**3. (Si tienes Application Insights) Mostrar dashboard**:
- Request duration
- Failure rate
- Dependencies
- Live metrics

---

## ?? PARTE 8: Patrones de Integración Modernos (5-7 minutos)

### Resumen de lo que hemos visto

| Patrón | Implementación | Beneficio |
|--------|----------------|-----------|
| **Event-Driven** | Service Bus | Desacoplamiento, escalabilidad |
| **Saga Pattern** | Pedidos API | Transacciones distribuidas |
| **CQRS** | Separar lectura/escritura | Performance optimizada |
| **API Gateway** | (Opcional APIM) | Seguridad, rate limiting |
| **Circuit Breaker** | Polly (Código) | Resiliencia ante fallos |
| **Outbox Pattern** | Service Bus + DB | Garantía de delivery |

### Diagrama de flujo completo

```
Cliente crea pedido
  ?
API valida y crea pedido
  ?
Transacción DB (ACID)
  ?
Publica evento a Service Bus (eventual consistency)
  ?
?? Logic App ? Envía email
?? Function ? Procesa analytics
?? (Opcional) IA ? Genera recomendaciones
```

---

## ?? PARTE 9: Comparación con enfoques incorrectos (3-5 minutos)

### ? Arquitectura Centrada en IA (Mal ejemplo)

```
Todo pasa por IA
  ?
Sistema lento y frágil
  ?
Si IA cae ? Todo cae
  ?
Costos altísimos
```

### ? Arquitectura de Integración con IA (Nuestro enfoque)

```
Servicios independientes
  ?
Event-driven backbone
  ?
IA como servicio opcional
  ?
Resiliencia y escalabilidad
```

---

## ?? PARTE 10: Conclusiones y Takeaways (3 minutos)

### Mensajes Clave

1. **Event-Driven Architecture es el futuro**
   - Desacoplamiento
   - Escalabilidad
   - Resiliencia

2. **La IA es un servicio más, no el centro**
   - Enriquece la experiencia
   - No debe ser crítico
   - Fácil de reemplazar

3. **Azure facilita la integración moderna**
   - Service Bus para mensajería
   - Logic Apps para no-code
   - Functions para flexibilidad
   - Key Vault para seguridad

4. **Patrones probados en producción**
   - Saga Pattern
   - CQRS
   - Circuit Breaker
   - Health Checks

### Recursos para seguir aprendiendo

- Código completo: [Tu repo de GitHub]
- Documentación: README.md, BEST_PRACTICES.md
- Scripts de setup: Automatización completa

---

## ?? Métricas de la Demo

| Componente | Operación | Tiempo | Resultado |
|------------|-----------|--------|-----------|
| Crear Producto | POST | ~50ms | ? Evento publicado |
| Crear Pedido | POST | ~200ms | ? Stock actualizado |
| Generar IA | POST | ~3s | ? Descripción generada |
| Health Check | GET | ~10ms | ? Sistema saludable |

---

## ?? Preguntas y Respuestas

### Preguntas frecuentes esperadas:

**Q: ¿Qué pasa si Service Bus tiene latencia?**
A: El API responde inmediatamente. El evento se procesa de forma asíncrona. Si hay delay, no afecta al usuario.

**Q: ¿Cómo manejan transacciones distribuidas?**
A: Saga Pattern con compensaciones. Si un step falla, ejecutamos rollback compensatorio.

**Q: ¿Cuánto cuesta esto en Azure?**
A: Para 10,000 requests/día:
- SQL Database: ~$5/día (S0 tier)
- Service Bus: ~$0.05/día (Standard)
- Functions: Casi gratis (1M gratis/mes)
- OpenAI: ~$10/día (depende de uso)
**Total: ~$500/mes para producción pequeña**

**Q: ¿Por qué no usar Kafka en lugar de Service Bus?**
A: Service Bus es managed, más fácil de operar. Kafka es mejor para streaming de alto volumen (millones de eventos/seg). Depende del caso de uso.

---

## ?? Tips para la presentación

1. **Practica el flujo**: La demo debe ser fluida, sin buscar cosas
2. **Ten backups**: Capturas de pantalla por si internet falla
3. **Explica mientras ejecutas**: No hagas clic en silencio
4. **Muestra errores intencionales**: Simula un fallo y muestra cómo se recupera
5. **Interactúa con la audiencia**: "¿Alguien ha usado Service Bus?" 
6. **Tiempo**: Reserva 5 minutos al final para Q&A

---

## ??? Preparación Pre-Demo (1 hora antes)

- [ ] Todos los servicios Azure corriendo
- [ ] Base de datos con datos de prueba
- [ ] Postman con requests guardadas
- [ ] Azure Portal abierto con tabs preparados
- [ ] VS Code abierto en el proyecto
- [ ] Presentación de slides lista (si usas)
- [ ] Agua y backup de internet

---

## ?? ¡Buena suerte con tu demo!

Recuerda: **No se trata de mostrar código perfecto, sino de demostrar conceptos y patrones que la audiencia pueda aplicar.**

