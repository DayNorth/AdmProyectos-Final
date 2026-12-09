import asegurar from 'node:assert/strict';
import { randomUUID } from 'node:crypto';

const urlBase = process.env.APP_URL || 'http://localhost:8080';
const correoPersonal = process.env.STAFF_EMAIL || 'personal@petaloverde.test';
const contrasenaPersonal = process.env.STAFF_PASSWORD || 'PetaloDemo-2026!';
let cookie = '';
async function Enviar(ruta, metodo = 'GET', cuerpo) {
  return fetch(urlBase + '/api' + ruta, {
    method: metodo, headers: { 'Content-Type': 'application/json', 'X-Petalo-Request': '1', Cookie: cookie },
    body: JSON.stringify(cuerpo),
  });
}
async function Consultar(ruta, metodo, cuerpo) {
  const respuesta = await Enviar(ruta, metodo, cuerpo);
  asegurar.ok(respuesta.ok, ruta + ' ' + respuesta.status + ' ' + (respuesta.ok ? '' : await respuesta.text()));
  return respuesta.status === 204 ? null : respuesta.json();
}
async function ConsultarInventario(productoId) {
  return (await Consultar('/inventory')).find(elemento => elemento.product.id === productoId);
}
async function CambiarEstado(pedidoId, accion, responsable) {
  return Consultar('/orders/' + pedidoId + '/status', 'POST', { action: accion, assignee: responsable });
}

asegurar.equal((await Enviar('/session')).status, 401);
asegurar.equal((await Enviar('/login', 'POST', { email: correoPersonal, password: 'invalid' })).status, 401);
const acceso = await Enviar('/login', 'POST', { email: correoPersonal, password: contrasenaPersonal, rememberMe: true });
asegurar.equal(acceso.status, 200);
cookie = acceso.headers.get('set-cookie').split(';', 1)[0];
asegurar.equal((await Consultar('/session')).email, correoPersonal);

const sufijo = randomUUID().slice(0, 8);
const cliente = await Consultar('/customers', 'POST', {
  name: 'Cliente de prueba ' + sufijo, email: sufijo + '@example.test', phone: '8888-0123', address: 'San José',
});
asegurar.equal((await Consultar('/customers/' + cliente.id)).orders.length, 0);
const hoy = new Date(Date.now() - 6 * 3600000).toISOString().slice(0, 10);
const manana = new Date(Date.now() - 6 * 3600000 + 86400000).toISOString().slice(0, 10); // las franjas de hoy pueden estar cerradas
const producto = await Consultar('/products', 'POST', {
  name: 'Peonías de prueba ' + sufijo, category: 'Pruebas', price: 2000, minimumStock: 10, costoUnitario: 1100,
});
const extra = await Consultar('/products', 'POST', {
  name: 'Arreglo de prueba ' + sufijo, category: 'Pruebas', price: 3500, minimumStock: 1,
});
for (const cantidad of [5, 6]) await Consultar('/products/' + producto.id + '/lots', 'POST', { quantity: cantidad, receivedOn: hoy });
await Consultar('/products/' + extra.id + '/lots', 'POST', { quantity: 1, receivedOn: hoy });

const solicitudPedido = {
  confirmationKey: randomUUID(), customerId: cliente.id, channel: 'Local',
  items: [{ productId: producto.id, quantity: 2 }],
  delivery: { address: 'Cartago', scheduledOn: manana, latitud: 9.865, longitud: -83.922, franja: 'mediodia' },
};
const rutaReporte = '/reports?from=' + hoy + '&to=' + hoy;
const ventasIniciales = (await Consultar(rutaReporte)).summary.sales;
const pedido = await Consultar('/orders', 'POST', solicitudPedido);
asegurar.equal(pedido.total, 4000);
asegurar.equal(pedido.delivery.latitud, 9.865);
asegurar.equal(pedido.delivery.ventanaFin, '14:15:00');
asegurar.equal(pedido.delivery.assignee, 'Sin asignar');
asegurar.deepEqual((await ConsultarInventario(producto.id)).lots.map(lote => lote.quantity), [3, 6]);
asegurar.ok((await Consultar('/dashboard')).alerts.some(elemento => elemento.product.id === producto.id));
asegurar.equal((await Consultar('/orders', 'POST', solicitudPedido)).id, pedido.id);
asegurar.equal((await CambiarEstado(pedido.id, 'Cancel')).status, 'Cancelled');
asegurar.equal((await CambiarEstado(pedido.id, 'Cancel')).delivery, null);
asegurar.equal((await ConsultarInventario(producto.id)).available, 11);
asegurar.equal((await Consultar(rutaReporte)).summary.sales, ventasIniciales);

const pedidoConEntrega = await Consultar('/orders', 'POST', { ...solicitudPedido, confirmationKey: randomUUID() });
await Consultar('/products/' + producto.id + '/price', 'PUT', { price: 2500 });
await Consultar('/products/' + producto.id + '/cost', 'PUT', { costoUnitario: 1400 });
asegurar.equal((await CambiarEstado(pedidoConEntrega.id, 'Prepare')).status, 'Preparing');
asegurar.equal((await Enviar('/orders/' + pedidoConEntrega.id + '/status', 'POST', { action: 'Start', assignee: 'Reparto' })).status, 409);
asegurar.equal((await CambiarEstado(pedidoConEntrega.id, 'MarkReady')).status, 'Ready');
const despachado = await CambiarEstado(pedidoConEntrega.id, 'Start', 'Reparto');
asegurar.equal(despachado.delivery.status, 'OnTheWay');
asegurar.equal(despachado.delivery.assignee, 'Reparto');
asegurar.equal((await CambiarEstado(pedidoConEntrega.id, 'Complete')).delivery.status, 'Delivered');
await CambiarEstado(pedidoConEntrega.id, 'Complete');
const lineaEntregada = (await Consultar('/orders/' + pedidoConEntrega.id)).lines[0];
asegurar.equal(lineaEntregada.unitPrice, 2000);
asegurar.equal(lineaEntregada.costoUnitario, 1100);

const imposible = await Enviar('/orders', 'POST', {
  ...solicitudPedido, confirmationKey: randomUUID(), items: [{ productId: producto.id, quantity: 1 }, { productId: extra.id, quantity: 2 }],
});
asegurar.equal(imposible.status, 409);
asegurar.equal((await ConsultarInventario(producto.id)).available, 9);

const competidores = await Promise.all([1, 2].map(() => Enviar('/orders', 'POST', {
  ...solicitudPedido, confirmationKey: randomUUID(), delivery: null,
  items: [{ productId: producto.id, quantity: 1 }, { productId: extra.id, quantity: 1 }],
})));
asegurar.deepEqual(competidores.map(resultado => resultado.status).sort(), [200, 409]);
const retiro = await competidores.find(resultado => resultado.ok).json();
asegurar.equal(retiro.total, 6000);
asegurar.equal(retiro.lines.find(linea => linea.productId === producto.id).costoUnitario, 1400);
asegurar.equal(retiro.delivery, null);
await CambiarEstado(retiro.id, 'Prepare');
asegurar.equal((await Enviar('/orders/' + retiro.id + '/status', 'POST', { action: 'Complete' })).status, 409);
await CambiarEstado(retiro.id, 'MarkReady');
await CambiarEstado(retiro.id, 'Complete');
asegurar.equal((await Consultar(rutaReporte)).summary.sales, ventasIniciales + 10000);
asegurar.equal((await Consultar('/customers/' + cliente.id)).totalPurchases, 10000);
const csv = await (await Enviar('/reports/csv?from=' + hoy + '&to=' + hoy)).text();
asegurar.ok(csv.includes(pedidoConEntrega.id + ',' + hoy));
asegurar.ok(!csv.includes('\n' + pedido.id + ',' + hoy));

// Capacidad por franja con confirmaciones simultáneas: ninguna entrega aceptada debe quedar sin ruta.
const clienteCapacidad = await Consultar('/customers', 'POST', {
  name: 'Capacidad ' + sufijo, email: 'cap' + sufijo + '@example.test', phone: '8888-0456', address: 'Cartago',
});
const productoCapacidad = await Consultar('/products', 'POST', {
  name: 'Capacidad de prueba ' + sufijo, category: 'Pruebas', price: 1000, minimumStock: 1, costoUnitario: 500,
});
await Consultar('/products/' + productoCapacidad.id + '/lots', 'POST', { quantity: 500, receivedOn: hoy });
const fechaCapacidad = new Date(Date.now() - 6 * 3600000 + 25 * 86400000).toISOString().slice(0, 10);
const intentos = await Promise.all(Array.from({ length: 40 }, () => Enviar('/orders', 'POST', {
  confirmationKey: randomUUID(), customerId: clienteCapacidad.id, channel: 'Local',
  items: [{ productId: productoCapacidad.id, quantity: 1 }],
  delivery: { address: 'Cartago', scheduledOn: fechaCapacidad, latitud: 9.80, longitud: -83.85, franja: 'tarde' },
})));
const aceptados = intentos.filter(respuesta => respuesta.ok).length;
asegurar.ok(aceptados > 0 && aceptados < 40, 'La franja debe aceptar algunas entregas y rechazar el resto: ' + aceptados);
for (const respuesta of intentos.filter(respuesta => !respuesta.ok)) asegurar.equal(respuesta.status, 409);
const propuestaCapacidad = await Consultar('/deliveries/routes', 'POST', {
  fecha: fechaCapacidad, franja: 'tarde', vehiculos: ['Carro', 'Motocicleta'],
});
asegurar.equal(propuestaCapacidad.sinRuta.length, 0, 'Toda entrega aceptada debe tener ruta');

const pronostico = await Consultar('/forecast?days=7');
asegurar.equal(pronostico.horizon, 7);
asegurar.equal(pronostico.items.find(elemento => elemento.productId === producto.id).estimate, null);
await Consultar('/logout', 'POST');
cookie = '';
asegurar.equal((await Enviar('/orders')).status, 401);
console.log('Flujo HTTP con PostgreSQL correcto. Los registros de prueba quedan en la base.');

