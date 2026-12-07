import assert from 'node:assert/strict';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { createServer } from 'vite';
import { Hoy } from '../src/Compartido/Formato/Hoy.js';

test('muestra datos de planificación, paradas sugeridas y entregas excluidas', async () => {
  const servidor = await createServer({
    root: fileURLToPath(new URL('../', import.meta.url)),
    server: { middlewareMode: true, ws: false, watch: null },
    appType: 'custom',
  });
  try {
    const { PlanificacionRutas } = await servidor.ssrLoadModule('/src/Modulos/Entregas/PlanificacionRutas.jsx');
    const { ResultadoRutas } = await servidor.ssrLoadModule('/src/Modulos/Entregas/ResultadoRutas.jsx');
    const { MapaEsquematico } = await servidor.ssrLoadModule('/src/Modulos/Entregas/MapaEsquematico.jsx');
    const fecha = Hoy();
    const pedidos = [
      { id: 5, cliente: { nombre: 'Laura' }, entrega: { fechaProgramada: fecha, estado: 'Pendiente', direccion: 'Cartago', horaProgramada: '08:10:00' } },
      { id: 6, cliente: { nombre: 'Cliente en camino' }, entrega: { fechaProgramada: fecha, estado: 'EnCamino' } },
    ];
    const panel = renderToStaticMarkup(createElement(PlanificacionRutas, { pedidos, fechaInicial: fecha, cargando: false }));
    assert.match(panel, /salen de la bodega y regresan al mismo punto/);
    assert.doesNotMatch(panel, /latitudDeposito|longitudDeposito/);
    assert.match(panel, /Hora de salida/);
    assert.match(panel, /Laura · Faltan datos/);
    assert.doesNotMatch(panel, /Cliente en camino/);

    const ruta = { vehiculo: 'Carro', salida: '08:00:00', regreso: '08:45:00', kilometros: 12, minutosViaje: 25, minutosDuracion: 45,
      paradas: [
        { pedidoId: 5, cliente: 'Laura', direccion: 'Cartago', inicioEntrega: '08:20:00', ventanaInicio: '08:10:00', ventanaFin: '08:40:00', latitud: 9.875, longitud: -83.91 },
        { pedidoId: 7, cliente: 'Marta', direccion: 'El Guarco', inicioEntrega: '08:35:00', ventanaInicio: '08:25:00', ventanaFin: '09:00:00', latitud: 9.855, longitud: -83.932 },
      ] };
    const resultado = {
      fecha, deposito: 'Bodega de demostración · Cartago', latitudDeposito: 9.864, longitudDeposito: -83.921, rutas: [ruta],
      rutasNormales: [{ ...ruta, regreso: '09:05:00', kilometros: 20, minutosViaje: 45, minutosDuracion: 65, paradas: ruta.paradas.toReversed() }],
      sinRutaNormal: [],
      sinRuta: [{ pedidoId: 8, cliente: 'Luis', motivo: 'Falta la ubicación o la franja horaria.' }],
    };
    const propuesta = renderToStaticMarkup(createElement(ResultadoRutas, { resultado }));
    assert.match(propuesta, /Ruta normal.*Ruta optimizada.*Tiempo de viaje estimado/);
    assert.match(propuesta, /20 min menos de viaje estimado/);
    assert.match(propuesta, /Bodega de demostración · Cartago/);
    assert.match(propuesta, /Mapa de recorridos estimados/);
    assert.match(propuesta, /Ruta normal · mapa interactivo/);
    assert.match(propuesta, /Ruta optimizada · mapa interactivo/);
    const respaldo = renderToStaticMarkup(createElement(MapaEsquematico, { resultado }));
    const trayectos = [...respaldo.matchAll(/<polyline[^>]* points="([^"]+)"/g)].map(([, puntos]) => puntos.split(' '));
    assert.equal(trayectos.length, 2);
    assert.equal(trayectos[0][0], trayectos[0].at(-1));
    assert.deepEqual(trayectos[0], trayectos[1].toReversed());
    assert.match(propuesta, /Carro.*Regreso estimado 08:45.*08:20.*Entregas sin ruta.*Falta la ubicación/);
    const sinComparar = renderToStaticMarkup(createElement(ResultadoRutas, { resultado: { ...resultado, rutasNormales: [] } }));
    assert.doesNotMatch(sinComparar, /menos de viaje estimado/);
  } finally {
    await servidor.close();
  }
});
