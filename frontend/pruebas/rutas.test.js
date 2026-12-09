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
    plugins: [{ name: 'horario-de-prueba', enforce: 'pre', load(id) {
      if (id.replaceAll('\\', '/').endsWith('/src/Servicios/useConsulta.js')) return `
        export function useConsulta() { if (globalThis.horarioPetaloPendiente) return {}; return { datos: { franjas: [
          { codigo: 'manana', nombre: 'Mañana', inicio: '08:30:00', fin: '11:30:00' },
          { codigo: 'mediodia', nombre: 'Mediodía', inicio: '11:30:00', fin: '14:15:00' },
          { codigo: 'tarde', nombre: 'Tarde', inicio: '14:15:00', fin: '17:00:00' },
        ], vehiculos: ['Carro', 'Motocicleta'] } }; }`;
    } }],
  });
  try {
    const { PlanificacionRutas } = await servidor.ssrLoadModule('/src/Modulos/Entregas/PlanificacionRutas.jsx');
    const { ResultadoRutas } = await servidor.ssrLoadModule('/src/Modulos/Entregas/ResultadoRutas.jsx');
    const { MapaEsquematico } = await servidor.ssrLoadModule('/src/Modulos/Entregas/MapaEsquematico.jsx');
    const { CamposPlanificacionEntrega, LeerPlanificacionEntrega, useFranjaEntrega } = await servidor.ssrLoadModule('/src/Modulos/Entregas/CamposPlanificacionEntrega.jsx');
    function CamposDePedido() {
      return createElement(CamposPlanificacionEntrega, { seleccionFranja: useFranjaEntrega({ fecha: '2099-12-09' }) });
    }
    const fecha = Hoy();
    const pedidos = [
      { id: 5, cliente: { nombre: 'Laura' }, entrega: { fechaProgramada: fecha, estado: 'Pendiente', direccion: 'Cartago', horaProgramada: '08:10:00' } },
      { id: 6, cliente: { nombre: 'Cliente en camino' }, entrega: { fechaProgramada: fecha, estado: 'EnCamino' } },
    ];
    const panel = renderToStaticMarkup(createElement(PlanificacionRutas, { pedidos, fecha, cargando: false }));
    assert.match(panel, /Optimizar ruta/);
    assert.doesNotMatch(panel, /latitudDeposito|longitudDeposito/);
    const controles = panel.match(/<form>.*?<\/form>/)?.[0];
    assert.deepEqual([...controles.matchAll(/<option[^>]*>([^<]+)<\/option>/g)].map(([, opcion]) => opcion),
      ['Mañana', 'Mediodía', 'Tarde']);
    assert.equal([...controles.matchAll(/<select\b/g)].length, 1);
    assert.match(controles, /<select name="franja"/);
    assert.doesNotMatch(controles, /<input\b|\d{2}:\d{2}|Vehículos/);
    assert.doesNotMatch(panel, /Express · despacho directo/);
    assert.match(panel, /Laura · Completar datos/);
    assert.match(panel, /En camino · 1.*Cliente en camino/);
    const campos = renderToStaticMarkup(createElement(CamposDePedido));
    assert.match(campos, /Franja de entrega.*Express · despacho directo.*Mapa para marcar la entrega/);
    assert.match(campos, /<option value="manana" selected="">Mañana/);
    globalThis.horarioPetaloPendiente = true;
    const cargando = renderToStaticMarkup(createElement(CamposDePedido));
    delete globalThis.horarioPetaloPendiente;
    assert.match(cargando, /<select name="franja" required=""><option value="" disabled="" selected="">Horario pendiente de cargar/);
    const formulario = new FormData();
    assert.throws(() => LeerPlanificacionEntrega(formulario), /Marcá la ubicación/);
    formulario.set('latitud', '9.875');
    formulario.set('longitud', '-83.91');
    assert.deepEqual(LeerPlanificacionEntrega(formulario, 'manana'), {
      latitud: 9.875, longitud: -83.91, franja: 'manana',
    });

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
    const propuesta = renderToStaticMarkup(createElement(ResultadoRutas, { resultado, enCamino: [pedidos[1]], comparacionAbierta: true }));
    assert.match(propuesta, /Ruta propuesta.*No entran en esta ruta · 1.*Falta la ubicación.*Carro.*comparación de recorridos.*Ruta normal.*En camino · 1.*Cliente en camino/);
    assert.match(propuesta, /comparación de recorridos.*Ruta normal.*Ruta optimizada.*Tiempo de viaje estimado/);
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
    assert.match(propuesta, /2 entregas<\/strong> en 1 vehículo.*regreso a las 08:45.*Carro.*Sale 08:00 · regresa 08:45.*08:20.*comparación de recorridos/);
    const sinComparar = renderToStaticMarkup(createElement(ResultadoRutas, { resultado: { ...resultado, rutasNormales: [] } }));
    assert.doesNotMatch(sinComparar, /menos de viaje estimado/);
    const soloSeguimiento = renderToStaticMarkup(createElement(ResultadoRutas, {
      resultado: { ...resultado, rutas: [], rutasNormales: [], sinRuta: [] }, enCamino: [pedidos[1]],
    }));
    assert.match(soloSeguimiento, /No hay recorridos nuevos.*Cliente en camino/);
    assert.doesNotMatch(soloSeguimiento, /Tiempo de viaje estimado/);
  } finally {
    delete globalThis.horarioPetaloPendiente;
    await servidor.close();
  }
});
