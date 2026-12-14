# Pétalo Verde · Instalación

Sistema de operación para una floristería: pedidos, inventario, entregas, pronósticos y reportes. Esta guía lo deja funcionando en tu equipo con datos de demostración.

| Documento | Contenido |
|---|---|
| [Manual de instalación](Documentaci%C3%B3n/Manual-Instalaci%C3%B3n.pdf) | Instalación paso a paso, de demostración o con datos reales |
| [Plan de instalación en producción](INSTALACION.md) | Datos reales, HTTPS, respaldos y reversa |
| [Manual de usuario](Documentaci%C3%B3n/Manual-Usuario.pdf) | Uso de las pantallas |
| [Documentación del código](Documentaci%C3%B3n/Documentaci%C3%B3n-C%C3%B3digo.pdf) | Arquitectura, cálculos, base de datos, API y pruebas |

## 1. Requisitos

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) iniciado y en modo de contenedores Linux, con Docker Compose 2.23.1 o posterior.
- Internet para descargar las imágenes la primera vez y para ver los mapas.
- El puerto 8080 libre. Si está ocupado, se puede [usar otro](#4-configuración-opcional).
- Git, o una copia completa de la carpeta del proyecto.

No hace falta instalar .NET, Node ni PostgreSQL: todo se construye y corre en contenedores.

## 2. Instalar

```sh
git clone https://github.com/DayNorth/AdmProyectos-Final.git
cd AdmProyectos-Final
docker compose up --build -d
```

La primera vez puede tardar varios minutos. Las tablas y los datos de demostración se crean solos.

Para comprobar el estado:

```sh
docker compose ps
```

`postgres` debe aparecer como `healthy` y `aplicacion` como `Up`.

## 3. Entrar

Abrir <http://localhost:8080> e ingresar con una de estas cuentas:

| Cuenta | Correo | Contraseña |
|---|---|---|
| Personal | `personal@petaloverde.test` | `PetaloDemo-2026!` |
| Repartidor en carro | `repartidor.carro@petaloverde.test` | `PetaloReparto-2026!` |
| Repartidor en motocicleta | `repartidor.motocicleta@petaloverde.test` | `PetaloReparto-2026!` |

Estas contraseñas son públicas: sirven solo para la demostración. La aplicación solo se abre desde el mismo equipo; para usarla desde teléfonos o con datos reales, seguí el [plan de producción](INSTALACION.md).

## 4. Configuración opcional

Para cambiar algún valor, creá un archivo `.env` junto a `compose.yaml` solo con las variables que necesités. Por ejemplo, para usar otro puerto:

```ini
PUERTO_APP=8090
```

Aplicá los cambios con `docker compose up -d`.

| Variable | Valor inicial | Uso |
|---|---|---|
| `PUERTO_APP` | `8080` | Puerto de la aplicación |
| `PERSONAL_CORREO`, `PERSONAL_CONTRASENA` | Ver sección 3 | Cuenta del personal |
| `REPARTIDOR_CARRO_CORREO`, `REPARTIDOR_CARRO_CONTRASENA` | Ver sección 3 | Cuenta del carro |
| `REPARTIDOR_MOTO_CORREO`, `REPARTIDOR_MOTO_CONTRASENA` | Ver sección 3 | Cuenta de la motocicleta |
| `CONTRASENA_BD` | `petalo-local-db` | Contraseña de PostgreSQL |
| `DATOS_DEMOSTRACION` | `true` | Carga los datos ficticios |
| `BODEGA_NOMBRE`, `BODEGA_LATITUD`, `BODEGA_LONGITUD` | Bodega de demostración en Cartago | Punto de salida de las rutas |

- Las contraseñas de las cuentas requieren 12 caracteres o más. Una contraseña de repartidor vacía desactiva esa cuenta.
- `CONTRASENA_BD` y `DATOS_DEMOSTRACION` se definen antes del primer arranque. Después, cambiar la primera en `.env` no la cambia en PostgreSQL, y desactivar la segunda no borra los datos ficticios ya cargados.
- Con `DATOS_DEMOSTRACION=false` hay que indicar la latitud y la longitud de la bodega, con punto decimal (por ejemplo, `9.864`).

## 5. Ver la base de datos con pgAdmin (opcional)

```sh
docker compose --profile pgadmin up -d pgadmin
```

1. Abrir <http://localhost:5050>. El primer arranque puede tardar cerca de un minuto.
2. Ingresar con `pgadmin@example.com` y `PetaloPgadmin-2026!`.
3. Abrir el servidor **Pétalo Verde** y escribir la contraseña de la base: `petalo-local-db`, o el valor de `CONTRASENA_BD`.

El acceso se cambia con `PGADMIN_CORREO` y `PGADMIN_CONTRASENA` antes del primer arranque, y el puerto con `PUERTO_PGADMIN`. Para que pgAdmin arranque siempre con la aplicación, agregá `COMPOSE_PROFILES=pgadmin` a `.env`.

## 6. Detener, actualizar y desinstalar

| Acción | Comando |
|---|---|
| Detener, conservando los datos | `docker compose --profile pgadmin stop` |
| Volver a iniciar | `docker compose up -d` |
| Actualizar a la última versión | `git pull` y luego `docker compose up --build -d` |
| Quitar los contenedores, conservando los datos | `docker compose --profile pgadmin down` |

> **Cuidado:** el siguiente comando borra de forma permanente la base de datos, las sesiones y la configuración de pgAdmin. Sirve para desinstalar o para empezar con una demostración limpia. No usarlo con datos reales.

```sh
docker compose --profile pgadmin down -v
```

## 7. Problemas frecuentes

| Problema | Solución |
|---|---|
| No se puede conectar con Docker | Abrir Docker Desktop y esperar a que termine de iniciar |
| `port is already allocated`, o en el puerto 8080 se abre otra aplicación | Definir otro `PUERTO_APP` en `.env` y ejecutar `docker compose up -d` |
| `aplicacion` se detiene al arrancar | Revisar `docker compose logs aplicacion`. Suele ser una contraseña de menos de 12 caracteres o un correo repetido entre cuentas |
| Error de contraseña de PostgreSQL en el registro | `CONTRASENA_BD` cambió después de crear la base: volver a poner el valor original |
| «Demasiados intentos» al ingresar | Esperar un minuto: se permiten 12 intentos por minuto |
| pgAdmin falla con `network … not found` | `docker compose --profile pgadmin up -d --force-recreate pgadmin` |
| La base aparece vacía tras actualizar desde una versión con nombres en inglés | Esa versión usaba otros volúmenes (`final_petalo-db` y `final_petalo-session`) y otras variables de `.env`; sus datos no se migran |
