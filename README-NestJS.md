# GravityFlip API — NestJS

API secundaria del juego GravityFlip. Es de **solo lectura** y se conecta a la réplica PostgreSQL.

## Tecnologías

- **NestJS** (framework de Node.js)
- **TypeScript**
- **PostgreSQL 16** (réplica de solo lectura)
- **pg** (driver de PostgreSQL para Node.js)

## Propósito

Esta API demuestra:
- Que las bases de datos son **independientes del lenguaje** (funcionan con cualquier API)
- Separación de responsabilidades: una API para escrituras (.NET) y otra para lecturas (NestJS)
- Uso de la réplica PostgreSQL desde un cliente externo

## Requisitos

- [Node.js 18+](https://nodejs.org/)
- La API .NET corriendo (porque es la que levanta los contenedores Docker)

## Cómo correr

> **Importante:** Antes de iniciar esta API, asegúrate de que la API .NET esté corriendo. Esa API levanta los contenedores Docker que esta API necesita.

1. Entra a la carpeta:
```bash
cd gravityflip-nestjs
```

2. Instala las dependencias:
```bash
npm install
```

3. Inicia el servidor:
```bash
npm run start
```

La API arranca en `http://localhost:3000`.

## Endpoints

### `GET /api/resultado/tabla` — Top 10

URL completa: `http://localhost:3000/api/resultado/tabla`

Devuelve los 10 mejores puntajes ordenados de mayor a menor.

Respuesta de ejemplo:
```json
[
  {
    "posicion": 1,
    "nombre": "Kevin",
    "puntaje": 50000,
    "muertes": 0,
    "tiempo": "01:40",
    "fecha": "06/05/2026"
  }
]
```

### `GET /api/resultado/estadisticas` — Estadísticas globales

URL completa: `http://localhost:3000/api/resultado/estadisticas`

Devuelve estadísticas resumidas de todos los jugadores.

Respuesta de ejemplo:
```json
{
  "totalJugadores": 5,
  "mejorPuntaje": 50000,
  "promedioPuntaje": 44800,
  "totalMuertes": 2,
  "fuente": "PostgreSQL (replica de solo lectura)"
}
```

## Detener el servidor

`Ctrl + C` en la terminal donde está corriendo.