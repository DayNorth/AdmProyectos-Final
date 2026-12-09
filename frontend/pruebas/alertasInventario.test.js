import assert from 'node:assert/strict';
import { test } from 'node:test';
import { ActualizarAlertasInventario } from '../src/Aplicacion/ActualizarAlertasInventario.js';

test('avisa al detectar stock bajo, al empeorar y tras una reposición', () => {
  const producto = { id: 1, nombre: 'Peonías' };
  const disponible = { producto, estado: 'Disponible', disponible: 10 };
  const bajo = { producto, estado: 'Stock bajo', disponible: 9 };
  const critico = { producto, estado: 'Stock crítico', disponible: 2 };
  const inicial = { niveles: new Map(), avisos: [] };

  assert.deepEqual(ActualizarAlertasInventario(inicial, [disponible]).avisos, []);
  const primeraAlerta = ActualizarAlertasInventario(inicial, [bajo]);
  assert.deepEqual(primeraAlerta.avisos, [bajo]);
  const descartada = { ...primeraAlerta, avisos: [] };
  assert.deepEqual(ActualizarAlertasInventario(descartada, [bajo]).avisos, []);
  const agravada = ActualizarAlertasInventario(descartada, [critico]);
  assert.deepEqual(agravada.avisos, [critico]);
  const repuesta = ActualizarAlertasInventario(agravada, [disponible]);
  assert.deepEqual(repuesta.avisos, []);
  assert.deepEqual(ActualizarAlertasInventario(repuesta, [bajo]).avisos, [bajo]);
});
