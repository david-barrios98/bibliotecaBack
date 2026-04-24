# Biblioteca API — Documentación del proyecto

API REST para una **prueba técnica de biblioteca**: gestión de **autores**, **libros** (con **portada multipart**), **préstamos** (alta y **devolución**) y **reportes** sobre SQL Server mediante **Dapper**.

---

## Tabla de contenidos

1. [Requisitos](#requisitos)
2. [Estructura del repositorio y decisiones de diseño](#estructura-del-repositorio-y-decisiones-de-diseño)
3. [Configuración de la cadena de conexión](#configuración-de-la-cadena-de-conexión)
4. [Quick start (revisor de la prueba)](#quick-start-revisor-de-la-prueba)
5. [Cómo ejecutar la API](#cómo-ejecutar-la-api)
6. [Cliente front (SPA / otro repositorio)](#cliente-front-spa--otro-repositorio)
7. [Swagger / OpenAPI](#swagger--openapi)
8. [Contrato de respuesta (`ApiResponse<T>` y paginación)](#contrato-de-respuesta-apiresponset-y-paginación)
9. [Catálogo de endpoints](#catálogo-de-endpoints)
10. [Endpoint: alta/edición de libro con portada (`multipart/form-data`)](#endpoint-altaedición-de-libro-con-portada-multipartform-data)
11. [Endpoint: devolución de préstamo](#endpoint-devolución-de-préstamo)
12. [Health checks (liveness/readiness)](#health-checks-livenessreadiness)
13. [Autenticación (JWT) y usuarios admin](#autenticación-jwt-y-usuarios-admin)
14. [Base de datos: migraciones con EF Core](#base-de-datos-migraciones-con-ef-core)
15. [Seed de datos (Admin vs DemoData)](#seed-de-datos-admin-vs-demodata)
16. [CI (GitHub Actions) y Docker](#ci-github-actions-y-docker)
17. [Pruebas y cobertura de código](#pruebas-y-cobertura-de-código)

---

## Requisitos

| Componente | Detalle |
|------------|---------|
| **SDK .NET** | Versión compatible con `TargetFramework` del proyecto (actualmente **net10.0**). Comprobar en `Api/Api.csproj`. |
| **SQL Server** | Instancia accesible (LocalDB, SQL Express, instancia nombrada, Azure SQL, contenedor Docker, etc.). |
| **Redis (opcional)** | Si se configura, se usa para cache distribuida (refresh/revocación JWT). Si no, se usa cache en memoria. |
| **Herramientas opcionales** | `dotnet-ef` (CLI de EF Core) para migraciones; [ReportGenerator](https://github.com/danielpalme/ReportGenerator) para informes HTML de cobertura. |

---

## Estructura del repositorio y decisiones de diseño

### Organización en capas

```text
control.pruebas/
├── Api/                    # ASP.NET Core: controladores, Swagger, middleware, extensiones de DI
├── Application/          # Casos de uso (CQRS con MediatR), DTOs, FluentValidation
├── Domain/               # Entidades de dominio (Author, Book, Loan)
├── Infrastructure/       # EF Core (escritura), Dapper (consultas/reportes), servicios de archivos
└── Test/                 # Pruebas unitarias e integración (xUnit, WebApplicationFactory, LocalDB opcional)
```

### Decisiones clave (resumen ejecutivo)

- **CQRS pragmático**: comandos/consultas con **MediatR** en `Application`; los controladores solo orquestan y delegan.
- **Persistencia dual**: **EF Core** para comandos y transacciones (`UnitOfWork`); **Dapper** para reportes y algunas lecturas complejas (SQL explícito, índices, `NOLOCK` donde aplica).
- **Respuesta homogénea**: casi todas las respuestas JSON van envueltas en **`ApiResponse<T>`** (`success`, `data`, `errors`) para facilitar consumo desde front y documentación en Swagger.
- **Validación**: **FluentValidation** registrada sobre el ensamblado `Application`; errores de modelo → **400** con el mismo envoltorio de error.
- **Errores de dominio**: `KeyNotFoundException` → **404**, `InvalidOperationException` → **409**, `UnauthorizedAccessException` → **401**, otros → **500**, configurado en `ExceptionMiddleware`.
- **Versionado de API**: **Asp.Versioning** con segmento en ruta (`api/v{version}/...`). Versión por defecto **1.0** → rutas como **`/api/v1.0/...`**.
- **Portada de libro**: campos del libro en **`multipart/form-data`** (`CreateBook`, `UpdateBook`), archivo opcional `CoverImage`.
- **Seguridad**: **JWT** para autenticación. Por defecto, todos los endpoints requieren token (filtro global). Excepciones: `Auth/login`, `Auth/refresh` y health checks.
- **Refresh token sin tablas**: rotación y revocación vía **cache distribuida** (`IDistributedCache`): Redis si se configura, si no memoria.
- **Secretos**: no se versionan credenciales; usar **variables de entorno** o **User Secrets** en desarrollo.

Este apartado cubre la “explicación de estructura y decisiones” en el orden de **una a dos páginas** en formato impreso estándar.

---

## Configuración de la cadena de conexión

La aplicación lee **`ConnectionStrings:Default`** (configuración estándar de ASP.NET Core).

### Opción A — Variable de entorno (recomendada para scripts y CI)

En **PowerShell** (Windows):

```powershell
$env:CONNECTIONSTRINGS__DEFAULT="Server=.;Database=technicaltest;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
```

### JWT (SigningKey) — obligatorio para login

En PowerShell:

```powershell
$env:Jwt__SigningKey="CAMBIA_ESTA_KEY_MIN_32_CHARS_1234567890"
```

> Nota: en `appsettings.Development.json` existe una key de ejemplo para desarrollo, pero **recomendado** definirla por variable de entorno.

### Opción B — User Secrets (solo desarrollo, por proyecto Api)

```powershell
cd .\Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Default" "Server=(localdb)\MSSQLLocalDB;Database=technicaltest;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "Jwt:SigningKey" "CAMBIA_ESTA_KEY_MIN_32_CHARS_1234567890"
```

### Opción C — `appsettings.Development.json` (local)

Copiar solo en máquinas de desarrollo y **no** subir secretos al repositorio:

```json
{
  "ConnectionStrings": {
    "Default": "Server=(localdb)\\MSSQLLocalDB;Database=technicaltest;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Si falta la cadena, la aplicación lanzará una excepción clara al registrar **Infrastructure** (`InvalidOperationException` indicando `ConnectionStrings:Default`).

### Archivos estáticos y portadas (`wwwroot`)

Al **arrancar**, la API crea automáticamente `Api/wwwroot` y `Api/wwwroot/uploads/books` si no existen (no hace falta mantener `wwwroot` en el repositorio).

En **`appsettings`**, `FileSettings:UploadsFolder` debe ser solo **`wwwroot`**. El código ya pasa la subruta `uploads/books` al guardar portadas; si configura `wwwroot/uploads/books` ahí, la ruta física queda **duplicada** (`.../uploads/books/uploads/books`).

---

## Quick start (revisor de la prueba)

Desde la **raíz** del repo, ejecutar en este orden:

```powershell
# 1) Configurar conexión y JWT (variables de entorno)
$env:CONNECTIONSTRINGS__DEFAULT="Server=(localdb)\MSSQLLocalDB;Database=technicaltest;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
$env:Jwt__SigningKey="CAMBIA_ESTA_KEY_MIN_32_CHARS_1234567890"

# 2) Aplicar migraciones (crea/actualiza esquema)
dotnet tool install --global dotnet-ef
dotnet ef database update --project .\Infrastructure --startup-project .\Api

# 3) (Opcional) Seed de datos (solo Development)
$env:Seed__Enabled="true"
$env:Seed__Admin__Username="admin"
$env:Seed__Admin__Password="Admin123!"
$env:Seed__Admin__Role="Admin"

# (Opcional) Datos demo mínimos (Country/Gender/1 Author/1 Book/1 Copy)
# Importante: por defecto está desactivado para evitar "autores fantasma".
$env:Seed__DemoData="true"

# 4) Ejecutar API
dotnet run --project .\Api\Api.csproj
```

Luego:
- **Swagger UI**: `https://localhost:7198/swagger/index.html` (ajuste puerto según su perfil)
- **Credenciales demo (si activó Seed)**:
  - **Username**: `admin`
  - **Password**: `Admin123!`

> Si no activa Seed: puede crear usuarios desde el endpoint `POST /api/v1.0/User` (requiere un Admin existente). Por eso se recomienda Seed para revisión.

---

## Cómo ejecutar la API

Desde la raíz del repositorio (el archivo de solución es **`Biblioteca.sln`**):

```powershell
dotnet restore .\Biblioteca.sln
dotnet build .\Biblioteca.sln
dotnet run --project .\Api\Api.csproj
```

URLs típicas según `Api/Properties/launchSettings.json`:

| Perfil | HTTP | HTTPS |
|--------|------|-------|
| **Development** | http://localhost:5088 | https://localhost:7198 |
| **QA** | http://localhost:5188 | https://localhost:7298 |
| **Production** | — | https://localhost:7398 |

Swagger solo está habilitado en entornos **Development** y **QA** (no en Production).

---

## Cliente front (SPA / otro repositorio)

Este repositorio **no incluye** un proyecto de interfaz (Angular, React, Vue, etc.). La verificación funcional directa se hace con **Swagger UI**, **curl**, **Postman** o **Insomnia**.

Si mantiene el front en **otro repo**, recomendaciones mínimas:

1. Definir una **URL base** de la API (p. ej. `https://localhost:7198` en desarrollo).
2. Para HTTPS local con certificado de desarrollo, el navegador debe confiar en el certificado o usar HTTP según política del equipo.
3. Habilitar **CORS** en la API si el front corre en otro origen (puerto distinto); hoy la plantilla no expone una política CORS abierta por defecto — añádala en `Program.cs` si lo necesita.
4. Todas las respuestas de negocio siguen el patrón **`ApiResponse<T>`** (ver más abajo).

---

## Swagger / OpenAPI

### Ruta explícita de Swagger UI

Abra en el navegador (ajuste host/puerto según su ejecución):

```text
/swagger/index.html
```

Ejemplo en desarrollo HTTPS:

```text
https://localhost:7198/swagger/index.html
```

La raíz `/swagger` suele redirigir al índice anterior; la ruta **canónica documentada** es **`/swagger/index.html`**.

### Autenticación en Swagger

Todos los endpoints (excepto `Auth/login`, `Auth/refresh` y health checks) requieren JWT.
Flujo recomendado:

1. Ejecutar `POST /api/v1.0/Auth/login` (con usuario admin).
2. Copiar el `accessToken`.
3. En Swagger: botón **Authorize** → pegar `Bearer {token}`.

### Documentación visible en Swagger

El proyecto genera **comentarios XML** del ensamblado `Api` y los incluye en Swashbuckle (`IncludeXmlComments`). En cada operación verá:

- **Summary / Description** (descripción y notas largas).
- **Parámetros** (query, route, body).
- **Códigos de respuesta** declarados con **`ProducesResponseType`** (200, 201, 400, 404, 409 según endpoint).
- Esquemas de **`ApiResponse<T>`** y DTOs relacionados.

---

## Contrato de respuesta (`ApiResponse<T>` y paginación)

### `ApiResponse<T>` (respuesta generalizada)

```json
{
  "success": true,
  "data": { },
  "errors": []
}
```

| Campo | Descripción |
|-------|-------------|
| `success` | `true` si la operación fue correcta a nivel aplicación. |
| `data` | Carga útil tipada (`T`). En errores controlados puede ir vacío. |
| `errors` | Lista de mensajes (validación, negocio o infraestructura). |

Los errores devueltos por **FluentValidation** o **model binding** siguen este envoltorio (`success: false`, `errors` rellenados).

### `PagedResult<T>` (listados)

```json
{
  "items": [],
  "pageNumber": 1,
  "pageSize": 10,
  "totalRecords": 100,
  "totalPages": 10
}
```

`PaginationRequest` limita `pageSize` (máximo típico **50**).

### Tipos que suele llevar `data` (según endpoint)

Las respuestas exitosas utilizan **`ApiResponse<T>`** donde `T` es uno de estos modelos (nombres de proyecto; en JSON van en **camelCase**):

| Área | Tipo principal | Notas |
|------|----------------|--------|
| Autores | `AuthorResponseDto`, `PagedResult<AuthorResponseDto>` | Alta/edición reciben `AuthorRequestDto`. |
| Libros | `BookResponseDto`, `PagedResult<BookResponseDto>` | Alta/edición usan `multipart`; `coverUrl` en respuesta es URL absoluta. |
| Préstamos | `LoanResponseDto`, `PagedResult<LoanResponseDto>` | Alta con `CreateLoanRequestDto` (JSON). |
| Reportes | `IEnumerable<AuthorBookReportDto>` | GET `Authors-Books-Summary` (incluye `copyCount`: cantidad de ejemplares activos). |
| Reportes | `SummaryReportDto` | GET `Total-Summary` (top autores, sin libros, promedios, conteos). |

Ejemplo de **`LoanResponseDto`** en `data`:

```json
{
  "id": 5,
  "bookId": 2,
  "bookTitle": "Guía .NET",
  "personId": 10,
  "firstName": "María",
  "lastName": "Pérez",
  "loanDate": "2026-04-01T10:00:00",
  "dueDate": "2026-04-22T10:00:00",
  "returnDate": null,
  "status": "Active"
}
```

---

## Catálogo de endpoints

Prefijo común de versión: **`/api/v1.0`** (versión **1.0**).

### Auth

| Método | Ruta | Descripción |
|--------|------|-------------|
| POST | `/api/v1.0/Auth/login` | Login admin: retorna access/refresh tokens. |
| POST | `/api/v1.0/Auth/refresh` | Renueva tokens con refresh (rotación). |
| POST | `/api/v1.0/Auth/logout` | Revoca refresh token (si se envía) y JWT actual por `jti`. Requiere auth. |

### User (solo Admin)

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | `/api/v1.0/User/List` | Lista paginada de usuarios. Query: `pageNumber`, `pageSize`, `search`. |
| GET | `/api/v1.0/User/{id}` | Usuario por id. |
| POST | `/api/v1.0/User` | Crea usuario (password se guarda como hash). |
| PUT | `/api/v1.0/User/{id}` | Actualiza usuario (incluye reset password). |
| DELETE | `/api/v1.0/User/{id}` | Desactiva (soft delete). |

### Author

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | `/api/v1.0/Author/List` | Lista paginada de autores. Query: `pageNumber`, `pageSize`, `searchTerm` (opcional). |
| GET | `/api/v1.0/Author/{id}` | Autor por id (incluye `countryId` para edición en frontend). |
| POST | `/api/v1.0/Author` | Crea autor. Body JSON `AuthorRequestDto`. **201** + `Location`. |
| PUT | `/api/v1.0/Author/{id}` | Actualiza autor. Body JSON `AuthorRequestDto`. |
| DELETE | `/api/v1.0/Author/{id}` | Borrado lógico si no tiene libros. |

### Country (lookups)

> Pensado para consumo de frontend (combos) y para no “adivinar” IDs al crear/editar autores.

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | `/api/v1.0/Country/List` | Lista completa de países activos (`id`, `code`, `name`). |
| GET | `/api/v1.0/Country/{id}` | País por id. |

### Gender (lookups)

> Igual que países: el formulario `multipart` de libro envía **`GenderId`** (int) tomado del **`id`** de este listado.

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | `/api/v1.0/Gender/List` | Lista completa de géneros activos (`id`, `name`). |
| GET | `/api/v1.0/Gender/{id}` | Género por id. |

### Book

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | `/api/v1.0/Book/List` | Lista paginada. Query: `pageNumber`, `pageSize`, `authorId`, `searchTerm`. Cada ítem incluye `copyNumber` y `copyCode` (primer ejemplar activo del libro; pueden venir null si no hay copias activas). |
| GET | `/api/v1.0/Book/{id}` | **Detalle** (`BookDetailResponseDto`): título, género, **`genderId`**, **`numberOfPages`**, **`publishedDate`**, **`coverUrl`** (absoluta si hay portada), autor, y **`copies`** (ejemplares activos: `id`, `bookId`, `copyNumber`, `copyCode`). |
| POST | `/api/v1.0/Book` | Crea libro. **`multipart/form-data`** (ver sección dedicada). **201**. Al crear, el backend garantiza **al menos un ejemplar** (correlativo 1) si no se envían otros. |
| POST | `/api/v1.0/Book/{id}/Copies` | Agrega un ejemplar al libro. Body JSON `AddBookCopyRequestDto`: `copyCode` opcional (único por libro, ej. BC-0001). **201**. |
| PUT | `/api/v1.0/Book/{id}/Copies/{copyId}` | Actualiza el código del ejemplar. Body JSON `UpdateBookCopyRequestDto` (`copyCode`, opcional; vacío/null quita el código). **200** → `BookCopyResponseDto`. **409** si el código está duplicado. |
| DELETE | `/api/v1.0/Book/{id}/Copies/{copyId}` | Baja lógica del ejemplar. **409** si es el único activo del libro o tiene préstamo sin devolver. |
| PUT | `/api/v1.0/Book/{id}` | Actualiza libro. **`multipart/form-data`**. |
| DELETE | `/api/v1.0/Book/{id}` | Elimina libro y portada en disco si existía. |

### Loan

| Método | Ruta | Descripción |
|--------|------|-------------|
| POST | `/api/v1.0/Loan` | Crea préstamo. Body JSON: `bookId`, **`personId`** (persona registrada en `POST /Person`), `loanDate`, `dueDate`. Respuesta **200** (`ApiResponse<LoanResponseDto>`). **404** libro/persona inexistente o persona inactiva. |
| GET | `/api/v1.0/Loan/List` | Lista paginada. Query: `pageNumber`, `pageSize`, `status`, `bookId`, `searchTerm` (opcional). Cada ítem incluye datos del ejemplar: `bookCopyId`, `copyNumber`, `copyCode` (si el préstamo tiene copia asignada). |
| PUT | `/api/v1.0/Loan/{id}/return` | **Devolución** (sin cuerpo). **`id` = Id del préstamo**, no del libro. |

### Person

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | `/api/v1.0/Person/List` | Lista paginada. Query: `pageNumber`, `pageSize`, `searchTerm` (opcional; busca en nombre, apellido, email, teléfono, dirección). |
| GET | `/api/v1.0/Person/{id}` | Persona por id (`PersonResponseDto`: incluye `address`). |
| POST | `/api/v1.0/Person` | Crea persona. Body `CreatePersonRequestDto`. **409** si el email ya está en uso (otra persona activa). |
| PUT | `/api/v1.0/Person/{id}` | Actualiza datos. Body `UpdatePersonRequestDto`. **409** si el email pertenece a otra persona. |
| DELETE | `/api/v1.0/Person/{id}` | Baja lógica. **409** si tiene préstamos activos (sin devolver). |

### Report

| Método | Ruta | Descripción |
|--------|------|-------------|
| GET | `/api/v1.0/Report/Authors-Books-Summary` | Agregados por autor (SQL/Dapper): `bookCount`, `copyCount`, `totalPages`, `avgPages`. |
| GET | `/api/v1.0/Report/Total-Summary` | Panel de métricas (top autores, sin libros, promedios, etc.). |

### Códigos HTTP más frecuentes

| Código | Cuándo |
|--------|--------|
| **200** | OK (consultas, actualizaciones, mensajes en `data`). |
| **201** | Recurso creado (`POST` Author/Book con `CreatedAtAction`). |
| **400** | Validación / modelo inválido. |
| **401** | No autenticado o credenciales inválidas (login). |
| **403** | Autenticado pero sin rol/permiso (p. ej. UserController requiere Admin). |
| **404** | Recurso no encontrado o lista vacía según reglas del endpoint. |
| **409** | Conflicto de negocio (`InvalidOperationException`, p. ej. préstamo activo duplicado). |
| **500** | Error no previsto. |

---

## Endpoint: alta/edición de libro con portada (`multipart/form-data`)

Los endpoints **`POST /api/v1.0/Book`** y **`PUT /api/v1.0/Book/{id}`** declaran **`Consumes: multipart/form-data`**.

### Campos del formulario

| Campo | Tipo | Obligatoriedad |
|-------|------|----------------|
| `Title` | string | Sí (validación también en servidor). |
| `NumberOfPages` | int (> 0) | Sí. |
| `PublishedDate` | datetime | Sí. No puede ser **posterior a la fecha/hora actual** (UTC). |
| `GenderId` | int (lookup) | Sí. Obtener ids con **`GET /Gender/List`**. |
| `AuthorId` | int | Sí. |
| `CoverImage` | archivo (imagen) | No. Si se omite en **PUT**, se mantiene la imagen anterior. |

### Ejemplo mínimo (`curl`)

```bash
curl -X POST "https://localhost:7198/api/v1.0/Book" ^
  -H "accept: application/json" ^
  -F "Title=Guía .NET" ^
  -F "NumberOfPages=320" ^
  -F "PublishedDate=2024-06-01T00:00:00" ^
  -F "GenderId=1" ^
  -F "AuthorId=1" ^
  -F "CoverImage=@C:\temp\portada.png"
```

---

## Ajuste importante: Author usa `CountryId` (no texto)

Para registrar/actualizar un autor, el body `AuthorRequestDto` ahora recibe **`countryId`** (int) en lugar de `country` (string).

Flujo recomendado para frontend:

1. Consumir **`GET /api/v1.0/Country/List`**.
2. Renderizar un combo con `name` (o `code`) y usar `id` como valor.
3. Enviar `countryId` al crear/editar autor.

Para **libros**, consuma **`GET /api/v1.0/Gender/List`** y envíe en el formulario **`GenderId`** = **`id`** del ítem elegido (alta y edición `multipart`).

Ejemplo mínimo (JSON):

```json
{
  "name": "Gabriel",
  "lastName": "García",
  "email": "gabriel@example.com",
  "birthDate": "1927-03-06T00:00:00",
  "countryId": 1,
  "biography": "..."
}
```

En **Swagger UI**, expanda el endpoint → **Try it out** → use el control de archivos para `CoverImage` y rellene el resto de campos como formulario.

---

## Endpoint: devolución de préstamo

| Elemento | Valor |
|----------|--------|
| **Método** | `PUT` |
| **Ruta** | `/api/v1.0/Loan/{id}/return` |
| **Cuerpo** | Ninguno |
| **Significado de `{id}`** | Identificador del **registro de préstamo** (`Loan.Id` en base de datos), **no** el id del libro. |

### Ejemplo (`curl`)

```bash
curl -X PUT "https://localhost:7198/api/v1.0/Loan/5/return" -k
```

Respuesta típica **200**: `ApiResponse<string>` con mensaje de confirmación en `data`.

Errores habituales: **404** (préstamo inexistente), **409** (ya estaba devuelto).

---

## Base de datos: migraciones con EF Core

Las migraciones viven en **`Infrastructure/Migrations`**. El proyecto de arranque para diseño es **`Api`**.

### Migración adicional (requisito de la prueba)

Se implementó la **Opción C**:
- `Author.Email` (`string?`)
- Índice único filtrado (`Email IS NOT NULL`) **`UX_Author_Email`**
- Validación de formato de email (DataAnnotations + FluentValidation)

### Herramienta `dotnet-ef`

```powershell
dotnet tool install --global dotnet-ef
```

(Actualice con `dotnet tool update --global dotnet-ef` si ya la tiene.)

### Flujo que puede usar desde `Api/` (como en su ejemplo)

Ejecutando la consola con el directorio actual en `Api`:

```powershell
# Opcional: eliminar la base existente (¡datos perdidos!)
dotnet ef database drop --project ..\Infrastructure --startup-project .

# Aplicar al servidor configurado en ConnectionStrings:Default
dotnet ef database update --project ..\Infrastructure --startup-project .
```

### Reset total de migraciones (recomendado para esta prueba)

Si venías de una base de datos pre-existente (entregada por terceros) y **borraste el historial de migraciones**, es normal ver errores del tipo:

- “no encontró la tabla `Countries`”, etc.

Esto pasa cuando **no existe una migración inicial** que cree el esquema completo y solo quedan migraciones “parciales”.

La forma más **limpia y verificable** para el evaluador (Opción 1) es:

1) **Eliminar la BD existente** (si aplica):

```powershell
cd .\Api
dotnet ef database drop --project ..\Infrastructure --startup-project .
```

2) **Borrar migraciones existentes** (archivos) para rehacer una migración inicial consistente con el modelo actual:

```text
Infrastructure/Migrations/*.cs
Infrastructure/Migrations/*Designer.cs
Infrastructure/Migrations/*ModelSnapshot.cs
```

> Nota: en este repo el snapshot se llama `AppDbContextModelSnapshot.cs`.

3) **Crear una nueva migración inicial** desde el estado actual del modelo y aplicarla:

```powershell
cd .\Api
dotnet ef migrations add InicialDB --project ..\Infrastructure --startup-project .
dotnet ef database update --project ..\Infrastructure --startup-project .
```

Con esto EF Core crea el esquema completo (incluyendo `Countries`, `Genders`, `Persons`, `Users`, `Books`, `Loan`, etc.) en un flujo único y reproducible.

Desde la **raíz** del repo (equivalente):

```powershell
dotnet ef database update --project .\Infrastructure\Infrastructure.csproj --startup-project .\Api\Api.csproj
```

Asegúrese de tener la **cadena de conexión** configurada antes de `update`.

---

## Seed de datos (Admin vs DemoData)

Para facilitar la revisión, existe un seed **opcional** (solo en Development) que:
- aplica migraciones
- crea un usuario admin
- **opcionalmente** crea datos demo mínimos (Country/Gender/1 Author/1 Book/1 Copy)

Activación recomendada (PowerShell):

```powershell
$env:Seed__Enabled="true"
$env:Seed__DemoData="false"
$env:Seed__Admin__Username="admin"
$env:Seed__Admin__Password="Admin123!"
$env:Seed__Admin__Role="Admin"
dotnet run --project .\Api\Api.csproj
```

Archivo: `Api/Extensions/SeedExtensions.cs`

---

## Health checks (liveness/readiness)

| Endpoint | Uso |
|----------|-----|
| `GET /health/live` | Liveness (proceso vivo, sin dependencias). |
| `GET /health/ready` | Readiness (DB + cache). |

Estos endpoints están marcados como **públicos** (AllowAnonymous).

---

## Autenticación (JWT) y usuarios admin

- **JWT** requerido por defecto en toda la API (filtro global).
- **Cache/Redis**:
  - Si `Redis:ConnectionString` está vacío → cache en memoria
  - Si se configura → se usa Redis
- **Logout**:
  - revoca refresh token (si se envía)
  - revoca el JWT actual por `jti` hasta expiración

---

## CI (GitHub Actions) y Docker

### CI (GitHub Actions)

Workflow: `.github/workflows/ci.yml`
- restore → build Release → test

### Docker

`Dockerfile` en la raíz (expone `8080`).

Build & run:

```bash
docker build -t biblioteca-api .
docker run -p 8080:8080 \
  -e "ConnectionStrings__Default=Server=...;" \
  -e "Jwt__SigningKey=CAMBIA_ESTA_KEY_MIN_32_CHARS_1234567890" \
  biblioteca-api
```

---

## Pruebas y cobertura de código

### Ejecutar tests

Desde la raíz (proyecto de pruebas en `Test/Test.csproj`):

```powershell
dotnet test .\Test\Test.csproj
```

Cobertura con el colector de **Coverlet** (genera `coverage.cobertura.xml` bajo la carpeta de resultados):

```powershell
dotnet test --collect:"XPlat Code Coverage"
```

Opcionalmente use el archivo de exclusiones del repo:

```powershell
dotnet test .\Test\Test.csproj --settings .\Test\coverlet.runsettings --collect:"XPlat Code Coverage"
```

### Informe HTML con ReportGenerator

Instalación global (una vez):

```powershell
dotnet tool install -g dotnet-reportgenerator-globaltool
```

Generación del informe (ajuste la ruta de entrada si los `coverage.cobertura.xml` están en subcarpetas de `TestResults`):

```powershell
reportgenerator -reports:".\**\coverage.cobertura.xml" -targetdir:".\Test\CoberturaReporte" -reporttypes:Html
```

Abra `Test/CoberturaReporte/index.html` en el navegador.

---

## Licencia / uso

Proyecto de **prueba técnica**; adapte licencia y despliegue según su organización.
