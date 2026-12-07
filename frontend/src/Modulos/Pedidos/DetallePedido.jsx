import { useConsulta } from '../../Servicios/useConsulta';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { TituloPagina } from '../../Compartido/Componentes/TituloPagina';
import { FormatearFecha } from '../../Compartido/Formato/FormatearFecha';
import { EtiquetaEstado } from '../../Compartido/Componentes/EtiquetaEstado';
import { Tabla } from '../../Compartido/Componentes/Tabla';
import { FormatearMoneda } from '../../Compartido/Formato/FormatearMoneda';
import { AccionesPedido } from './AccionesPedido';

export function DetallePedido({ id, parametros }) {
  const consulta = useConsulta('/orders/' + encodeURIComponent(id));
  const origen = parametros.get('origen') || 'pedidos';
  const conservados = new URLSearchParams(parametros);
  conservados.delete('origen');
  const clienteId = conservados.get('cliente');
  conservados.delete('cliente');
  const rutaRegreso = origen === 'clientes' && clienteId ? 'clientes/' + encodeURIComponent(clienteId)
    : ['dashboard', 'entregas'].includes(origen) ? origen : 'pedidos';
  return <>
    <a className="volver" href={'#/' + rutaRegreso + (conservados.size ? '?' + conservados : '')}>← Volver</a>
    <VistaConsulta consulta={consulta}>{pedido => <>
      <TituloPagina titulo={'Pedido #' + pedido.id} descripcion={pedido.cliente.nombre + ' · ' + FormatearFecha(pedido.fechaPedido)}>
        <EtiquetaEstado estado={pedido.estado} />
      </TituloPagina>
      <section className="panel">
        <h2>Detalle del pedido</h2>
        <p>{pedido.canal} · {pedido.entrega ? 'Envío' : pedido.estado === "Cancelado" ? 'Pedido cancelado' : 'Retiro en local'}</p>
        <Tabla columnas={['Producto', 'Cantidad', 'Precio unitario', 'Costo unitario histórico', 'Subtotal', 'Lotes asignados']}
          filas={pedido.lineas.map(linea => ({ id: linea.id, celdas: [linea.producto.nombre, linea.cantidad, FormatearMoneda(linea.precioUnitario),
            FormatearMoneda(linea.costoUnitario) + (linea.costoSimulado ? ' (simulado)' : ''),
            FormatearMoneda(linea.precioUnitario * linea.cantidad),
            linea.asignaciones.map(asignacion => '#' + asignacion.loteId + ' × ' + asignacion.cantidad).join(', ') || '—',
          ] }))} />
        <p className="total-general">Total <strong>{FormatearMoneda(pedido.total)}</strong></p>
        <AccionesPedido pedido={pedido} alCambiar={consulta.Recargar} />
      </section>
      {pedido.entrega && <section className="panel"><h2>Entrega</h2>
        <p>{FormatearFecha(pedido.entrega.fechaProgramada)} · {pedido.entrega.horaProgramada.slice(0, 5)} · {pedido.entrega.responsable}</p>
        <p>{pedido.entrega.direccion}</p><EtiquetaEstado estado={pedido.entrega.estado} />
      </section>}
    </>}</VistaConsulta>
  </>;
}
