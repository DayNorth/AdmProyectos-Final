import assert from 'node:assert/strict';
import { test } from 'node:test';
import { MontarMapas } from '../src/Modulos/Entregas/MontarMapas.js';

test('Leaflet dibuja ambos recorridos y sincroniza los encuadres', () => {
  const ventanas = [];
  const lineas = [];
  const teselas = [];
  const marcadores = [];
  const documento = { createElement: () => ({ style: {}, append() {} }) };
  const leaflet = {
    map(contenedor) {
      const eventos = new Map();
      const vista = {
        contenedor, eventos, zoom: 0, centro: null, eliminada: false,
        attributionControl: { setPrefix(prefijo) { vista.prefijo = prefijo; } },
        getBoundsZoom: () => 15,
        setView(centro, zoom) {
          this.centro = centro;
          this.zoom = zoom;
          eventos.get('moveend')?.();
        },
        getCenter() { return this.centro; },
        getZoom() { return this.zoom; },
        on(evento, callback) { eventos.set(evento, callback); },
        remove() { this.eliminada = true; },
      };
      ventanas.push(vista);
      return vista;
    },
    latLngBounds(puntos) {
      assert.equal(puntos.length, 5);
      return { getCenter: () => [9.86, -83.92] };
    },
    tileLayer(url, opciones) {
      const capa = { url, opciones, on() { return this; }, addTo() { teselas.push(this); } };
      return capa;
    },
    control: { scale: () => ({ addTo() {} }) },
    polyline(puntos, opciones) {
      return { addTo: () => lineas.push({ puntos, opciones }) };
    },
    divIcon: opciones => opciones,
    marker(punto, opciones) {
      return { addTo() { marcadores.push({ punto, opciones }); return this; }, bindPopup() {} };
    },
  };
  const bodega = { latitud: 9.864, longitud: -83.921 };
  const oeste = { pedidoId: 1, direccion: 'Oeste', latitud: 9.874, longitud: -83.94 };
  const este = { pedidoId: 2, direccion: 'Este', latitud: 9.850, longitud: -83.89 };
  const modos = [
    { rutas: [{ vehiculo: 'Carro', paradas: [oeste, este] }], discontinua: true },
    { rutas: [{ vehiculo: 'Carro', paradas: [este, oeste] }], discontinua: false },
  ];
  const desmontar = MontarMapas(leaflet, [{ ownerDocument: documento }, { ownerDocument: documento }],
    modos, bodega, 'Bodega', ['Carro'], () => {});

  assert.deepEqual(lineas[0].puntos, lineas[1].puntos.toReversed());
  assert.deepEqual(lineas[0].puntos[0], [9.864, -83.921]);
  assert.equal(lineas[0].opciones.dashArray, '8 6');
  assert.equal(lineas[1].opciones.dashArray, undefined);
  assert.equal(ventanas[0].getZoom(), 15);
  assert.ok(ventanas.every(ventana => ventana.prefijo === '<a href="https://leafletjs.com/">Leaflet</a>'));
  assert.ok(teselas.every(capa => capa.url === 'https://tile.openstreetmap.org/{z}/{x}/{y}.png'
    && capa.opciones.attribution.includes('OpenStreetMap')));
  assert.equal(marcadores.filter(marca => marca.opciones.icon.html.textContent === 'B').length, 2);
  assert.equal(marcadores.filter(marca => marca.opciones.icon.html.textContent === '1').length, 2);

  ventanas[1].setView([9.89, -83.91], 16);
  assert.deepEqual(ventanas[0].getCenter(), [9.89, -83.91]);
  assert.equal(ventanas[0].getZoom(), 16);

  desmontar();
  assert.ok(ventanas.every(ventana => ventana.eliminada));
});
