import { Tabla } from '../../Compartido/Componentes/Tabla';
import { TablaPaginada } from '../../Compartido/Componentes/TablaPaginada';
import { FormatearFecha } from '../../Compartido/Formato/FormatearFecha';
import { EtiquetaEstado } from '../../Compartido/Componentes/EtiquetaEstado';
import { FormatearMoneda } from '../../Compartido/Formato/FormatearMoneda';

export function TablaPedidos({ pedidos, busqueda = '', paginada = false, sinCliente = false }) {
  const Listado = paginada ? TablaPaginada : Tabla;
  const columnas = ['Pedido', ...(sinCliente ? [] : ['Cliente']), 'Estado', 'Total', 'Fecha'];
  return <Listado key={busqueda} columnas={columnas} filas={pedidos.map(pedido => ({
    id: pedido.id,
    celdas: [
      <a href={'#/pedidos/' + pedido.id + (busqueda ? '?' + busqueda : '')} aria-label={'Ver detalles del pedido ' + pedido.id}>#{pedido.id}</a>,
      ...(sinCliente ? [] : [pedido.cliente.nombre]), <EtiquetaEstado estado={pedido.estado} />,
      <strong>{FormatearMoneda(pedido.total)}</strong>, FormatearFecha(pedido.fechaPedido),
    ],
  }))} />;
}
