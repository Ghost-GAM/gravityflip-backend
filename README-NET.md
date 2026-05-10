# GravityFlip API — .NET 8

API principal del juego GravityFlip. Maneja autenticación, escrituras y consultas en tiempo real.

## Tecnologías

- **.NET 8** con C#
- **SQL Server 2022** (base de datos primaria — escrituras)
- **PostgreSQL 16** (base de datos réplica — solo lectura)
- **Docker Compose** para los contenedores
- **JWT** para autenticación
- **WebSockets** para comunicación en tiempo real

## Arquitectura

Arquitectura hexagonal (puertos y adaptadores):

```
Gravityflip.Api.sln
├── Gravityflip.Api              ← entry point (Program.cs)
├── Gravityflip.Api.Dominio      ← entidades del negocio
├── Gravityflip.Api.Puertos      ← interfaces (contratos)
├── Gravityflip.Api.Aplicacion   ← casos de uso
├── Gravityflip.Api.Infraestructura ← implementaciones (SQL, Postgres)
└── Gravityflip.Api.Adaptadores  ← controllers HTTP / WebSocket
```

## Replicación de Base de Datos

- **SQL Server (puerto 1433)** → INSERT, UPDATE, DELETE
- **PostgreSQL (puerto 5432)** → solo SELECT
- Un servicio CRON sincroniza ambas bases cada **6 segundos**

## Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)

## Cómo correr

1. Abre **Docker Desktop**
2. Entra a la carpeta del proyecto:
```bash
cd gravityflip.api
```

3. Compila y ejecuta:
```bash
dotnet build
dotnet run --project Gravityflip.Api/Gravityflip.Api.csproj
```

El servidor automáticamente:
- Levanta los contenedores Docker (SQL Server + PostgreSQL)
- Crea la base de datos `GravityflipDB`
- Crea la tabla `ResultadosPartida`
- Inicia el CRON de sincronización cada 6 segundos
- Arranca la API en `http://localhost:5044`

## Endpoints

### `POST /api/auth/login` — Login / Registro

URL completa: `http://localhost:5044/api/auth/login`

Body:
```json
{
  "nombreJugador": "Kevin",
  "password": "1234"
}
```

Respuesta:
```json
{
  "mensaje": "Usuario nuevo registrado. Guarda este token para tus partidas.",
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "tipo": "Bearer"
}
```

### `POST /api/resultado/guardar` — Guardar puntaje (requiere JWT)

URL completa: `http://localhost:5044/api/resultado/guardar`

Headers:
```
Authorization: Bearer <token>
```

Body:
```json
{
  "nombreJugador": "Kevin",
  "password": "1234",
  "tiempoSegundos": 150,
  "muertes": 2
}
```

### `GET /api/resultado/tabla` — Top 10 (público)

URL completa: `http://localhost:5044/api/resultado/tabla`

Sin autenticación. Lee directamente de PostgreSQL (réplica).

## Seguridad

El proyecto protege contra varias vulnerabilidades:

| Vulnerabilidad | Protección |
|---|---|
| **XSS / SQL Injection** | Validación estricta con regex y filtro de patrones peligrosos |
| **Suplantación de credenciales** | Contraseñas hasheadas con SHA256 |
| **Consultas sin autorización** | JWT obligatorio para escrituras |

## Pruebas de Replicación

1. **Happy Path** — Todo funciona normal
2. **Réplica detenida** — `docker stop gravityflip_db_replica` → escrituras OK, lecturas fallan
3. **Primario detenido** — `docker stop gravityflip_db` → lecturas OK con datos antiguos, escrituras fallan
4. **Segundo plano** — El CRON corre cada 6 segundos sin importar si hay peticiones

## Detener todo

```bash
cd Docker
docker-compose down
```

Para borrar también los datos:
```bash
docker-compose down -v
```