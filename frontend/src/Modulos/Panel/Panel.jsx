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
import { EscribirCodigoEstado } from '../../Servicios/ContratoHttp';
import { TablaPedidos } from '../Pedidos/TablaPedidos';

const ORDEN_ESTADOS = ['Entregado', 'ListoParaEntrega', 'EnPreparacion', 'EnCamino', 'Pendiente', 'Cancelado'];

export function Panel() {
  const [periodo, establecerPeriodo] = useState(PeriodoActual);
  const consulta = useConsulta('/dashboard?' + new URLSearchParams({ from: periodo.desde, to: periodo.hasta }));
  const pedidos = useConsulta('/orders');
  const porPreparar = pedidos.datos?.filter(pedido => pedido.estado === 'Pendiente').length;
  return <>
    <TituloPagina titulo="Inicio" descripcion="Qué requiere atención hoy y cómo van las ventas." />
    <VistaConsulta consulta={consulta}>{datos => <>
      <h2 className="subtitulo-pantalla">Requiere atención</h2>
      <Indicadores entradas={[
        ['Pedidos por preparar', porPreparar == null ? '…' : FormatearNumero(porPreparar),
          <a href={'#/pedidos?estado=' + EscribirCodigoEstado('Pendiente')}>Ver pedidos pendientes</a>, '◷'],
        ['Productos bajo mínimo', FormatearNumero(datos.alertas.length), <a href="#/inventario?alerta=1">Ver productos bajo mínimo</a>, '!'],
      ]} />
      <section className="panel">
        <div className="encabezado-seccion"><div><h2>Stock bajo</h2><small>Productos que requieren atención</small></div><a href="#/inventario?alerta=1">Ver inventario</a></div>
        {datos.alertas.length ? <ul className="lista-resumen">{datos.alertas.slice(0, 5).map(elemento => <li key={elemento.producto.id}>
          <a href={'#/inventario?alerta=1&q=' + encodeURIComponent(elemento.producto.nombre)}>{elemento.producto.nombre}</a>
          <EtiquetaEstado estado={elemento.estado} />
          <small>{elemento.disponible} disponibles · mínimo {elemento.producto.stockMinimo}</small>
        </li>)}</ul> : <SinResultados>Sin alertas de inventario.</SinResultados>}
      </section>
      <div className="encabezado-seccion"><h2 className="subtitulo-pantalla">Resumen de ventas</h2>
        <SelectorPeriodo periodo={periodo} alAplicar={establecerPeriodo} /></div>
      <Indicadores entradas={[
        ['Ventas', FormatearMoneda(datos.ventas.ventas), 'Pedidos entregados del período', '▥'],
        ['Total de pedidos', FormatearNumero(datos.pedidos), 'Todos los estados del período', '▤'],
      ]} />
      <div className="resumen-columnas">
        <TendenciaVentas semanas={datos.ventas.porSemana} titulo="Ventas" />
        <GraficoAnillo titulo="Estado de pedidos" descripcion="Distribución del período" centro={FormatearNumero(datos.pedidos)}
          unidad="Pedidos" segmentos={ORDEN_ESTADOS.map(estado => ({
            etiqueta: ETIQUETAS_ESTADO[estado],
            valor: datos.porEstado.find(elemento => elemento.estado === estado)?.cantidadPedidos ?? 0,
          }))} />
      </div>
      <section className="panel">
        <div className="encabezado-seccion"><div><h2>Pedidos recientes</h2><small>Últimos pedidos registrados en el período</small></div><a href="#/pedidos">Ver todos</a></div>
        <TablaPedidos pedidos={datos.pedidosRecientes} busqueda="origen=dashboard" />
      </section>
    </>}</VistaConsulta>
  </>;
}
