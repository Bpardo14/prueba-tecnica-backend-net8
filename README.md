# Prueba Técnica Backend - .NET 8

## Descripción

El proyecto consiste en una API REST desarrollada en .NET 8 para gestionar registros almacenados en Oracle mediante procedimientos almacenados.

Además del CRUD solicitado, se realizó una optimización del procedimiento SP_LISTAR, se implementó la paginación desde la base de datos y se integró RabbitMQ para notificar la creación de registros con pesos superiores a 100.64.

## Tecnologías utilizadas

- .NET 8 / ASP.NET Core
- Oracle Database
- Oracle.ManagedDataAccess.Core
- PL/SQL
- RabbitMQ
- Swagger / OpenAPI
- xUnit y Moq
- Docker y Docker Compose

## Estructura del proyecto

```
prueba-tecnica/
├── src/
│   └── PruebaTecnica.Api/
├── tests/
│   └── PruebaTecnica.Tests/
├── oracle/
│   ├── init/
│   ├── sql/
│   └── benchmark/
├── rabbitmq/
├── scripts/
├── Dockerfile
├── docker-compose.yml
├── PruebaTecnica.sln
└── README.md
```

Para el desarrollo decidí separar las responsabilidades dentro del proyecto API de la siguiente manera:

- Controllers: manejo de las solicitudes HTTP.
- Services: lógica de negocio.
- Repositories: comunicación con Oracle.
- DTOs: contratos y validaciones de entrada y salida.
- Models: representación interna de los datos.
- Messaging: publicación de mensajes en RabbitMQ.
- Exceptions: manejo de errores.
- Configuration: configuración de las conexiones.
- OpenApi: configuración adicional de Swagger.

Opté por utilizar ADO.NET directamente en lugar de un ORM, principalmente porque el requerimiento está basado en procedimientos almacenados y permite tener mayor control sobre los parámetros, cursores y transacciones de Oracle.

## Ejecución del proyecto

### Requisitos

- Docker y Docker Compose.
- SDK de .NET 8, en caso de ejecutar la API localmente o correr las pruebas unitarias.

### Ejecución con Docker

Desde la raíz del proyecto ejecutar:

```bash
docker compose up -d --build
```

Para revisar el estado de los contenedores:

```bash
docker compose ps
```

En el primer inicio, Oracle realizará la carga de los 100.000 registros iniciales. Es necesario esperar a que los servicios estén disponibles.

Para verificar el entorno desde Windows:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\verificar.ps1
```

Desde Linux:

```bash
bash ./scripts/verificar.sh
```

Una vez levantados los servicios, se puede acceder a:

- Swagger: http://localhost:5000/swagger
- API: http://localhost:5000/api/datos
- OpenAPI: http://localhost:5000/swagger/v1/swagger.json
- RabbitMQ Management: http://localhost:15672

### Credenciales locales

| Servicio | Usuario | Contraseña | Puerto |
|---|---|---|---|
| Oracle | prueba | prueba | 1521 |
| RabbitMQ | prueba | prueba | 5672 |
| RabbitMQ Management | prueba | prueba | 15672 |

El servicio de Oracle utilizado es FREEPDB1.

Las credenciales corresponden únicamente al entorno local de la prueba.

### Ejecución local de la API

También es posible ejecutar la API directamente con .NET, manteniendo Oracle y RabbitMQ en Docker.

```bash
docker compose stop api
docker compose up -d oracle rabbitmq
dotnet restore
dotnet run --project src/PruebaTecnica.Api --launch-profile http --urls http://localhost:5000
```

## Endpoints

| Método | Ruta | Descripción |
|---|---|---|
| GET | /api/datos?pagina=1 | Listado paginado |
| GET | /api/datos/{id} | Obtener registro por ID |
| POST | /api/datos | Crear registro |
| PATCH | /api/datos/{id} | Actualizar descripción |
| DELETE | /api/datos/{id} | Eliminar registro |

### Listado de registros

El listado recibe únicamente el número de página y devuelve un máximo de 20 registros por solicitud.

La paginación se realiza directamente en Oracle, no en memoria desde la aplicación.

La respuesta incluye:

- Página actual.
- Tamaño de página.
- Total de registros.
- Total de páginas.
- Listado de registros con su respectivo total por código.

Si no se indica una página, se utiliza la primera. Si la página solicitada supera las disponibles, se devuelve un listado vacío.

### Creación de registros

Ejemplo de solicitud POST:

```json
{
  "codigo": "PRUEBA-001",
  "secuencia": 1,
  "fechaRecepcion": "2026-11-30T10:00:00",
  "peso": 150.50,
  "descripcion": "Registro de prueba"
}
```

Respuesta HTTP 201:

```json
{
  "id": 100001
}
```

El ID es generado mediante la secuencia de Oracle. Si ya existe un registro con la misma combinación de código y secuencia, se devuelve HTTP 409.

### Actualización de descripción

Para esta operación utilicé PATCH, ya que solamente se modifica una propiedad del registro.

```json
{
  "descripcion": "Nueva descripción"
}
```

También se permite establecer la descripción como nula:

```json
{
  "descripcion": null
}
```

La descripción admite hasta 320 caracteres. Si se envía cualquier otro campo, la solicitud es rechazada antes de realizar la operación en Oracle.

## Optimización de SP_LISTAR

Al revisar el procedimiento original identifiqué dos puntos que podían afectar su rendimiento.

El primero era el uso de la función FN_TOTAL_POR_CODIGO dentro del SELECT:

```sql
FN_TOTAL_POR_CODIGO(d.CODIGO) AS TOTAL_CODIGO
```

Esta función ejecutaba internamente una consulta COUNT por cada invocación, generando operaciones repetitivas sobre la tabla DATOS.

Para evitar esto, reemplacé la función por un conteo analítico:

```sql
COUNT(*) OVER (
    PARTITION BY d.CODIGO
) AS TOTAL_CODIGO
```

El segundo punto era la conversión de la fecha de recepción a texto para realizar el ordenamiento:

```sql
ORDER BY TO_CHAR(
    d.FECHARECEPCION,
    'YYYYMMDDHH24MISSFF6'
) DESC
```

Esta conversión no era necesaria, por lo que se reemplazó por:

```sql
ORDER BY d.FECHARECEPCION DESC, d.ID DESC
```

Agregué el ID como segundo criterio de ordenamiento para evitar resultados ambiguos cuando dos registros tienen la misma fecha.

También incorporé dos procedimientos al package existente:

- SP_LISTAR_PAGINADO: realiza la paginación en Oracle mediante OFFSET y FETCH NEXT.
- SP_ACTUALIZAR_DESCRIPCION: permite actualizar únicamente la descripción sin modificar los demás campos.

Los procedimientos originales se conservaron para mantener compatibilidad.

### Resultados de rendimiento

Realicé tres ejecuciones de cada versión, utilizando un total de 100.007 registros y recorriendo completamente los cursores.

| Prueba | Original | Optimizado |
|---|---:|---:|
| 1 | 1.71 s | 0.64 s |
| 2 | 1.59 s | 0.42 s |
| 3 | 1.56 s | 0.42 s |
| Promedio | 1.620 s | 0.493 s |

La reducción del tiempo promedio fue de **69.55%**, obteniendo una mejora de aproximadamente 3.28 veces respecto a la versión original.

### Planes de ejecución

También revisé los planes de ejecución de ambas consultas.

| Operación | Original | Optimizado |
|---|---|---|
| Costo estimado | 1765 | 2734 |
| Acceso a tabla | TABLE ACCESS FULL | TABLE ACCESS BY INDEX ROWID |
| Operación analítica | No | WINDOW BUFFER |
| Índice en el plan principal | No | UX_DATOS_COD_SEC |

Un punto interesante es que el costo estimado de la consulta optimizada es mayor, pero su tiempo real de ejecución es menor.

Esto se debe considerar al interpretar los resultados, ya que el costo estimado no representa directamente el tiempo de ejecución y el plan original no refleja completamente el trabajo realizado dentro de la función PL/SQL.

No fue necesario crear índices adicionales para obtener la mejora observada.

### Reproducir las pruebas de rendimiento

Los scripts se encuentran en:

```
oracle/benchmark/benchmark_listar.sql
oracle/benchmark/explain_plan_listar.sql
```

Para ejecutarlos:

```bash
docker cp oracle/benchmark/benchmark_listar.sql prueba-oracle:/tmp/benchmark_listar.sql
docker cp oracle/benchmark/explain_plan_listar.sql prueba-oracle:/tmp/explain_plan_listar.sql

docker exec -it prueba-oracle sqlplus prueba/prueba@//localhost/FREEPDB1
```

Desde SQLPlus:

```sql
@/tmp/benchmark_listar.sql
@/tmp/explain_plan_listar.sql
```

El benchmark compara una consulta equivalente al listado original sin filtro con el procedimiento optimizado.

Los tiempos obtenidos corresponden a mi entorno local y pueden variar dependiendo de los recursos disponibles y la carga de Oracle. No se realizaron mediciones de CPU o memoria.

## Integración con RabbitMQ

La publicación se realiza únicamente cuando la creación del registro fue exitosa y su peso es superior a 100.64.

Utilicé decimal para representar el peso y evitar problemas de precisión al comparar el valor con el umbral solicitado.

Configuración del mensaje:

- Cola: pesos_especiales.
- Cola durable.
- Mensajes persistentes.
- Content-Type: application/json.
- Confirmación de publicación habilitada.

Ejemplo:

```json
{
  "id": 100123
}
```

Durante las pruebas validé los siguientes casos:

| Peso | Publicación |
|---|---|
| 85.50 | No |
| 100.64 | No |
| 100.6401 | Sí |
| 150.50 | Sí |

### Manejo de fallos

Decidí realizar la publicación después de confirmar la transacción en Oracle, para evitar enviar notificaciones de registros que no fueron creados correctamente.

Si RabbitMQ no está disponible, el registro permanece creado, se registra el error junto con su ID y la API devuelve HTTP 201.

La publicación tiene un tiempo límite de 10 segundos.

Esta implementación tiene como limitación que una notificación podría perderse si RabbitMQ falla después de confirmar la creación en Oracle. Actualmente no existe un mecanismo persistente de reintentos.

Para un escenario productivo implementaría el patrón Transactional Outbox, permitiendo almacenar el evento pendiente dentro de la misma transacción y realizar su publicación posteriormente.

## Validaciones y manejo de errores

Se implementaron validaciones mediante Data Annotations y validaciones adicionales según las restricciones de Oracle.

Las solicitudes con propiedades no permitidas son rechazadas mediante la configuración de deserialización JSON.

También se implementó un manejador global de excepciones para evitar exponer información interna de la aplicación.

Las respuestas de error utilizan ProblemDetails según RFC 9457, con Content-Type application/problem+json.

Los códigos de respuesta documentados en Swagger son:

| Operación | Códigos HTTP |
|---|---|
| Listar | 200, 400, 500 |
| Obtener | 200, 400, 404, 500 |
| Crear | 201, 400, 409, 415, 500 |
| Actualizar | 204, 400, 404, 415, 500 |
| Eliminar | 204, 400, 404, 500 |

La documentación OpenAPI incluye los comentarios XML de los controladores, operaciones y DTOs.

## Pruebas unitarias

Se incorporaron pruebas utilizando xUnit y Moq, principalmente para validar la lógica del servicio y los DTOs.

Las pruebas incluyen:

- Publicación de mensajes según el peso.
- Fallos durante la creación de registros.
- Indisponibilidad de RabbitMQ.
- Cálculo de páginas.
- Validaciones de entrada.
- Actualización de descripción.
- Rechazo de propiedades no permitidas.

Para ejecutar las pruebas:

```bash
dotnet test --configuration Release
```

Resultado de la última ejecución:

```
Pruebas ejecutadas: 39
Pruebas aprobadas: 39
Pruebas fallidas: 0
Pruebas omitidas: 0
Duración: 248 ms
```

La compilación en configuración Release también finalizó sin errores ni advertencias.

Adicionalmente, realicé pruebas manuales del CRUD, paginación, manejo de errores HTTP, publicación de mensajes y comunicación entre los contenedores de Docker.

Las pruebas unitarias utilizan dependencias simuladas y no necesitan los servicios de Oracle y RabbitMQ en ejecución.

## Consideraciones y posibles mejoras

Durante el desarrollo prioricé los requerimientos de la prueba y traté de mantener una estructura sencilla, evitando agregar dependencias o componentes que no fueran necesarios.

Algunas mejoras que consideraría para una siguiente versión son:

- Implementar Transactional Outbox para la publicación de mensajes.
- Reutilizar las conexiones de RabbitMQ.
- Incorporar pruebas de integración automatizadas.
- Agregar autenticación y autorización.
- Mejorar la observabilidad mediante métricas y health checks.
- Revisar la validación de caracteres multibyte según la configuración de la columna CODIGO.
- Estandarizar el idioma y los campos opcionales de las respuestas de error.

Actualmente el conteo total y la consulta paginada se ejecutan por separado, por lo que podrían existir diferencias ante modificaciones concurrentes de los registros.

## Detener el entorno

Para detener los contenedores conservando los datos:

```bash
docker compose down
```

Para eliminar los volúmenes y volver a inicializar completamente el entorno:

```bash
docker compose down -v
docker compose up -d --build
```

Tener en cuenta que esta última opción elimina los datos almacenados en los volúmenes de Oracle y RabbitMQ.

Si se utiliza una base de datos previamente inicializada, los cambios del package deben aplicarse ejecutando los scripts 02_pkg_datos_spec.sql y 03_pkg_datos_body.sql, en ese orden, mediante SQLPlus.