import assert from 'node:assert/strict';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { createServer } from 'vite';

test('renderiza los cuatro indicadores, el ranking, las recomendaciones y el detalle', async () => {
  const servidor = await createServer({
    root: fileURLToPath(new URL('../', import.meta.url)),
    server: { middlewareMode: true, ws: false, watch: null },
    appType: 'custom',
  });
  try {
    const { PanelPronosticos } = await servidor.ssrLoadModule('/src/Modulos/Pronosticos/PanelPronosticos.jsx');
    const datos = {
      corte: '2026-11-30', inicio: '2026-12-28', horizonte: 7,
      elementos: [
        {
          productoId: 1, producto: 'Rosas rojas', disponible: 12, estimacion: 38, reposicion: 26, valorEstimado: 66500,
          historial: [{ semana: '2025-12-29', cantidad: 44, origen: 'Histórico simulado' }],
          proyecciones: [{ semana: '2026-12-28', cantidad: 38, metodo: 'Fin de año · 2 temporadas comparables' }],
          semanasEvaluadas: 4, errorAbsolutoMedio: 3, errorUltimaSemana: 4,
        },
      ],
    };
    const vista = renderToStaticMarkup(createElement(PanelPronosticos, { datos, productoId: '' }));

    assert.equal((vista.match(/class="indicador"/g) || []).length, 4);
    assert.match(vista, /Ventas proyectadas/);
    assert.match(vista, /Qué reponer en los próximos 7 días.*Demanda prevista.*Mayor demanda/);
    assert.match(vista, /role="img"/);
    assert.match(vista, /aria-pressed="true"/);
    assert.match(vista, /Reponer 26 uds\./);
    assert.match(vista, /Fin de año · 2 temporadas comparables/);

    const vacia = renderToStaticMarkup(createElement(PanelPronosticos, { datos: { ...datos, elementos: [] } }));
    assert.match(vacia, /Sin productos para pronosticar/);
    assert.match(vacia, /Historial insuficiente para sugerir reposición/);
  } finally {
    await servidor.close();
  }
});
