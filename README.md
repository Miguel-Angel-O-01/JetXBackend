# JetX Backend & Geospatial Command Center

[![CI/CD - .NET 10 Build, Docker & Render Deploy](https://github.com/Miguel-Angel-O-01/JetXBackend/actions/workflows/ci-cd.yml/badge.svg?branch=master)](https://github.com/Miguel-Angel-O-01/JetXBackend/actions/workflows/ci-cd.yml)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Architecture](https://img.shields.io/badge/Architecture-Clean%20Architecture-0F172A)
![Database](https://img.shields.io/badge/PostgreSQL-PostGIS-336791?logo=postgresql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Multi--Stage-2496ED?logo=docker&logoColor=white)

Plataforma empresarial de aviación ejecutiva bajo demanda, telemetría geoespacial en tiempo real y centro de despacho táctico construida sobre **.NET 10**, **Clean Architecture**, **Supabase PostGIS** y **CesiumJS**.

---

## Arquitectura del Sistema

La solución (`JetX.slnx`) está desacoplada en 5 capas bajo los principios de **Clean Architecture**, garantizando aislamiento entre reglas de negocio, persistencia geoespacial e interfaces de usuario y API:

| Proyecto | Responsabilidad |
| :--- | :--- |
| **`JetX.Domain`** | Entidades core (`Jet`, `Airway`, `Waypoint`), reglas de dominio y modelos espaciales. |
| **`JetX.Application`** | Casos de uso, DTOs de telemetría, contratos de repositorio y lógica de despacho. |
| **`JetX.Infrastructure`** | Integración con PostgreSQL / PostGIS (Supabase), repositorios espaciales y servicios externos de tráfico aéreo (OpenSky / ADS-B). |
| **`JetX.BackOffice`** | Centro de Mando Geoespacial en **Blazor Server** con motor 3D **CesiumJS**, iluminación solar fotométrica UTC y HUD táctico de vuelo en tiempo real. |
| **`JetX.WebAPI`** | Endpoints RESTful de alto rendimiento para clientes móviles y consumo externo. |

---

## Stack Tecnológico

* **Core & Runtime:** C# / .NET 10 (`JetX.slnx`), ASP.NET Core Web API & Blazor Server.
* **Base de Datos & GIS:** PostgreSQL con extensión espacial **PostGIS** alojada en Supabase.
* **Visualización Geoespacial 3D:** CesiumJS Engine con renderizado de aeronaves GLB (`falcon_8x.glb`), estelas vectoriales y HUD de telemetría (`SPD`, `HDG`, `ALT`, `LAT/LON`).
* **Contenerización:** `Dockerfile` multietapa optimizado para despliegue en nube (`linux/amd64`).
* **CI/CD & Cloud:** GitHub Actions + Render Web Services con despliegue automatizado vía Deploy Hook cifrado.

---

## Seguridad y Gestión de Secretos

* **Cero credenciales en el repositorio:** Todas las claves de conexión (Supabase, APIs externas y webhooks) se gestionan mediante `dotnet user-secrets` en desarrollo local y variables de entorno inyectadas en tiempo de ejecución en Render.
* **Despliegue protegido:** La rama `master` exige validación previa de compilación en modo `Release` y verificación de construcción de imagen Docker antes de activar el despliegue a producción.

---

## Ejecución Local

### Prerrequisitos
* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* [Docker Desktop](https://www.docker.com/products/docker-desktop/) (opcional, para validar el contenedor)

### Pasos
1. Clonar el repositorio:
   ```bash
   git clone [https://github.com/Miguel-Angel-O-01/JetXBackend.git](https://github.com/Miguel-Angel-O-01/JetXBackend.git)
   cd JetXBackend