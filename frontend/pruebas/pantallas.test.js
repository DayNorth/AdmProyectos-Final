import assert from 'node:assert/strict';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';
import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { createServer } from 'vite';

test('renderiza la navegación y los paneles principales de las ocho pantallas', async () => {
  const servidor = await createServer({
    root: fileURLToPath(new URL('../', import.meta.url)),
    server: { middlewareMode: true, ws: false, watch: null },
    appType: 'custom',
    plugins: [{
      name: 'respuestas-de-prueba',
      enforce: 'pre',
      load(id) {
        if (id.replaceAll('\\', '/').endsWith('/src/Servicios/useConsulta.js'))
          return "export function useConsulta(ruta) { return { datos: globalThis.datosPetalo[ruta.split('?')[0]] }; }";
      },
    }],
  });

  try {
    const [{ EspacioTrabajo }, { Acceso }, { Hoy }] = await Promise.all([
      servidor.ssrLoadModule('/src/Aplicacion/EspacioTrabajo.jsx'),
      servidor.ssrLoadModule('/src/Aplicacion/Acceso.jsx'),
      servidor.ssrLoadModule('/src/Compartido/Formato/Hoy.js'),
    ]);
    const fecha = Hoy();
    const cliente = { id: 1, nombre: 'Laura Rojas', correo: 'laura@example.test', telefono: '8888-0100', direccion: 'San José' };
    const producto = { id: 1, nombre: 'Rosas rojas', categoria: 'Flores de corte', stockMinimo: 10, precio: 2000 };
    const existencia = { producto, disponible: 8, estado: 'Stock bajo' };
    const pedido = {
      id: 1, cliente, fechaPedido: fecha, estado: 'Entregado', total: 12000, lineas: [{ producto, cantidad: 6 }],
      entrega: { direccion: cliente.direccion, fechaProgramada: fecha, horaProgramada: '10:30:00', responsable: 'Sofía', estado: 'Entregado' },
    };
    const ventas = {
      ventas: 12000, pedidos: 1, ticketPromedio: 12000,
      costoVentas: 7200, margenBruto: 4800, porcentajeMargenBruto: 40, lineasSinCosto: 0, incluyeCostosSimulados: true,
      porSemana: [{ semana: fecha, ventas: 12000 }], porCategoria: [{ categoria: producto.categoria, ventas: 12000 }],
      porProducto: [{ productoId: 1, producto: producto.nombre, cantidad: 6, ventas: 12000 }],
    };
    globalThis.datosPetalo = {
      '/panel': {
        pedidos: 1, productosDisponibles: 1, alertas: [existencia], ventas,
        porEstado: [{ estado: 'Entregado', cantidadPedidos: 1 }], pedidosRecientes: [pedido],
      },
      '/pedidos': [pedido],
      '/inventario': [existencia],
      '/clientes/actividad': [{ cliente, pedidos: 1, comprasRecientes: 1, importeReciente: 12000 }],
      '/entregas': [pedido],
      '/pronosticos': { corte: fecha, inicio: fecha, horizonte: 7, elementos: [] },
      '/reportes': { resumen: ventas },
      '/reportes/operacion': { entregasRealizadas: 5, entregasConHorario: 4, entregasATiempo: 3, rutasComparadas: 1,
        minutosAhorrados: 29, kilometrosAhorrados: 14.3, litrosAhorrados: 1.2, unidadesMermadas: 6, unidadesRecibidas: 40,
        unidadesMermadasAnterior: 8, unidadesRecibidasAnterior: 40 },
      '/entregas/jornada': { franjas: [{ codigo: 'tarde', nombre: 'Tarde', inicio: '14:15:00', fin: '17:00:00' }] },
      '/reparto/ruta': { vehiculo: 'Carro', otrasEnCamino: [], express: [
        { pedidoId: 5, cliente: 'Juan Paz', direccion: 'Oreamuno', estado: 'Entregado' },
      ], paradas: [
        { pedidoId: 2, cliente: 'Ana Mora', direccion: 'Cartago', estado: 'Entregado', llegadaEstimada: '14:20:00' },
        { pedidoId: 3, cliente: 'Luis Soto', direccion: 'Paraíso', estado: 'EnCamino' },
        { pedidoId: 4, cliente: 'Eva Ruiz', direccion: 'Tejar', estado: 'ListoParaEntrega' },
      ] },
    };
    globalThis.window = { location: { hash: '' } };

    const acceso = renderToStaticMarkup(createElement(Acceso));
    assert.match(acceso, /Bienvenido a Pétalo Verde/);
    assert.match(acceso, /name="correo"/);
    assert.match(acceso, /name="recordarme"/);

    const pantallas = [
      ['inicio', 'Inicio', /Requiere atención.*Stock bajo.*Resumen de ventas.*Estado de pedidos.*Pedidos recientes/],
      ['pedidos', 'Pedidos', /Buscar pedido.*Estado.*Total.*Pedidos este mes/],
      ['inventario', 'Inventario', /Bajo mínimo.*Ver lotes.*Productos registrados/],
      ['clientes', 'Clientes', /Buscar cliente.*Teléfono.*Clientes activos.*Compras por cliente/],
      ['entregas', 'Entregas', /Filtrar por estado.*1 entrega hoy.*Sin franja asignada.*Completada/],
      ['pronosticos', 'Pronósticos', /Qué reponer en los próximos 7 días.*Demanda prevista.*Mayor demanda/],
      ['reportes', 'Reportes', /reportes\/csv\?desde=.*Exportar CSV.*Tiempo ahorrado.*29 min.*Combustible ahorrado.*Merma reducida.*25%.*3 de 4.*Margen bruto.*40% de las ventas · Incluye costos simulados.*Ventas por categoría.*Productos con mayores ingresos/],
    ];
    for (const [ruta, titulo, contenido] of pantallas) {
      window.location.hash = '#/' + ruta;
      const vista = renderToStaticMarkup(createElement(EspacioTrabajo, { sesion: { correo: 'personal@example.test' } }));
      assert.ok(vista.includes('<h1>' + titulo + '</h1>'), ruta);
      assert.ok(vista.includes('href="#/' + ruta + '" aria-current="page"'), ruta);
      assert.match(vista, /Buscar pedidos, clientes o productos/);
      assert.match(vista, contenido);
    }

    const { DescribirMerma } = await servidor.ssrLoadModule('/src/Modulos/Reportes/Reportes.jsx');
    assert.deepEqual(DescribirMerma({ unidadesMermadas: 3, unidadesRecibidas: 10, unidadesMermadasAnterior: 2, unidadesRecibidasAnterior: 10 }).slice(0, 2),
      ['Merma aumentó', '50%']);
    const { Reparto } = await servidor.ssrLoadModule('/src/Modulos/Reparto/Reparto.jsx');
    const reparto = renderToStaticMarkup(createElement(Reparto, { sesion: { vehiculo: 'Carro' } }));
    assert.match(reparto, /Confirmar regreso a bodega \(#5\).*Ruta propuesta.*Ana Mora.*llegada 14:20.*Marcar #3 como entregado.*Iniciar entrega #4/);
    assert.ok(!reparto.includes('#/pedidos/'), 'el repartidor no enlaza a pantallas del personal');
  } finally {
    delete globalThis.datosPetalo;
    delete globalThis.window;
    await servidor.close();
  }
});
