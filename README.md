# Pétalo Verde

Piloto de operación de una floristería. Implementa las ocho pantallas y el recorrido descrito en [Plan-Persona-3.md](Plan-Persona-3.md).

## Arranque

Con Docker Desktop iniciado y configurado para contenedores Linux, ejecutar desde esta carpeta:

```sh
docker compose up --build -d
docker compose logs -f app
```

Abrir [Pétalo Verde](http://localhost:8080). El acceso de demostración es `personal@petaloverde.test` con contraseña `PetaloDemo-2026!`. La sesión dura ocho horas, o siete días con «Recordarme».

Compose publica el servicio en la interfaz local y PostgreSQL queda en su red interna. La aplicación aplica las migraciones al arrancar y carga datos ficticios en una base vacía. Los volúmenes conservan la base y las claves de sesión entre reinicios. Podés definir `APP_PORT`, `STAFF_EMAIL`, `STAFF_PASSWORD`, `POSTGRES_PASSWORD` y `DEMO_DATA` en un archivo `.env` para una instalación nueva.

Con `DEMO_DATA=true`, **Seguimiento de entregas** incluye ejemplos pendientes, en preparación, en camino y entregados al iniciar la aplicación. Se agregan una sola vez a las bases de demostración existentes, con un lote reservado propio para que se puedan completar o cancelar sin afectar los lotes del recorrido de peonías.

**Reportes** incluye hasta 120 días de ventas simuladas de ramos, arreglos, plantas y complementos. Los pedidos varían por fecha, canal y tamaño. La carga se aplica una sola vez y respeta las semanas marcadas como verificadas. Para comparar tendencias y categorías, seleccioná un período de varias semanas.

**Inventario** incluye flores por tallo, follajes e insumos con unidades de venta descritas en el catálogo. Las rosas rojas tienen dos lotes y un retiro preparado que reserva seis unidades. Las hortensias tienen stock bajo y los tulipanes agotados conservan el registro de merma. En **Ver lotes** podés consultar el proveedor asociado. Los clientes y proveedores de estos ejemplos son ficticios y usan correos `example.test`. La carga conserva los lotes existentes.

## Optimización de rutas

En **Entregas → Optimizar ruta**, elegí un día, la jornada y los nombres de uno o dos vehículos. Cada entrega pendiente admite una ubicación manual y una franja horaria. Al calcular se comparan la agenda en su orden normal y la ruta optimizada. Cada opción muestra el orden de atención, el tiempo estimado de viaje sumado entre vehículos, la hora del último regreso y las entregas que quedaron fuera. El ahorro se indica cuando ambas opciones incluyen las mismas entregas. Los mapas interactivos con [Leaflet](https://leafletjs.com/) y [OpenStreetMap](https://www.openstreetmap.org/copyright) comparan ambos recorridos con zoom y desplazamiento sincronizados. Los trazos conectan la bodega y las paradas numeradas en línea recta. El navegador necesita conexión para cargar la biblioteca y las calles. Si la biblioteca falla, se muestra el plano esquemático. Las ubicaciones y franjas se guardan en PostgreSQL. El cálculo propone una secuencia y conserva los responsables y estados de la agenda.

El cálculo usa distancia geográfica multiplicada por 1,25, velocidad media de 30 km/h y 10 minutos por parada. Es una estimación y puede variar con la red vial y el tráfico. Cada recorrido sale de la bodega fija, vuelve al mismo punto y ubica cada atención íntegramente dentro de su franja.

La bodega se configura una sola vez. En Docker Compose, establecé `BODEGA_LATITUD`, `BODEGA_LONGITUD` y, opcionalmente, `BODEGA_NOMBRE` en `.env` y recreá el servicio. Con `DEMO_DATA=true` y ambas coordenadas vacías, se usa la bodega de demostración de Cartago (`9.864`, `-83.921`). Fuera de la demo se requieren las dos coordenadas de la bodega real.

Con `DEMO_DATA=true`, la carga incluye cuatro entregas simuladas para el día siguiente al primer arranque con la función. Para probarlas, usá salida `08:00` y ambos vehículos. La carga también deja ocho entregas de **Demo comparativa** para dos días después del primer arranque con el comparativo. Elegí esa fecha y usá salida `08:00`, regreso límite `17:00` y solo `Carro` para visualizar los cruces de la ruta normal y el ahorro al reordenarla. Ambos grupos se agregan una sola vez. En la prueba automatizada, las ocho paradas pasan de 166 a 79 minutos estimados de viaje y de 246 a 159 minutos desde la salida hasta el regreso.

## Recorrido del piloto

1. Crear un pedido para Mariana Solano con dos peonías, canal a elección y modalidad de envío.
2. Confirmar que quedan 3 y 6 unidades en los dos lotes. La alerta de inventario de peonías aparece en el Dashboard.
3. Abrir el historial de Mariana. El pedido conserva el precio unitario de ₡2.000 y el total de ₡4.000.
4. Preparar, iniciar y completar la entrega. Reportes suma ₡4.000 para la fecha del pedido. El CSV usa el mismo período.
5. Abrir Predicción de demanda, elegir 7 días y fijar la fecha de inicio en el lunes de la semana que contiene el 31 de diciembre. Comparar la demanda estimada y la reposición con las de una semana ordinaria.
6. Para el caso de cancelación, repetir los primeros pasos sobre una base de prueba limpia. Cancelar antes de iniciar el reparto restablece los dos lotes a 5 y 6, retira la entrega y deja en cero las ventas de ese día.

Con `DEMO_DATA=true`, la primera carga genera tres años de pedidos simulados con variación por producto, cliente, canal y fecha. Una base de demostración anterior recibe el histórico faltante al arrancar, conservando sus pedidos, sus lotes y las semanas registradas. Los datos se identifican como simulados en la tabla de cobertura.

Para una semana ordinaria, la estimación usa cuatro semanas ordinarias recientes con cobertura registrada. Para Navidad o fin de año, usa las dos últimas temporadas comparables cubiertas. Si falta una de ellas, muestra que recurrió al promedio reciente. Si el horizonte ocupa parte de una semana, la estimación se prorratea por día. El corte siempre corresponde a la semana actual. La fecha de inicio permite consultar un período futuro con la información disponible al corte.

La pantalla de predicción permite registrar semanas posteriores cuya cobertura se haya verificado. El sistema conserva las estimaciones por producto y semana y las recalcula periódicamente.

## Arquitectura

- `backend/Nucleo` contiene el dominio y los casos de uso, con entidades, puertos, solicitudes y resultados en archivos propios. El núcleo funciona sin dependencias de ASP.NET Core ni EF Core.
- `backend/Api` contiene las rutas HTTP por módulo, la seguridad, la persistencia y el proceso de pronósticos. El adaptador de PostgreSQL configura cada entidad por separado.
- `frontend` contiene las pantallas React por módulo y los componentes compartidos. Los identificadores internos están en español y los adaptadores conservan los contratos HTTP y de base de datos existentes. La imagen final sirve la interfaz y la API desde el mismo origen.
- La confirmación usa una transacción de PostgreSQL, una clave idempotente única y bloqueo de lotes en orden FIFO. La cancelación devuelve las unidades a los lotes asignados. Para el piloto, una exclusión mutua de PostgreSQL serializa las escrituras operativas.
- Las ventas del Dashboard, Reportes y la exportación reconocen pedidos entregados por fecha de pedido en Costa Rica. Los importes históricos provienen de las líneas. Con el filtro seleccionado, **Margen bruto** resta el costo unitario histórico por cantidad a las ventas. Si falta el costo de alguna línea vendida, se indica cuántas faltan. La demo completa los costos de ejemplos anteriores con valores simulados por producto y temporada.
- En **Inventario → Ver lotes** se puede actualizar el costo unitario de catálogo. Cada pedido nuevo guarda el costo vigente en cada línea y lo muestra en su detalle. El costo puede quedar sin registrar. Los valores históricos existentes se conservan al cambiar el catálogo.

## Verificación

```sh
dotnet run --project tests/CoreChecks.csproj
npm --prefix frontend ci
npm --prefix frontend run build
npm --prefix frontend test
docker compose config --quiet
```

Para verificar el flujo HTTP y PostgreSQL sobre una instancia de prueba, ejecutá `node tests/smoke.mjs` con la aplicación levantada. El script crea registros ficticios con identificadores únicos y verifica acceso, FIFO, reintentos, cancelación, compras, exportación y dos pedidos que compiten por la última unidad. Si configuraste otro puerto o credenciales, pasá `APP_URL`, `STAFF_EMAIL` y `STAFF_PASSWORD` como variables de entorno.

La demostración usa una única cuenta de personal y asignación manual de reparto. Las integraciones con el CRM, comercio electrónico, GPS e IoT requieren las fuentes y validaciones identificadas en el plan.
