import assert from 'node:assert/strict';
import { mock, test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { JSDOM } from 'jsdom';
import { createServer } from 'vite';

const FRANJAS = [
  { codigo: 'manana', nombre: 'Mañana', inicio: '08:30:00', fin: '11:30:00' },
  { codigo: 'tarde', nombre: 'Tarde', inicio: '14:15:00', fin: '17:00:00' },
];
const FUTURO = '2999-01-01';

async function Preparar() {
  const { window } = new JSDOM('<!doctype html><div id="raiz"></div>', { url: 'http://localhost/' });
  Object.assign(globalThis, { window, document: window.document, Event: window.Event, FormData: window.FormData, HTMLElement: window.HTMLElement,
    IS_REACT_ACT_ENVIRONMENT: true });
  globalThis.recargas = [];
  globalThis.solicitudes = [];
  const datos = {
    '/customers': [{ id: 1, nombre: 'Ana', direccion: 'San José' }],
    '/inventory': [{ producto: { id: 1, nombre: 'Rosas', precio: 1000, stockMinimo: 1 }, disponible: 5, estado: 'Disponible', lotes: [] }],
    '/deliveries/schedule': { franjas: FRANJAS, vehiculos: ['Carro'] },
    disponibilidad: { franjas: [{ codigo: 'manana', llena: true }, { codigo: 'tarde', llena: false }] },
  };
  globalThis.datosConsulta = ruta => ruta?.startsWith('/deliveries/availability') ? datos.disponibilidad : datos[ruta];
  const servidor = await createServer({
    root: fileURLToPath(new URL('../', import.meta.url)),
    server: { middlewareMode: true, ws: false, watch: null }, appType: 'custom',
    plugins: [{ name: 'simulacros', enforce: 'pre', load(id) {
      const ruta = id.replaceAll('\\', '/');
      if (ruta.endsWith('/src/Servicios/useConsulta.js')) return `
        export function useConsulta(ruta) {
          return { datos: globalThis.datosConsulta(ruta), Recargar: () => globalThis.recargas.push(ruta) };
        }`;
      if (ruta.endsWith('/src/Servicios/Solicitar.js')) return `
        export async function Solicitar(ruta) {
          globalThis.solicitudes.push(ruta);
          throw new Error('La franja Tarde ya no tiene capacidad');
        }`;
      if (ruta.endsWith('/src/Modulos/Entregas/SelectorUbicacion.jsx')) return `
        export function SelectorUbicacion() {
          return <><input type="hidden" name="latitud" value="9.9" /><input type="hidden" name="longitud" value="-84" /></>;
        }`;
    } }],
  });
  const { NuevoPedido } = await servidor.ssrLoadModule('/src/Modulos/Pedidos/NuevoPedido.jsx');
  const { createElement } = await import('react');
  const { act } = await import('react');
  const { createRoot } = await import('react-dom/client');
  const raiz = createRoot(document.getElementById('raiz'));
  await act(async () => raiz.render(createElement(NuevoPedido, { parametros: new URLSearchParams() })));
  return { servidor, raiz, act };
}

async function Cambiar(act, elemento, valor) {
  const prototipo = Object.getPrototypeOf(elemento);
  Object.getOwnPropertyDescriptor(prototipo, 'value').set.call(elemento, valor);
  await act(async () => { elemento.dispatchEvent(new window.Event(elemento.tagName === 'SELECT' ? 'change' : 'input', { bubbles: true })); });
}

async function PrepararEnvio({ act }) {
  const [cliente, , modalidad] = document.querySelectorAll('form select');
  await Cambiar(act, cliente, '1');
  await Cambiar(act, modalidad, 'envio');
  await Cambiar(act, document.querySelector('input[name=fechaProgramada]'), FUTURO);
}

test('refresca la disponibilidad cada 60 segundos y deshabilita la franja llena', async () => {
  mock.timers.enable({ apis: ['setInterval'] });
  const { servidor, raiz, act } = await Preparar();
  try {
    await PrepararEnvio({ act });
    const opciones = [...document.querySelectorAll('select[name=franja] option')];
    assert.equal(opciones.find(opcion => opcion.value === 'manana').disabled, true);
    assert.match(opciones.find(opcion => opcion.value === 'manana').textContent, /sin cupo/);
    assert.equal(opciones.find(opcion => opcion.value === 'tarde').disabled, false);
    const antes = globalThis.recargas.length;
    await act(async () => mock.timers.tick(60000));
    assert.equal(globalThis.recargas.length, antes + 1);
    assert.match(globalThis.recargas.at(-1), /^\/deliveries\/availability\?date=2999-01-01$/);
  } finally {
    await act(async () => raiz.unmount());
    mock.timers.reset();
    await servidor.close();
  }
});

test('recarga la disponibilidad cuando el servidor rechaza la confirmación', async () => {
  const { servidor, raiz, act } = await Preparar();
  try {
    await PrepararEnvio({ act });
    await Cambiar(act, document.querySelector('select[name^=producto-]'), '1');
    await Cambiar(act, document.querySelector('input[name=direccion]'), 'Cartago');
    const antes = globalThis.recargas.length;
    await act(async () => {
      document.querySelector('form').dispatchEvent(new window.Event('submit', { bubbles: true, cancelable: true }));
    });
    assert.deepEqual(globalThis.solicitudes, ['/orders']);
    assert.equal(globalThis.recargas.length, antes + 1);
    assert.match(document.querySelector('[role=alert]').textContent, /ya no tiene capacidad/);
  } finally {
    await act(async () => raiz.unmount());
    await servidor.close();
  }
});
