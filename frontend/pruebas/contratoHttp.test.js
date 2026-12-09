import assert from 'node:assert/strict';
import { test } from 'node:test';
import { DecodificarRespuesta, EscribirCodigoEstado, LeerCodigoEstado } from '../src/Servicios/ContratoHttp.js';
import { CAMBIO_INVENTARIO, Solicitar } from '../src/Servicios/Solicitar.js';

test('envía los campos y códigos del contrato HTTP existente', async contexto => {
  const controlador = new AbortController();
  contexto.mock.method(globalThis, 'fetch', async (ruta, opciones) => {
    assert.equal(ruta, '/api/orders/12/status');
    assert.equal(opciones.method, 'POST');
    assert.equal(opciones.headers['X-Petalo-Request'], '1');
    assert.equal(opciones.signal, controlador.signal);
    assert.deepEqual(JSON.parse(opciones.body), { action: 'Complete' });
    return Response.json({ id: 12, status: 'Delivered', delivery: { assignee: 'Reparto' } });
  });

  const resultado = await Solicitar('/orders/12/status', {
    metodo: 'POST', cuerpo: { accion: 'Completar' }, senal: controlador.signal,
  });
  assert.deepEqual(resultado, { id: 12, estado: 'Entregado', entrega: { responsable: 'Reparto' } });
});

test('preserva el estado de inventario y permite leer enlaces de filtros existentes', () => {
  assert.deepEqual(DecodificarRespuesta([{ product: { name: 'Pendiente' }, status: 'Stock bajo' }]),
    [{ producto: { nombre: 'Pendiente' }, estado: 'Stock bajo' }]);
  assert.equal(LeerCodigoEstado('Preparing'), 'EnPreparacion');
  assert.equal(EscribirCodigoEstado('EnPreparacion'), 'Preparing');
  assert.equal(LeerCodigoEstado('Ready'), 'ListoParaEntrega');
  assert.equal(EscribirCodigoEstado('MarcarListo'), 'MarkReady');
});

test('revisa las alertas tras un pedido guardado y conserva el estado si la operación falla', async contexto => {
  globalThis.window = new EventTarget();
  contexto.after(() => { delete globalThis.window; });
  let cambios = 0;
  window.addEventListener(CAMBIO_INVENTARIO, () => cambios++);
  const peticion = contexto.mock.method(globalThis, 'fetch', async () => Response.json({ id: 12 }));

  await Solicitar('/orders', { metodo: 'POST', cuerpo: {} });
  assert.equal(cambios, 1);
  peticion.mock.mockImplementation(async () => Response.json({ detail: 'Existencias insuficientes' }, { status: 409 }));
  await assert.rejects(Solicitar('/orders', { metodo: 'POST', cuerpo: {} }), /Existencias insuficientes/);
  assert.equal(cambios, 1);
});
