import { useState } from 'react';
import { useConsulta } from '../../Servicios/useConsulta';
import { TituloPagina } from '../../Compartido/Componentes/TituloPagina';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { Indicadores } from '../../Compartido/Componentes/Indicadores';
import { PeriodoActual, SelectorPeriodo } from '../../Compartido/Componentes/SelectorPeriodo';
import { FormatearMoneda } from '../../Compartido/Formato/FormatearMoneda';
import { FormatearNumero } from '../../Compartido/Formato/FormatearNumero';
import { TendenciaVentas } from '../../Compartido/Componentes/TendenciaVentas';
import { GraficoAnillo } from '../../Compartido/Componentes/GraficoAnillo';
import { SinResultados } from '../../Compartido/Componentes/SinResultados';

export function Reportes() {
  const [periodo, establecerPeriodo] = useState(PeriodoActual);
  const filtros = new URLSearchParams({ from: periodo.desde, to: periodo.hasta }).toString();
  const consulta = useConsulta('/reports?' + filtros);
  const inventario = useConsulta('/inventory');

  return <>
    <TituloPagina titulo="Reportes" descripcion="Analizá las ventas y el inventario de Pétalo Verde.">
      <div className="acciones">
        <SelectorPeriodo periodo={periodo} alAplicar={establecerPeriodo} />
        {consulta.datos && <a className="boton" href={'/api/reports/csv?' + filtros}>Exportar CSV</a>}
      </div>
    </TituloPagina>
    <VistaConsulta consulta={consulta}>{({ resumen }) => <>
      <Indicadores entradas={[
        ['Ventas', FormatearMoneda(resumen.ventas), 'Total reconocido', '₡'],
        ['Pedidos', FormatearNumero(resumen.pedidos), 'Pedidos entregados', '▤'],
        ['Ticket promedio', FormatearMoneda(resumen.ticketPromedio), 'Por pedido entregado', '◇'],
        ['Margen bruto', FormatearMoneda(resumen.margenBruto), DescribirMargen(resumen), '▥'],
      ]} />
      <div className="resumen-columnas">
        <TendenciaVentas semanas={resumen.porSemana} />
        <GraficoAnillo titulo="Ventas por categoría" descripcion="Distribución de ingresos"
          centro={FormatearMoneda(resumen.ventas)} unidad="Total"
          segmentos={resumen.porCategoria.map(categoria => ({ etiqueta: categoria.categoria, valor: categoria.ventas }))}
          formatear={valor => FormatearNumero(100 * valor / resumen.ventas) + '%'} />
      </div>
      <div className="resumen-columnas">
        <section className="panel"><div className="encabezado-seccion"><div><h2>Productos más vendidos</h2><small>Clasificación por ingresos reconocidos</small></div></div>
          {resumen.porProducto?.length ? <ol className="ranking-ventas">{resumen.porProducto.slice(0, 5).map(producto =>
            <li key={producto.productoId}><div><strong>{producto.producto}</strong><small>{FormatearNumero(producto.cantidad)} uds.</small></div>
              <strong>{FormatearMoneda(producto.ventas)}</strong></li>,
          )}</ol> : <SinResultados>Sin productos vendidos en el período.</SinResultados>}
        </section>
        <section className="panel panel-salud">
          <div className="encabezado-seccion"><div><h2>Estado del inventario</h2><small>Existencias actuales del catálogo</small></div></div>
          <VistaConsulta consulta={inventario}>{productos => {
            const alertas = productos.filter(producto => producto.disponible < producto.producto.stockMinimo).length;
            return productos.length ? <>
              <strong className="salud-cifra">{FormatearNumero(100 * (productos.length - alertas) / productos.length)}%</strong>
              <p>Productos en el mínimo o por encima</p>
              <progress aria-label="Porcentaje de productos con stock suficiente" max={productos.length} value={productos.length - alertas} />
              <a href="#/inventario?alerta=1">{alertas} productos por debajo del mínimo</a>
            </> : <SinResultados>Sin productos registrados.</SinResultados>;
          }}</VistaConsulta>
        </section>
      </div>
    </>}</VistaConsulta>
  </>;
}

function DescribirMargen(resumen) {
  if (resumen.pedidos === 0) return 'Sin ventas en el período';
  if (resumen.lineasSinCosto > 0)
    return `${FormatearNumero(resumen.lineasSinCosto)} líneas sin costo histórico`;
  if (resumen.margenBruto == null) return 'Costo unitario histórico pendiente';

  const porcentaje = resumen.porcentajeMargenBruto == null
    ? 'Ventas sin importe'
    : FormatearNumero(resumen.porcentajeMargenBruto) + '% de las ventas';
  return porcentaje + (resumen.incluyeCostosSimulados ? ' · Incluye costos simulados' : '');
}
