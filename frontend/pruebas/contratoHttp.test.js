import assert from 'node:assert/strict';
import { test } from 'node:test';
import { CAMBIO_INVENTARIO, Solicitar } from '../src/Servicios/Solicitar.js';

test('envía y recibe el contrato HTTP en español sin traducirlo', async contexto => {
  const controlador = new AbortController();
  const cuerpo = { id: 12, estado: 'Entregado', entrega: { responsable: 'Reparto' } };
  contexto.mock.method(globalThis, 'fetch', async (ruta, opciones) => {
    assert.equal(ruta, '/api/pedidos/12/estado');
    assert.equal(opciones.method, 'POST');
    assert.equal(opciones.headers['X-Petalo-Solicitud'], '1');
    assert.equal(opciones.signal, controlador.signal);
    assert.deepEqual(JSON.parse(opciones.body), { accion: 'Completar' });
    return Response.json(cuerpo);
  });

  const resultado = await Solicitar('/pedidos/12/estado', {
    metodo: 'POST', cuerpo: { accion: 'Completar' }, senal: controlador.signal,
  });
  assert.deepEqual(resultado, cuerpo);
});

test('revisa las alertas tras un pedido guardado y conserva el estado si la operación falla', async contexto => {
  globalThis.window = new EventTarget();
  contexto.after(() => { delete globalThis.window; });
  let cambios = 0;
  window.addEventListener(CAMBIO_INVENTARIO, () => cambios++);
  const peticion = contexto.mock.method(globalThis, 'fetch', async () => Response.json({ id: 12 }));

  await Solicitar('/pedidos', { metodo: 'POST', cuerpo: {} });
  assert.equal(cambios, 1);
  peticion.mock.mockImplementation(async () => Response.json({ detail: 'Existencias insuficientes' }, { status: 409 }));
  await assert.rejects(Solicitar('/pedidos', { metodo: 'POST', cuerpo: {} }), /Existencias insuficientes/);
  assert.equal(cambios, 1);
});
