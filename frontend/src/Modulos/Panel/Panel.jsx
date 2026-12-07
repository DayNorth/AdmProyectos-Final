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
import { EtiquetaEstado } from '../../Compartido/Componentes/EtiquetaEstado';
import { ETIQUETAS_ESTADO } from '../../Compartido/Componentes/ETIQUETAS_ESTADO';
import { SinResultados } from '../../Compartido/Componentes/SinResultados';
import { TablaPedidos } from '../Pedidos/TablaPedidos';

const ORDEN_ESTADOS = ['Entregado', 'EnPreparacion', 'EnCamino', 'Pendiente', 'Cancelado'];

export function Panel() {
  const [periodo, establecerPeriodo] = useState(PeriodoActual);
  const consulta = useConsulta('/dashboard?' + new URLSearchParams({ from: periodo.desde, to: periodo.hasta }));
  return <>
    <TituloPagina titulo="Dashboard" descripcion="Resumen de la operación de Pétalo Verde.">
      <SelectorPeriodo periodo={periodo} alAplicar={establecerPeriodo} />
    </TituloPagina>
    <VistaConsulta consulta={consulta}>{datos => <>
      <Indicadores entradas={[
        ['Total de pedidos', FormatearNumero(datos.pedidos), 'Todos los estados del período', '▤'],
        ['Productos disponibles', FormatearNumero(datos.productosDisponibles), 'Existencias actuales', '◇'],
        ['Alertas de inventario', FormatearNumero(datos.alertas.length), <a href="#/inventario?alerta=1">Revisar stock bajo</a>, '!'],
        ['Ventas', FormatearMoneda(datos.ventas.ventas), 'Pedidos entregados del período', '▥'],
      ]} />
      <div className="resumen-columnas">
        <TendenciaVentas semanas={datos.ventas.porSemana} titulo="Ventas" />
        <GraficoAnillo titulo="Estado de pedidos" descripcion="Distribución del período" centro={FormatearNumero(datos.pedidos)}
          unidad="Pedidos" segmentos={ORDEN_ESTADOS.map(estado => ({
            etiqueta: ETIQUETAS_ESTADO[estado],
            valor: datos.porEstado.find(elemento => elemento.estado === estado)?.cantidadPedidos ?? 0,
          }))} />
      </div>
      <div className="resumen-columnas">
        <section className="panel">
          <div className="encabezado-seccion"><div><h2>Pedidos recientes</h2><small>Últimos pedidos registrados en el período</small></div><a href="#/pedidos">Ver todos</a></div>
          <TablaPedidos pedidos={datos.pedidosRecientes} busqueda="origen=dashboard" compacta />
        </section>
        <section className="panel">
          <div className="encabezado-seccion"><div><h2>Stock bajo</h2><small>Productos que requieren atención</small></div><a href="#/inventario?alerta=1">Ver inventario</a></div>
          {datos.alertas.length ? <ul className="lista-resumen">{datos.alertas.slice(0, 5).map(elemento => <li key={elemento.producto.id}>
            <a href={'#/inventario?alerta=1&q=' + encodeURIComponent(elemento.producto.nombre)}>{elemento.producto.nombre}</a>
            <EtiquetaEstado estado={elemento.estado} />
            <small>{elemento.disponible} disponibles · mínimo {elemento.producto.stockMinimo}</small>
          </li>)}</ul> : <SinResultados>Sin alertas de inventario.</SinResultados>}
        </section>
      </div>
    </>}</VistaConsulta>
  </>;
}
