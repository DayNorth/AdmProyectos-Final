import assert from 'node:assert/strict';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { createServer } from 'vite';

const manana = { codigo: 'manana', inicio: '08:30:00', fin: '11:30:00' };
const tarde = { codigo: 'tarde', inicio: '14:15:00', fin: '17:00:00' };
const mediodiaCostaRica = new Date('2026-12-06T18:00:00Z');
const llena = { franjas: [{ codigo: 'manana', llena: false }, { codigo: 'tarde', llena: true }] };
const futuro = '2999-01-01';

test('MotivoFranja distingue franjas cerradas, llenas y la ya registrada', async () => {
  const servidor = await createServer({
    root: fileURLToPath(new URL('../', import.meta.url)),
    server: { middlewareMode: true, ws: false, watch: null }, appType: 'custom',
  });
  try {
    const { MotivoFranja } = await servidor.ssrLoadModule('/src/Modulos/Entregas/FranjaEntrega.js');
    const { Hoy } = await servidor.ssrLoadModule('/src/Compartido/Formato/Hoy.js');
    const dia = Hoy();
    assert.equal(MotivoFranja(manana, { fecha: dia, ahora: mediodiaCostaRica }), 'cerrada');
    assert.equal(MotivoFranja(tarde, { fecha: dia, ahora: mediodiaCostaRica }), null);
    assert.equal(MotivoFranja(tarde, { fecha: futuro, estadoFranjas: llena }), 'llena');
    assert.equal(MotivoFranja(manana, { fecha: futuro, estadoFranjas: llena }), null);
    assert.equal(MotivoFranja(tarde, { fecha: futuro, estadoFranjas: null }), null);
    assert.equal(MotivoFranja(tarde, { fecha: futuro, estadoFranjas: llena, franjaActual: 'tarde' }), null);
    assert.equal(MotivoFranja(manana, { fecha: dia, franjaActual: 'manana', ahora: mediodiaCostaRica }), null);
  } finally {
    await servidor.close();
  }
});
