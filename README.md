# Pétalo Verde

Piloto de operación de una floristería. Implementa las ocho pantallas y el recorrido descrito en [Plan-Persona-3.md](Plan-Persona-3.md).

## Arranque

Con Docker Desktop iniciado y configurado para contenedores Linux, ejecutar desde esta carpeta:

```sh
docker compose up --build -d --remove-orphans
docker compose logs -f aplicacion
```

Abrir [Pétalo Verde](http://localhost:8080). El acceso de demostración es `personal@petaloverde.test` con contraseña `PetaloDemo-2026!`. La sesión dura ocho horas, o siete días con «Recordarme».

**Repartidores.** Hay una cuenta por vehículo: `repartidor.carro@petaloverde.test` y `repartidor.motocicleta@petaloverde.test`, ambas con contraseña `PetaloReparto-2026!`. El sistema asigna cada entrega a un vehículo y guarda su puesto en la ruta; nadie escribe el responsable. Cada repartidor ve sus paradas en orden, inicia la salida, la marca como entregada y confirma el regreso de un Express. El personal prepara cada pedido. Las paradas permanecen en la ruta con su estado. Las cuentas se cambian con `REPARTIDOR_CARRO_CORREO`, `REPARTIDOR_CARRO_CONTRASENA`, `REPARTIDOR_MOTO_CORREO` y `REPARTIDOR_MOTO_CONTRASENA`; una contraseña vacía desactiva la cuenta.

**Instalaciones anteriores.** Los nombres de la base, las variables y la API cambiaron a español. La aplicación arranca con volúmenes nuevos y vacíos; los anteriores (`final_petalo-db` y `final_petalo-session`) quedan sin usar y se pueden borrar con `docker volume rm`. Un archivo `.env` con los nombres antiguos se ignora.

Compose publica el servicio en la interfaz local y PostgreSQL queda en su red interna. La aplicación aplica las migraciones al arrancar y carga datos ficticios en una base vacía. Los volúmenes conservan la base y las claves de sesión entre reinicios. Podés definir `PUERTO_APP`, `PERSONAL_CORREO`, `PERSONAL_CONTRASENA`, `REPARTIDOR_CARRO_CONTRASENA`, `REPARTIDOR_MOTO_CONTRASENA`, `CONTRASENA_BD` y `DATOS_DEMOSTRACION` en un archivo `.env` para una instalación nueva.

Con `DATOS_DEMOSTRACION=true`, **Seguimiento de entregas** usa lotes reservados para los ejemplos. Podés completar o cancelar esas entregas sin afectar el inventario del recorrido de peonías.

**Reportes** incluye hasta 120 días de ventas simuladas de ramos, arreglos, plantas y complementos. Los pedidos varían por fecha, canal y tamaño. La carga se aplica una sola vez y respeta las semanas marcadas como verificadas. Para comparar tendencias y categorías, seleccioná un período de varias semanas.

**Inventario** incluye flores por tallo, follajes e insumos con unidades de venta descritas en el catálogo. Las rosas rojas tienen dos lotes y un retiro en estado «Listo para entrega» que reserva seis unidades. Las hortensias tienen stock bajo y los tulipanes agotados conservan el registro de merma. En **Ver lotes** podés consultar el proveedor asociado. Los clientes y proveedores de estos ejemplos son ficticios y usan correos `example.test`. La carga conserva los lotes existentes.

## Base de datos con pgAdmin

```sh
docker compose --profile pgadmin up -d pgadmin
```

Abrir <http://localhost:5050> e ingresar con `pgadmin@example.com` y `PetaloPgadmin-2026!`. El servidor **Pétalo Verde** ya aparece registrado; al abrirlo pide la contraseña de la base (`petalo-local-db`, o el valor de `CONTRASENA_BD`). PostgreSQL sigue sin puerto publicado. Para cambiar el acceso usá `PGADMIN_CORREO`, `PGADMIN_CONTRASENA` y `PUERTO_PGADMIN` antes del primer arranque. Detenerlo con `docker compose stop pgadmin`. Para que arranque siempre con la aplicación en este equipo, agregá `COMPOSE_PROFILES=pgadmin` a `.env`. Si falla con «network … not found», recrealo con `docker compose --profile pgadmin up -d --force-recreate pgadmin`.

## Optimización de rutas

Al crear un pedido con envío, ingresá la dirección y la fecha, marcá el destino en el mapa y elegí **Mañana (08:30–11:30)**, **Mediodía (11:30–14:15)**, **Tarde (14:15–17:00)** o **Express**. Los primeros 30 minutos de la jornada quedan para preparar los vehículos y las flores. El pedido avanza por **Pendiente → En preparación → Listo para entrega → En camino → Entregado**: **Preparar pedido**, **Marcar listo para entrega**, **Iniciar entrega** y **Marcar como entregado**. Solo un pedido listo puede salir a reparto; un retiro en local se completa desde «Listo para entrega». Se puede cancelar hasta antes de iniciar la entrega. El sistema asigna el vehículo y el responsable.

**Franjas y cupo.** Una franja de hoy deja de aceptar pedidos cuando termina, y el formulario la muestra como «cerrada». Cada franja tiene además un cupo: se simula la ruta con los pedidos que ya tiene más el nuevo, y si alguno ya no cabe antes del cierre (10 minutos por parada más el trayecto y el regreso a la bodega) el pedido se rechaza con un mensaje de capacidad y la franja aparece «sin cupo». La misma validación aplica al cambiar la franja de una entrega ya registrada. El formulario consulta `GET /entregas/disponibilidad?fecha=` al abrirse, la renueva cada minuto y la vuelve a pedir si el envío falla.

**Entregas** muestra, para la fecha elegida (hoy por defecto), una sección por franja con hora, cliente, dirección, estado y una sola acción por fila. Los botones de estado traen el conteo de cada grupo y una línea resume cuántas entregas faltan. **Todas las fechas** y **Express** usan una lista plana con paginación. El responsable de cada reparto está en el detalle del pedido.

**Reportes → Reparto y merma** muestra, para el período elegido, el tiempo y combustible ahorrados (estimados sobre las entregas programadas con ubicación, suponiendo 12 km/L en carro y 40 km/L en motocicleta), la merma (flores descartadas sobre recibidas, sin insumos) frente al período anterior de igual duración y las entregas realizadas antes del cierre de su franja.

**Optimizar ruta** pide la franja y propone recorridos con los vehículos disponibles (Carro y Motocicleta). Cada ruta sale de la bodega durante la franja y estima el regreso antes de que esta termine. Si la franja de hoy ya comenzó, el cálculo usa la hora actual, por lo que al avanzar el día caben menos paradas. Después de comparar, el botón queda deshabilitado hasta cerrar la planificación o cambiar de fecha; al cambiar de franja se habilita de nuevo.

El resultado muestra primero un resumen (entregas, vehículos, hora de regreso, kilómetros y minutos ahorrados frente a la ruta normal), una tabla por vehículo con la hora estimada de llegada y, en un recuadro aparte, las entregas que no entran con el motivo de cada una. **Comparar recorridos** despliega los indicadores de ambas rutas, los mapas y la ruta normal; **En camino** queda plegado. La ruta optimizada reparte las paradas entre los vehículos y las ordena por ventana de cierre; cuando son siete o menos prueba además todos los repartos y órdenes posibles y conserva el de menor tiempo de viaje. Con más paradas usa solo el reparto inicial. Los pedidos antiguos conservan sus horarios y se incluyen directamente si su ventana cabe en una franja. Cuando hace falta, se pueden completar los datos desde la planificación. Los mapas usan [Leaflet](https://leafletjs.com/) y [OpenStreetMap](https://www.openstreetmap.org/copyright). Para usar el mapa se requiere Internet. El comparativo tiene un plano de respaldo y el alta permite ingresar coordenadas si el mapa falla.

**Entregas → Express** reúne los despachos directos. Al iniciar, el sistema elige un vehículo libre, de preferencia la motocicleta. Las propuestas regulares para hoy lo excluyen hasta que registres **Confirmar regreso a bodega**, después de marcar el pedido como entregado.

El cálculo usa distancia geográfica multiplicada por 1,25, velocidad media de 30 km/h y 10 minutos por parada. Es una estimación y puede variar con la red vial y el tráfico. Cada recorrido sale de la bodega fija, vuelve al mismo punto y ubica cada atención íntegramente dentro de su franja.

La bodega se configura una sola vez. En Docker Compose, establecé `BODEGA_LATITUD`, `BODEGA_LONGITUD` y, opcionalmente, `BODEGA_NOMBRE` en `.env` y recreá el servicio. Con `DATOS_DEMOSTRACION=true` y ambas coordenadas vacías, se usa la bodega de demostración de Cartago (`9.864`, `-83.921`). Fuera de la demo se requieren las dos coordenadas de la bodega real.

Con `DATOS_DEMOSTRACION=true`, al arrancar se agregan cuatro paradas de **Demo comparativa** por cada franja regular, con horarios dentro de su franja y en estado «Listo para entrega», y un Express diario, desde hoy hasta seis días después. También hay un ejemplo en camino y otro completado para hoy. Las cargas repetidas conservan los pedidos y sus estados. Para comparar desde la apertura de una franja, elegí una fecha futura de esa semana. En la prueba automatizada con un solo vehículo, cada franja pasa de 94 a 65 minutos estimados de viaje.

## Recorrido del piloto

El [Tercer Avance](Tercer%20Avance%20Proyecto%20-%20Grupo%204.pdf) fija tres objetivos específicos: un modelo de demanda estacional con ventas históricas y fechas especiales, la optimización de rutas según ubicación y franjas, y la reducción de pérdidas con mejor planificación de compras y control de inventario. Este recorrido los demuestra con un mismo encargo. Usar una base limpia con `DATOS_DEMOSTRACION=true` (`docker compose down -v` y luego `docker compose up --build -d --remove-orphans`).

### A · Control de inventario y reducción de pérdidas

1. Crear un pedido para Mariana Solano con dos peonías, canal a elección y modalidad de envío (dirección, fecha, ubicación en el mapa y franja).
2. Confirmar en **Inventario → Ver lotes** que quedan 3 y 6 unidades: el pedido consume primero el lote más antiguo (FIFO). Las peonías quedan bajo su mínimo de 10, aparece una sola alerta por producto y el Inicio la lista en «Requiere atención».
3. Abrir el historial de Mariana. El pedido conserva el precio unitario de ₡2.000 y el total de ₡4.000, aunque el catálogo cambie después.
4. En **Ver lotes**, usar **Registrar merma** sobre un lote con unidades para descartar producto que ya no sirve. El saldo baja y el descarte queda registrado con lote, cantidad y motivo, que es la base para medir la reducción de pérdidas.
5. Repetir los primeros pasos sobre una base limpia y cancelar el pedido antes de iniciar el reparto. Los dos lotes vuelven a 5 y 6, la entrega se retira, la alerta desaparece y las ventas del día quedan en cero.

### B · Optimización de rutas

6. En **Entregas**, el listado agrupa las entregas del día por franja. Elegir una fecha futura de la semana, donde la demo agrega cuatro paradas por franja (**Demo comparativa**).
7. Pulsar **Optimizar ruta para {fecha}**, elegir la franja Mañana y **Comparar rutas**. El resultado resume entregas, vehículos, hora de regreso y kilómetros, con una tabla por vehículo y la hora estimada de llegada.
8. Abrir **Comparar recorridos** para ver ambas rutas en el mapa. Con las cuatro paradas de Mañana, la ruta normal mide 45,7 km y la optimizada 31,4 km, cerca de un 31 % menos. Es una estimación de distancia y tiempo de viaje, no de combustible.
9. Volver al formulario del pedido: una franja de hoy que ya cerró aparece como «cerrada», y una franja sin cupo para otra parada aparece como «sin cupo». El pedido no se acepta si la franja ya cerró o si no cabe en la ruta.
10. Pasar el pedido por **Preparar pedido**, **Marcar listo para entrega**, **Iniciar entrega** (el sistema asigna el repartidor) y **Marcar como entregado**. Al completarlo, el pedido y la entrega pasan a «Entregado» juntos y **Reportes** suma ₡4.000 para la fecha del pedido. El CSV usa el mismo período.

### C · Demanda estacional

11. En **Pronósticos**, elegir 7 días y fijar el inicio en el lunes de una semana ordinaria. El método de cada producto indica «Nivel reciente × índice de {mes}» con los años usados, y la reposición sugerida es la demanda estimada menos lo disponible.
12. Repetir con el lunes de la semana que contiene el 14 de febrero, el 19 de marzo, el 15 de agosto, el 25 o el 31 de diciembre. El método pasa a «San Valentín · 2 temporadas comparables» (o la fecha que corresponda), la estimación sube frente a la semana ordinaria y la reposición crece con ella. Si una temporada no tiene dos años comparables, la pantalla lo dice y usa el promedio reciente.
13. Abrir el detalle de un producto: la evaluación compara el método con repetir la semana anterior y muestra el error medio en unidades, el horizonte, la fecha de corte y las semanas evaluadas. Con menos de cuatro semanas completas se muestra «Historial insuficiente».

### D · Indicadores del avance

| Indicador del avance | Qué muestra el piloto | Qué falta para comprobarlo |
|---|---|---|
| Reducción de merma ≥ 8 % | Registro de descartes por lote, alerta de stock bajo y reposición sugerida. | Descartes y recepciones reales de un período base y otro posterior. |
| Ahorro logístico 15 % | Comparación de distancia y tiempo de viaje entre la ruta normal y la optimizada. | Consumo real de combustible, tiempos de ruta reales y la red vial. |
| Incremento de ventas 3 % | Reportes de ventas por período y categoría. | La tienda en línea no está implementada; se requiere un período de comparación. |
| Satisfacción 90 % | Entregas con franja y hora comprometidas. | Medir entregas dentro de la franja y una encuesta propia. |

Con `DATOS_DEMOSTRACION=true`, la primera carga genera tres años de pedidos simulados con variación por producto, cliente, canal y fecha. Ese histórico incluye estacionalidad mensual y picos en los festivos. Una base de demostración anterior recibe el histórico faltante al arrancar, conservando sus pedidos, sus lotes y las semanas registradas, pero no reemplaza el que ya tiene; para ver el índice estacional con datos nuevos hay que recrear la base (`docker compose down -v`). Los datos se identifican como simulados en la tabla de cobertura.

Para una semana ordinaria, la estimación multiplica el **nivel reciente** por el **índice estacional del mes**. El nivel es un promedio ponderado, con más peso a lo reciente, de hasta ocho semanas ordinarias de las últimas doce con cobertura (mínimo cuatro, y la última semana debe estar cubierta). Cada semana se divide entre el índice de su propio mes antes de promediar. El índice de un mes compara, en cada uno de los tres años anteriores, el promedio semanal de ese mes con el promedio de los doce meses alrededor; se usa el promedio de los años disponibles y se limita entre 0,5 y 2. Hacen falta al menos dos años con cuarenta semanas ordinarias cubiertas; si no, se usa el nivel reciente sin ajuste y la pantalla lo indica. Las semanas con festivo se excluyen de ambos cálculos. Los festivos explícitos son Navidad (25 dic), fin de año (31 dic), San Valentín (14 feb), Día del Padre (19 mar) y Día de la Madre (15 ago): usan las dos últimas temporadas comparables cubiertas y, si falta una de ellas, muestran que recurrieron al nivel reciente. Si el horizonte ocupa parte de una semana, la estimación se prorratea por día. El corte siempre corresponde a la semana actual. La fecha de inicio permite consultar un período futuro con la información disponible al corte.

La pantalla de predicción permite registrar semanas posteriores cuya cobertura se haya verificado. El sistema conserva las estimaciones por producto y semana y las recalcula periódicamente.

## Preguntas que puede hacer el profesor

**¿Cómo se optimiza la ruta?**
Es un problema parecido al del repartidor viajero: hay que decidir qué vehículo atiende cada entrega y en qué orden, para gastar el menor tiempo de viaje. El sistema estima cada tramo con la distancia en línea recta entre dos puntos, multiplicada por 1,25 para compensar las curvas de la calle, a 30 km/h y con 10 minutos de entrega por parada. Una ruta solo es válida si cada entrega termina dentro de su franja y el vehículo vuelve a la bodega antes de que la franja cierre. Primero se ordenan las entregas por la hora de cierre de su ventana. Después se prueba cada una en todos los puestos posibles de cada vehículo y se elige donde agrega menos viaje. Si el total de paradas es siete o menos, además se revisan todos los repartos y órdenes posibles y se queda con el mejor. La «ruta normal» es la referencia: entregas en el orden de su hora programada. La diferencia entre ambas es el ahorro que se muestra.

**¿Por qué no usa Google Maps o una red de calles real?**
Para el piloto basta una estimación, y evita depender de un servicio externo con costo. Es un límite conocido: el trayecto real puede variar con el tráfico y las calles. Cambiar la fórmula por tiempos de una API de rutas solo afecta una función del cálculo.

**¿Qué pasa si una entrega no cabe?**
No se pierde: aparece en un recuadro rojo «No entran en esta ruta» con la razón (por ejemplo, cuántos minutos quedan antes del cierre de la franja). Al crear un pedido, el sistema hace el mismo cálculo con las entregas que ya tiene la franja más la nueva, y la rechaza si no cabe. Las franjas ya cerradas de hoy no aceptan pedidos.

**¿Cómo se hace el pronóstico de demanda?**
Para cada producto, la estimación de una semana ordinaria es el **nivel reciente** por el **índice del mes**. El nivel es un promedio de las últimas semanas, con más peso a las más cercanas. El índice dice cuánto se vende ese mes comparado con un mes típico del año, calculado con los años anteriores. Por ejemplo, un índice de 1,5 para mayo significa que en mayo se vende un 50 % más que el promedio. Así se combinan las dos cosas que se pidieron: lo que pasó en el mismo mes de otros años y lo que viene pasando en las semanas anteriores de este año.

**¿Y las fechas especiales?**
Navidad, fin de año, San Valentín, Día del Padre y Día de la Madre se tratan aparte, porque se venden varias veces lo normal. Una semana con una de esas fechas se estima con el promedio de las dos últimas veces que ocurrió, y se excluye del nivel reciente y del índice para que no los distorsione.

**¿Cuánto se debe reponer?**
Reposición sugerida = demanda estimada, redondeada hacia arriba, menos las existencias disponibles (nunca menos de cero). La compra al proveedor sigue siendo una decisión de una persona.

**¿Qué tan bueno es el pronóstico?**
La pantalla mide el error en unidades, contra una referencia simple: repetir lo que se vendió la semana anterior. En la prueba automática con los datos de demostración, el error medio fue de 6,55 unidades contra 8,88 del promedio de cuatro semanas y 11,60 de repetir la semana anterior, en 47 semanas ordinarias. Esos datos son simulados, así que la precisión real hay que validarla con el histórico de la florería. Con menos de dos años de historial no se aplica el índice del mes y con menos de cuatro semanas se muestra «Historial insuficiente».

**¿Los datos son reales?**
No. Los clientes, pedidos y tres años de ventas son ficticios y se identifican como «Histórico estacional simulado». La demostración no se conecta con CRM, tienda en línea, GPS ni sensores IoT; esas integraciones están en el alcance del proyecto pero necesitan fuentes reales.

**¿Por qué un pedido pasa por «Listo para entrega» antes de salir?**
Preparar un pedido y despacharlo son dos momentos distintos: primero el personal arma las flores y después las entrega al reparto. Por eso el flujo es Pendiente → En preparación → Listo para entrega → En camino → Entregado. Solo un pedido listo puede iniciar la entrega o completarse como retiro, y el servidor lo valida, de modo que no se puede despachar algo que sigue en preparación. Se puede cancelar en cualquier momento antes de salir a reparto, y las unidades vuelven a sus lotes.

**¿Qué evita vender flores que no existen o cobrarlas dos veces?**
Confirmar un pedido es una sola transacción en PostgreSQL: valida el stock, bloquea los lotes en un orden fijo, consume el más antiguo primero (FIFO) y guarda el pedido. Una clave de confirmación única hace que repetir la misma solicitud devuelva el pedido original. Si dos personas piden la última unidad al mismo tiempo, una la recibe y la otra recibe un error de stock. Cancelar devuelve las unidades a sus lotes una sola vez.

**¿Cómo se calculan las ventas y el margen?**
Se reconocen los pedidos entregados, por la fecha del pedido en hora de Costa Rica, con el precio guardado en cada línea. El Inicio, Reportes y el CSV usan la misma consulta, así que los totales coinciden. El margen resta el costo unitario guardado en cada línea; en los ejemplos de demostración ese costo es simulado y la pantalla lo indica.

**¿Cómo se protege el acceso?**
Hay dos roles: personal y repartidor, cada uno con su cuenta. Las pantallas y la API de operación exigen el rol de personal; cada repartidor solo ve las entregas asignadas a su vehículo, las inicia, las marca como entregadas y confirma el regreso a bodega. La sesión es de ocho horas, o siete días con «Recordarme». Las acciones de la API exigen la sesión y un encabezado propio de la aplicación. Los clientes no tienen credenciales. Un uso real necesitaría una cuenta por persona y recuperación de contraseña.

**¿Cómo está organizado el código?**
En tres partes: `backend/Nucleo` con las reglas del negocio (pedidos, rutas, pronóstico) sin depender de ningún framework, `backend/Api` con las rutas HTTP y PostgreSQL, y `frontend` con las pantallas React. Las reglas se prueban sin base de datos con `pruebas/VerificacionesNucleo.csproj`, y el flujo completo con PostgreSQL con `pruebas/prueba_integral.mjs`.

**¿Qué limitaciones tiene?**
La ruta usa distancias estimadas y solo prueba todas las combinaciones hasta siete paradas. Los indicadores del avance (merma 8 %, ahorro logístico 15 %, ventas +3 %, satisfacción 90 %) no se pueden comprobar con datos ficticios. El índice del mes está limitado entre 0,5 y 2 y no se ha validado con datos reales. El Día del Padre usa el 19 de marzo.

## Arquitectura

- `backend/Nucleo` contiene el dominio y los casos de uso, con entidades, puertos, solicitudes y resultados en archivos propios. El núcleo funciona sin dependencias de ASP.NET Core ni EF Core.
- `backend/Api` contiene las rutas HTTP por módulo, la seguridad, la persistencia y el proceso de pronósticos. El adaptador de PostgreSQL configura cada entidad por separado.
- `frontend` contiene las pantallas React por módulo y los componentes compartidos. El código, el contrato HTTP, la base de datos y la configuración usan nombres en español; quedan en inglés solo los que imponen las herramientas. La imagen final sirve la interfaz y la API desde el mismo origen.
- La confirmación usa una transacción de PostgreSQL, una clave idempotente única y bloqueo de lotes en orden FIFO. La cancelación devuelve las unidades a los lotes asignados. Para el piloto, una exclusión mutua de PostgreSQL serializa las escrituras operativas.
- Las ventas del Inicio, Reportes y la exportación reconocen pedidos entregados por fecha de pedido en Costa Rica. Los importes históricos provienen de las líneas. Con el filtro seleccionado, **Margen bruto** resta el costo unitario histórico por cantidad a las ventas. Si falta el costo de alguna línea vendida, se indica cuántas faltan. La demo completa los costos de ejemplos anteriores con valores simulados por producto y temporada.
- En **Inventario → Ver lotes** se puede actualizar el costo unitario de catálogo. Cada pedido nuevo guarda el costo vigente en cada línea y lo muestra en su detalle. El costo puede quedar sin registrar. Los valores históricos existentes se conservan al cambiar el catálogo.

## Verificación

```sh
dotnet run --project pruebas/VerificacionesNucleo.csproj
npm --prefix frontend ci
npm --prefix frontend run build
npm --prefix frontend test
docker compose config --quiet
```

Las pruebas de la interfaz usan jsdom, que requiere Node 22.22, 24.15 o posterior (la imagen usa Node 24). `docker compose down -v` borra la base y las sesiones, así que úsalo solo con datos de demostración.

Para verificar el flujo HTTP y PostgreSQL sobre una instancia de prueba, ejecutá `node pruebas/prueba_integral.mjs` con la aplicación levantada. El script crea registros ficticios con identificadores únicos y verifica acceso, FIFO, reintentos, cancelación, compras, exportación y dos pedidos que compiten por la última unidad y cuarenta pedidos simultáneos sobre una franja con cupo limitado. Si configuraste otro puerto o credenciales, pasá `URL_APP`, `PERSONAL_CORREO`, `PERSONAL_CONTRASENA`, `REPARTIDOR_CARRO_CORREO`, `REPARTIDOR_CARRO_CONTRASENA`, `REPARTIDOR_MOTO_CORREO` y `REPARTIDOR_MOTO_CONTRASENA` como variables de entorno.

La demostración usa una cuenta de personal, una de reparto y asignación de reparto por vehículo. Las integraciones con el CRM, comercio electrónico, GPS e IoT requieren las fuentes y validaciones identificadas en el plan.
