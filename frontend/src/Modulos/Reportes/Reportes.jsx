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
import { FormatearMinutos } from '../Entregas/ResultadoRutas';

export function Reportes() {
  const [periodo, establecerPeriodo] = useState(PeriodoActual);
  const filtros = new URLSearchParams({ desde: periodo.desde, hasta: periodo.hasta }).toString();
  const consulta = useConsulta('/reportes?' + filtros);
  const operacion = useConsulta('/reportes/operacion?' + filtros);

  return <>
    <TituloPagina titulo="Reportes" descripcion="Analizá las ventas, el reparto y la merma de Pétalo Verde.">
      <div className="acciones">
        <SelectorPeriodo periodo={periodo} alAplicar={establecerPeriodo} />
        {consulta.datos && <a className="boton" href={'/api/reportes/csv?' + filtros}>Exportar CSV</a>}
      </div>
    </TituloPagina>
    <section aria-label="Reparto y merma">
      <h2>Reparto y merma</h2>
      <VistaConsulta consulta={operacion}>{datos => <>
        <Indicadores entradas={[
          ['Tiempo ahorrado', datos.rutasComparadas ? FormatearMinutos(datos.minutosAhorrados) : '—',
            datos.rutasComparadas ? 'Viaje estimado frente a la ruta normal' : 'Sin rutas para comparar', '◷'],
          ['Combustible ahorrado', datos.rutasComparadas ? FormatearNumero(datos.litrosAhorrados) + ' L' : '—',
            datos.rutasComparadas ? FormatearNumero(datos.kilometrosAhorrados) + ' km menos · estimado' : 'Sin rutas para comparar', '⛽'],
          [...DescribirMerma(datos), '❀'],
          ['Entregas a tiempo', datos.entregasATiempo + ' de ' + datos.entregasConHorario,
            FormatearNumero(datos.entregasRealizadas) + ' realizadas en total', '✓'],
        ]} />
        <p><small>Ahorro calculado sobre las entregas programadas con ubicación, suponiendo 12 km/L en carro y 40 km/L en motocicleta.
          Puntualidad: entregadas antes del cierre de su franja; Express no cuenta.</small></p>
      </>}</VistaConsulta>
    </section>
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
      <div>
        <section className="panel"><div className="encabezado-seccion"><div><h2>Productos con mayores ingresos</h2><small>Clasificación por ingresos reconocidos</small></div></div>
          {resumen.porProducto?.length ? <ol className="ranking-ventas">{resumen.porProducto.slice(0, 5).map(producto =>
            <li key={producto.productoId}><div><strong>{producto.producto}</strong><small>{FormatearNumero(producto.cantidad)} uds.</small></div>
              <strong>{FormatearMoneda(producto.ventas)}</strong></li>,
          )}</ol> : <SinResultados>Sin productos vendidos en el período.</SinResultados>}
        </section>
      </div>
    </>}</VistaConsulta>
  </>;
}

// Merma = flores descartadas sobre recibidas, comparada con el período anterior de igual duración.
export function DescribirMerma({ unidadesMermadas, unidadesRecibidas, unidadesMermadasAnterior, unidadesRecibidasAnterior }) {
  const tasa = unidadesRecibidas ? unidadesMermadas / unidadesRecibidas : null;
  const anterior = unidadesRecibidasAnterior ? unidadesMermadasAnterior / unidadesRecibidasAnterior : null;
  const detalle = FormatearNumero(unidadesMermadas) + ' de ' + FormatearNumero(unidadesRecibidas) + ' flores descartadas';
  if (tasa === null || !anterior)
    return ['Merma', tasa === null ? '—' : FormatearNumero(100 * tasa) + '%', detalle + ' · sin período anterior para comparar'];

  const cambio = FormatearNumero(100 * Math.abs(anterior - tasa) / anterior) + '%';
  return [tasa > anterior ? 'Merma aumentó' : 'Merma reducida', cambio,
    'Ahora ' + FormatearNumero(100 * tasa) + '%, antes ' + FormatearNumero(100 * anterior) + '% · ' + detalle];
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
