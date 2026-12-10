import asegurar from 'node:assert/strict';
import { randomUUID } from 'node:crypto';

const urlBase = process.env.URL_APP || 'http://localhost:8080';
const correoPersonal = process.env.PERSONAL_CORREO || 'personal@petaloverde.test';
const contrasenaPersonal = process.env.PERSONAL_CONTRASENA || 'PetaloDemo-2026!';
let cookie = '';
async function Enviar(ruta, metodo = 'GET', cuerpo) {
  return fetch(urlBase + '/api' + ruta, {
    method: metodo, headers: { 'Content-Type': 'application/json', 'X-Petalo-Solicitud': '1', Cookie: cookie },
    body: JSON.stringify(cuerpo),
  });
}
async function Consultar(ruta, metodo, cuerpo) {
  const respuesta = await Enviar(ruta, metodo, cuerpo);
  asegurar.ok(respuesta.ok, ruta + ' ' + respuesta.status + ' ' + (respuesta.ok ? '' : await respuesta.text()));
  return respuesta.status === 204 ? null : respuesta.json();
}
async function ConsultarInventario(productoId) {
  return (await Consultar('/inventario')).find(elemento => elemento.producto.id === productoId);
}
async function CambiarEstado(pedidoId, accion) {
  return Consultar('/pedidos/' + pedidoId + '/estado', 'POST', { accion });
}

asegurar.equal((await Enviar('/sesion')).status, 401);
asegurar.equal((await Enviar('/ingresar', 'POST', { correo: correoPersonal, contrasena: 'incorrecta' })).status, 401);
const acceso = await Enviar('/ingresar', 'POST', { correo: correoPersonal, contrasena: contrasenaPersonal, recordarme: true });
asegurar.equal(acceso.status, 200);
cookie = acceso.headers.get('set-cookie').split(';', 1)[0];
asegurar.equal((await Consultar('/sesion')).correo, correoPersonal);

const cookiePersonal = cookie;
async function IngresarRepartidor(correo, contrasena = 'PetaloReparto-2026!') {
  cookie = '';
  const respuesta = await Enviar('/ingresar', 'POST', { correo, contrasena });
  asegurar.equal(respuesta.status, 200, correo);
  return respuesta.headers.get('set-cookie').split(';', 1)[0];
}
const repartidores = {
  Carro: await IngresarRepartidor(process.env.REPARTIDOR_CARRO_CORREO || 'repartidor.carro@petaloverde.test',
    process.env.REPARTIDOR_CARRO_CONTRASENA || undefined),
  Motocicleta: await IngresarRepartidor(process.env.REPARTIDOR_MOTO_CORREO || 'repartidor.motocicleta@petaloverde.test',
    process.env.REPARTIDOR_MOTO_CONTRASENA || undefined),
};
cookie = repartidores.Carro;
asegurar.equal((await Consultar('/sesion')).vehiculo, 'Carro');
for (const ruta of ['/pedidos', '/clientes', '/inventario', '/entregas', '/reportes', '/panel'])
  asegurar.equal((await Enviar(ruta)).status, 403, ruta);
asegurar.equal((await Enviar('/entregas/rutas', 'POST', {})).status, 403);
await Consultar('/entregas/jornada');
await Consultar('/reparto/ruta?franja=tarde');
cookie = cookiePersonal;
asegurar.equal((await Enviar('/reparto/ruta?franja=tarde')).status, 403);
async function EnviarComoReparto(vehiculo, ruta, metodo, cuerpo) {
  const anterior = cookie;
  cookie = repartidores[vehiculo];
  const respuesta = await Enviar(ruta, metodo, cuerpo);
  cookie = anterior;
  return respuesta;
}
async function CambiarComoReparto(vehiculo, pedidoId, accion) {
  return (await EnviarComoReparto(vehiculo, '/reparto/entregas/' + pedidoId + '/estado', 'POST', { accion })).status;
}
async function RutaDe(vehiculo, franja) {
  return (await EnviarComoReparto(vehiculo, '/reparto/ruta?franja=' + franja)).json();
}

const sufijo = randomUUID().slice(0, 8);
const cliente = await Consultar('/clientes', 'POST', {
  nombre: 'Cliente de prueba ' + sufijo, correo: sufijo + '@example.test', telefono: '8888-0123', direccion: 'San José',
});
asegurar.equal((await Consultar('/clientes/' + cliente.id)).pedidos.length, 0);
const hoy = new Date(Date.now() - 6 * 3600000).toISOString().slice(0, 10);
const manana = new Date(Date.now() - 6 * 3600000 + 86400000).toISOString().slice(0, 10); // las franjas de hoy pueden estar cerradas
const producto = await Consultar('/productos', 'POST', {
  nombre: 'Peonías de prueba ' + sufijo, categoria: 'Pruebas', precio: 2000, stockMinimo: 10, costoUnitario: 1100,
});
const extra = await Consultar('/productos', 'POST', {
  nombre: 'Arreglo de prueba ' + sufijo, categoria: 'Pruebas', precio: 3500, stockMinimo: 1,
});
for (const cantidad of [5, 6]) await Consultar('/productos/' + producto.id + '/lotes', 'POST', { cantidad: cantidad, fechaIngreso: hoy });
await Consultar('/productos/' + extra.id + '/lotes', 'POST', { cantidad: 1, fechaIngreso: hoy });

const solicitudPedido = {
  claveConfirmacion: randomUUID(), clienteId: cliente.id, canal: 'Local',
  elementos: [{ productoId: producto.id, cantidad: 2 }],
  entrega: { direccion: 'Cartago', fechaProgramada: manana, latitud: 9.865, longitud: -83.922, franja: 'mediodia' },
};
const rutaReporte = '/reportes?desde=' + hoy + '&hasta=' + hoy;
const ventasIniciales = (await Consultar(rutaReporte)).resumen.ventas;
const pedido = await Consultar('/pedidos', 'POST', solicitudPedido);
asegurar.equal(pedido.total, 4000);
asegurar.equal(pedido.entrega.latitud, 9.865);
asegurar.equal(pedido.entrega.ventanaFin, '14:15:00');
asegurar.equal(pedido.entrega.responsable, 'Sin asignar');
asegurar.deepEqual((await ConsultarInventario(producto.id)).lotes.map(lote => lote.cantidad), [3, 6]);
asegurar.ok((await Consultar('/panel')).alertas.some(elemento => elemento.producto.id === producto.id));
asegurar.equal((await Consultar('/pedidos', 'POST', solicitudPedido)).id, pedido.id);
asegurar.equal((await CambiarEstado(pedido.id, 'Cancelar')).estado, 'Cancelado');
asegurar.equal((await CambiarEstado(pedido.id, 'Cancelar')).entrega, null);
asegurar.equal((await ConsultarInventario(producto.id)).disponible, 11);
asegurar.equal((await Consultar(rutaReporte)).resumen.ventas, ventasIniciales);

const pedidoConEntrega = await Consultar('/pedidos', 'POST', { ...solicitudPedido, claveConfirmacion: randomUUID() });
await Consultar('/productos/' + producto.id + '/precio', 'PUT', { precio: 2500 });
await Consultar('/productos/' + producto.id + '/costo', 'PUT', { costoUnitario: 1400 });
asegurar.equal((await CambiarEstado(pedidoConEntrega.id, 'Preparar')).estado, 'EnPreparacion');
asegurar.equal((await Enviar('/pedidos/' + pedidoConEntrega.id + '/estado', 'POST', { accion: 'Iniciar' })).status, 409);
asegurar.equal((await CambiarEstado(pedidoConEntrega.id, 'MarcarListo')).estado, 'ListoParaEntrega');
asegurar.equal(await CambiarComoReparto('Carro', pedidoConEntrega.id, 'Iniciar'), 409);
const despachado = await CambiarEstado(pedidoConEntrega.id, 'Iniciar');
asegurar.equal(despachado.entrega.estado, 'EnCamino');
const asignado = despachado.entrega.vehiculo;
asegurar.ok(['Carro', 'Motocicleta'].includes(asignado));
asegurar.equal(despachado.entrega.responsable, 'Repartidor ' + asignado);
const otroVehiculo = asignado === 'Carro' ? 'Motocicleta' : 'Carro';
asegurar.equal(await CambiarComoReparto(otroVehiculo, pedidoConEntrega.id, 'Completar'), 409);
asegurar.equal(await CambiarComoReparto(asignado, pedidoConEntrega.id, 'Completar'), 204);
asegurar.equal(await CambiarComoReparto(asignado, pedidoConEntrega.id, 'Completar'), 204, 'Repetir no debe fallar');
asegurar.equal((await CambiarEstado(pedidoConEntrega.id, 'Completar')).entrega.estado, 'Entregado');
await CambiarEstado(pedidoConEntrega.id, 'Completar');
const lineaEntregada = (await Consultar('/pedidos/' + pedidoConEntrega.id)).lineas[0];
asegurar.equal(lineaEntregada.precioUnitario, 2000);
asegurar.equal(lineaEntregada.costoUnitario, 1100);

const imposible = await Enviar('/pedidos', 'POST', {
  ...solicitudPedido, claveConfirmacion: randomUUID(), elementos: [{ productoId: producto.id, cantidad: 1 }, { productoId: extra.id, cantidad: 2 }],
});
asegurar.equal(imposible.status, 409);
asegurar.equal((await ConsultarInventario(producto.id)).disponible, 9);

const competidores = await Promise.all([1, 2].map(() => Enviar('/pedidos', 'POST', {
  ...solicitudPedido, claveConfirmacion: randomUUID(), entrega: null,
  elementos: [{ productoId: producto.id, cantidad: 1 }, { productoId: extra.id, cantidad: 1 }],
})));
asegurar.deepEqual(competidores.map(resultado => resultado.status).sort(), [200, 409]);
const retiro = await competidores.find(resultado => resultado.ok).json();
asegurar.equal(retiro.total, 6000);
asegurar.equal(retiro.lineas.find(linea => linea.productoId === producto.id).costoUnitario, 1400);
asegurar.equal(retiro.entrega, null);
await CambiarEstado(retiro.id, 'Preparar');
asegurar.equal((await Enviar('/pedidos/' + retiro.id + '/estado', 'POST', { accion: 'Completar' })).status, 409);
await CambiarEstado(retiro.id, 'MarcarListo');
asegurar.equal(await CambiarComoReparto('Carro', retiro.id, 'Completar'), 409);
await CambiarEstado(retiro.id, 'Completar');
asegurar.equal((await Consultar(rutaReporte)).resumen.ventas, ventasIniciales + 10000);
asegurar.equal((await Consultar('/clientes/' + cliente.id)).totalCompras, 10000);
const csv = await (await Enviar('/reportes/csv?desde=' + hoy + '&hasta=' + hoy)).text();
asegurar.ok(csv.includes(pedidoConEntrega.id + ',' + hoy));
asegurar.ok(!csv.includes('\n' + pedido.id + ',' + hoy));

// Capacidad por franja con confirmaciones simultáneas: ninguna entrega aceptada debe quedar sin ruta.
const clienteCapacidad = await Consultar('/clientes', 'POST', {
  nombre: 'Capacidad ' + sufijo, correo: 'cap' + sufijo + '@example.test', telefono: '8888-0456', direccion: 'Cartago',
});
const productoCapacidad = await Consultar('/productos', 'POST', {
  nombre: 'Capacidad de prueba ' + sufijo, categoria: 'Pruebas', precio: 1000, stockMinimo: 1, costoUnitario: 500,
});
await Consultar('/productos/' + productoCapacidad.id + '/lotes', 'POST', { cantidad: 500, fechaIngreso: hoy });
const fechaCapacidad = new Date(Date.now() - 6 * 3600000 + 25 * 86400000).toISOString().slice(0, 10);
const intentos = await Promise.all(Array.from({ length: 40 }, () => Enviar('/pedidos', 'POST', {
  claveConfirmacion: randomUUID(), clienteId: clienteCapacidad.id, canal: 'Local',
  elementos: [{ productoId: productoCapacidad.id, cantidad: 1 }],
  entrega: { direccion: 'Cartago', fechaProgramada: fechaCapacidad, latitud: 9.80, longitud: -83.85, franja: 'tarde' },
})));
const aceptados = intentos.filter(respuesta => respuesta.ok).length;
asegurar.ok(aceptados > 0 && aceptados < 40, 'La franja debe aceptar algunas entregas y rechazar el resto: ' + aceptados);
for (const respuesta of intentos.filter(respuesta => !respuesta.ok)) asegurar.equal(respuesta.status, 409);
const propuestaCapacidad = await Consultar('/entregas/rutas', 'POST', {
  fecha: fechaCapacidad, franja: 'tarde', vehiculos: ['Carro', 'Motocicleta'],
});
asegurar.equal(propuestaCapacidad.sinRuta.length, 0, 'Toda entrega aceptada debe tener ruta');

// La ruta de hoy conserva sus paradas y su orden después de salir.
const lineaHoy = { claveConfirmacion: randomUUID(), clienteId: clienteCapacidad.id, canal: 'Local',
  elementos: [{ productoId: productoCapacidad.id, cantidad: 1 }] };
let candidata;
for (const franja of ['manana', 'mediodia', 'tarde'])
  for (const vehiculo of ['Carro', 'Motocicleta']) {
    const lista = (await RutaDe(vehiculo, franja)).paradas;
    if (!candidata && lista.filter(parada => parada.estado === 'ListoParaEntrega').length > 1) candidata = { franja, vehiculo, lista };
  }
asegurar.ok(candidata, 'La demostración debe dejar al menos dos paradas listas para un vehículo hoy');
const Orden = lista => lista.map(parada => parada.pedidoId);
const primera = candidata.lista.find(parada => parada.estado === 'ListoParaEntrega');
asegurar.equal(await CambiarComoReparto(candidata.vehiculo, primera.pedidoId, 'Iniciar'), 204);
let despues = (await RutaDe(candidata.vehiculo, candidata.franja)).paradas;
asegurar.deepEqual(Orden(despues), Orden(candidata.lista), 'Salir no debe quitar ni reordenar paradas');
asegurar.equal(despues.find(parada => parada.pedidoId === primera.pedidoId).estado, 'EnCamino');
asegurar.equal(await CambiarComoReparto(candidata.vehiculo, primera.pedidoId, 'Completar'), 204);
despues = (await RutaDe(candidata.vehiculo, candidata.franja)).paradas;
asegurar.deepEqual(Orden(despues), Orden(candidata.lista), 'Entregar no debe quitar paradas');
asegurar.equal(despues.find(parada => parada.pedidoId === primera.pedidoId).estado, 'Entregado');

// Express: el sistema elige el vehículo y solo ese repartidor lo ve.
const express = await Consultar('/pedidos', 'POST', { ...lineaHoy, claveConfirmacion: randomUUID(),
  entrega: { direccion: 'Cartago', fechaProgramada: hoy, latitud: 9.865, longitud: -83.922, franja: 'express' } });
await CambiarEstado(express.id, 'Preparar');
await CambiarEstado(express.id, 'MarcarListo');
async function BuscarExpress(vehiculo) {
  return (await RutaDe(vehiculo, 'tarde')).express.find(entrega => entrega.pedidoId === express.id);
}
const elegido = await BuscarExpress('Motocicleta') ? 'Motocicleta' : 'Carro';
const ajeno = elegido === 'Carro' ? 'Motocicleta' : 'Carro';
asegurar.equal((await BuscarExpress(elegido)).estado, 'ListoParaEntrega');
asegurar.equal(await BuscarExpress(ajeno), undefined);
asegurar.equal(await CambiarComoReparto(elegido, express.id, 'Cancelar'), 409);
asegurar.equal(await CambiarComoReparto(ajeno, express.id, 'Iniciar'), 409);
asegurar.equal(await CambiarComoReparto(elegido, express.id, 'Iniciar'), 204);
asegurar.equal(await CambiarComoReparto(elegido, express.id, 'RegistrarRegreso'), 409);
asegurar.equal(await CambiarComoReparto(elegido, express.id, 'Completar'), 204);
asegurar.equal((await BuscarExpress(elegido)).estado, 'Entregado');
asegurar.equal(await CambiarComoReparto(elegido, express.id, 'RegistrarRegreso'), 204);
asegurar.equal(await BuscarExpress(elegido), undefined);

// Todo lo que va en camino hoy debe poder cerrarlo algún repartidor.
const visibles = new Set();
for (const franja of ['manana', 'mediodia', 'tarde'])
  for (const vehiculo of ['Carro', 'Motocicleta']) {
    const { paradas, otrasEnCamino, express: despachos } = await RutaDe(vehiculo, franja);
    for (const parada of [...paradas, ...otrasEnCamino, ...despachos]) visibles.add(parada.pedidoId);
  }
for (const pedido of await Consultar('/entregas'))
  if (pedido.entrega.estado === 'EnCamino' && pedido.entrega.fechaProgramada === hoy)
    asegurar.ok(visibles.has(pedido.id), 'Nadie puede cerrar el pedido ' + pedido.id);

const operacion = await Consultar('/reportes/operacion?desde=' + hoy + '&hasta=' + hoy);
asegurar.ok(operacion.entregasRealizadas >= operacion.entregasConHorario && operacion.entregasConHorario >= operacion.entregasATiempo);
asegurar.ok(operacion.rutasComparadas > 0 && operacion.minutosAhorrados > 0, 'La demostración de hoy debe mostrar ahorro');
console.log('Operación de hoy:', operacion);
console.log('Operación del mes:', await Consultar('/reportes/operacion'));

const pronostico = await Consultar('/pronosticos?dias=7');
asegurar.equal(pronostico.horizonte, 7);
asegurar.equal(pronostico.elementos.find(elemento => elemento.productoId === producto.id).estimacion, null);
await Consultar('/salir', 'POST');
cookie = '';
asegurar.equal((await Enviar('/pedidos')).status, 401);
console.log('Flujo HTTP con PostgreSQL correcto. Los registros de prueba quedan en la base.');

