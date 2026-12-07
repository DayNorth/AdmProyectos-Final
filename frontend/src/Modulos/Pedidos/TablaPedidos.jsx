import { Tabla } from '../../Compartido/Componentes/Tabla';
import { TablaPaginada } from '../../Compartido/Componentes/TablaPaginada';
import { FormatearFecha } from '../../Compartido/Formato/FormatearFecha';
import { EtiquetaEstado } from '../../Compartido/Componentes/EtiquetaEstado';
import { FormatearMoneda } from '../../Compartido/Formato/FormatearMoneda';

export function TablaPedidos({ pedidos, busqueda = '', compacta = false, paginada = false }) {
  const Listado = paginada ? TablaPaginada : Tabla;
  const columnas = ['Pedido', 'Cliente', 'Fecha', ...(compacta ? [] : ['Productos']), 'Total', 'Estado'];
  return <Listado key={busqueda} columnas={columnas} filas={pedidos.map(pedido => ({
    id: pedido.id,
    celdas: [
      <a href={'#/pedidos/' + pedido.id + (busqueda ? '?' + busqueda : '')} aria-label={'Ver detalles del pedido ' + pedido.id}>#{pedido.id}</a>,
      pedido.cliente.nombre, FormatearFecha(pedido.fechaPedido),
      ...(compacta ? [] : [pedido.lineas.map(linea => linea.producto.nombre + ' × ' + linea.cantidad).join(', ')]),
      <strong>{FormatearMoneda(pedido.total)}</strong>, <EtiquetaEstado estado={pedido.estado} />,
    ],
  }))} />;
}
