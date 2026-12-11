# Plan de instalación · Pétalo Verde

## 1. Objetivo y alcance

Instalar el sistema en un equipo de la floristería, con datos reales y acceso para el personal y los dos repartidores (carro y motocicleta).

Incluye la aplicación, la base de datos, las cuentas, la carga inicial, el respaldo y la reversa. No incluye integración con CRM, comercio electrónico, GPS ni sensores.

## 2. Requisitos

| Elemento | Requisito |
|---|---|
| Equipo servidor | Windows 10/11 de 64 bits. Recomendado: 4 GB de RAM libres y 10 GB de disco |
| Software | Docker Desktop con contenedores Linux y Docker Compose |
| Red | Internet para construir las imágenes y para ver los mapas |
| Acceso de repartidores | Un dominio o nombre con certificado HTTPS y un proxy inverso |
| Código | Copia completa de la carpeta del proyecto (verificar que sea la última versión) |
| Datos | Coordenadas de la bodega, catálogo, existencias y clientes |

## 3. Fases y responsables

Las duraciones son una propuesta; ajustarlas al calendario del proyecto.

| # | Fase | Responsable | Duración | Entregable |
|---|---|---|---|---|
| 1 | Preparar equipo, dominio y datos | Soporte técnico y administración | 1 día | Requisitos cumplidos |
| 2 | Instalar y configurar | Soporte técnico | 0,5 día | Sistema funcionando en el equipo |
| 3 | Publicar con HTTPS | Soporte técnico | 0,5 día | Acceso desde los teléfonos |
| 4 | Cargar datos iniciales | Bodega y ventas | 1 a 2 días | Catálogo, lotes y clientes registrados |
| 5 | Capacitar | Responsable del proyecto | 0,5 día | Personal y repartidores capacitados |
| 6 | Piloto acompañado | Todos | 1 semana | Acta de aceptación |

## 4. Instalación

Los comandos son para PowerShell, desde la carpeta del proyecto.

### 4.1 Configuración

Crear el archivo `.env` (no se guarda en Git). Reemplazar todos los valores entre `<>`.

```ini
COMPOSE_PROJECT_NAME=petalo
COMPOSE_FILE=compose.yaml;compose.produccion.yaml

CONTRASENA_BD=<contraseña larga, solo letras y números>
PERSONAL_CORREO=<correo del personal>
PERSONAL_CONTRASENA=<12 caracteres o más>
REPARTIDOR_CARRO_CORREO=<correo>
REPARTIDOR_CARRO_CONTRASENA=<12 caracteres o más>
REPARTIDOR_MOTO_CORREO=<correo>
REPARTIDOR_MOTO_CONTRASENA=<12 caracteres o más>

DATOS_DEMOSTRACION=false
BODEGA_NOMBRE=<nombre>
BODEGA_LATITUD=<por ejemplo 9.864>
BODEGA_LONGITUD=<por ejemplo -83.921>
```

Crear `compose.produccion.yaml`, para que la sesión solo viaje por HTTPS y el sistema arranque solo:

```yaml
services:
  postgres:
    restart: unless-stopped
  aplicacion:
    restart: unless-stopped
    environment:
      Personal__CookieSegura: "true"
```

Dos cuidados:

- `CONTRASENA_BD` se fija la primera vez que se crea la base. Cambiarla después en `.env` no la cambia en PostgreSQL.
- `DATOS_DEMOSTRACION=false` debe estar desde el primer arranque. Ponerlo después no borra los datos ficticios ya cargados.

### 4.2 Arranque

```powershell
docker compose up --build -d
docker compose ps
docker compose logs aplicacion
```

Resultado esperado: `postgres` en estado `healthy`, `aplicacion` en ejecución y ningún error en el registro. Las tablas se crean solas.

En Docker Desktop, activar el inicio automático al encender el equipo.

### 4.3 Publicación con HTTPS

La aplicación solo escucha en `127.0.0.1:8080`; así como está, ningún teléfono puede entrar. Instalar un proxy inverso con certificado en el mismo equipo que reenvíe a esa dirección. Ejemplo con [Caddy](https://caddyserver.com/), cuando el dominio ya apunta al equipo y los puertos 80 y 443 están abiertos:

```powershell
caddy reverse-proxy --from petalo.ejemplo.com --to 127.0.0.1:8080
```

Ese comando es para la prueba; para operar, dejar Caddy instalado como servicio. No publicar el puerto 8080 ni el de PostgreSQL.

### 4.4 Datos iniciales

Desde la cuenta del personal, en este orden:

1. Productos, con precio, costo y stock mínimo.
2. Lotes con las existencias contadas ese día.
3. Clientes.
4. Pedidos pendientes, con dirección y ubicación en el mapa.

Los pronósticos necesitan semanas de ventas registradas; al inicio aparecerá historial insuficiente.

## 5. Verificación y aceptación

| Prueba | Resultado esperado | ✓ |
|---|---|---|
| Entrar como personal por la dirección HTTPS | Se muestran las ocho pantallas | ☐ |
| Entrar como cada repartidor desde su teléfono | Cada uno ve solo su ruta | ☐ |
| Registrar un pedido con envío y prepararlo | Aparece en la ruta de un repartidor | ☐ |
| Iniciar y marcar como entregado | Queda en la ruta con estado entregado | ☐ |
| Despachar un Express y confirmar regreso | El vehículo queda libre | ☐ |
| Abrir Reportes | Muestra ventas, reparto y merma | ☐ |
| Reiniciar el equipo | El sistema arranca y conserva los datos | ☐ |
| Crear y restaurar un respaldo | Se recuperan los datos | ☐ |

No ejecutar `pruebas/prueba_integral.mjs` sobre la base real: crea registros ficticios.

## 6. Respaldo y restauración

Respaldo diario, al cierre. Guardar una copia fuera del equipo.

```powershell
New-Item -ItemType Directory -Force C:\respaldos
docker compose exec -T postgres pg_dump -U petalo -d petalo -Fc -f /tmp/petalo.dump
docker compose cp postgres:/tmp/petalo.dump "C:\respaldos\petalo-$(Get-Date -Format yyyy-MM-dd).dump"
```

Restauración. **Reemplaza toda la base actual:** respaldar antes.

```powershell
docker compose stop aplicacion
docker compose cp C:\respaldos\petalo-AAAA-MM-DD.dump postgres:/tmp/restaurar.dump
docker compose exec -T postgres dropdb -U petalo petalo
docker compose exec -T postgres createdb -U petalo petalo
docker compose exec -T postgres pg_restore -U petalo -d petalo /tmp/restaurar.dump
docker compose start aplicacion
```

## 7. Actualización y reversa

1. Hacer un respaldo.
2. Guardar una copia de la carpeta de la versión actual, con su `.env`.
3. Copiar la versión nueva y ejecutar `docker compose up --build -d`.
4. Repetir las pruebas de la sección 5.

Si falla: volver a la carpeta anterior, restaurar el respaldo (sección 6) y ejecutar `docker compose up --build -d`.

Nunca ejecutar `docker compose down -v` en producción: borra la base de datos.

## 8. Riesgos

| Riesgo | Mitigación |
|---|---|
| El equipo se apaga o se daña | Respaldo diario fuera del equipo y un equipo alterno con Docker |
| Sin Internet | Los repartidores no pueden entrar desde la calle; llevar la lista del día |
| Contraseñas de demostración en producción | Verificar `.env` antes del primer arranque |
| Muchos ingresos a la vez detrás del proxy | El límite es de 12 intentos por minuto para todos; esperar un minuto |
| Consumo de combustible supuesto (12 y 40 km/L) | Medir el consumo real antes de presentar ahorros |
