import { useState } from 'react';
import { useConsulta } from '../../Servicios/useConsulta';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { TituloPagina } from '../../Compartido/Componentes/TituloPagina';
import { FormatearFecha } from '../../Compartido/Formato/FormatearFecha';
import { EtiquetaEstado } from '../../Compartido/Componentes/EtiquetaEstado';
import { Tabla } from '../../Compartido/Componentes/Tabla';
import { FormatearMoneda } from '../../Compartido/Formato/FormatearMoneda';
import { AccionesPedido } from './AccionesPedido';
import { FranjaEntrega } from '../Entregas/FranjaEntrega';
import { EditarPlanificacionEntrega } from '../Entregas/EditarPlanificacionEntrega';

export function DetallePedido({ id, parametros }) {
  const consulta = useConsulta('/orders/' + encodeURIComponent(id));
  const [editandoEntrega, establecerEditandoEntrega] = useState(false);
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
        <AccionesPedido pedido={pedido} alCambiar={consulta.Recargar} />
        <Tabla columnas={['Producto', 'Cantidad', 'Precio unitario', 'Subtotal']}
          filas={pedido.lineas.map(linea => ({ id: linea.id, celdas: [linea.producto.nombre, linea.cantidad, FormatearMoneda(linea.precioUnitario),
            FormatearMoneda(linea.precioUnitario * linea.cantidad),
          ] }))} />
        <p className="total-general">Total <strong>{FormatearMoneda(pedido.total)}</strong></p>
        <details className="panel-plegable"><summary>Ver costos y lotes</summary>
          <Tabla columnas={['Producto', 'Costo unitario histórico', 'Lotes asignados']}
            filas={pedido.lineas.map(linea => ({ id: linea.id, celdas: [linea.producto.nombre,
              FormatearMoneda(linea.costoUnitario) + (linea.costoSimulado ? ' (simulado)' : ''),
              linea.asignaciones.map(asignacion => '#' + asignacion.loteId + ' × ' + asignacion.cantidad).join(', ') || '—',
            ] }))} />
        </details>
      </section>
      {pedido.entrega && <section className="panel"><h2>Entrega</h2>
        <p>{FormatearFecha(pedido.entrega.fechaProgramada)} · {FranjaEntrega(pedido.entrega)} · {pedido.entrega.responsable}</p>
        <p>{pedido.entrega.direccion}</p><EtiquetaEstado estado={pedido.entrega.estado} />
        {pedido.entrega.estado === 'Pendiente' && <div className="planificacion-parada">
          <button type="button" aria-expanded={editandoEntrega} onClick={() => establecerEditandoEntrega(!editandoEntrega)}>
            {editandoEntrega ? 'Cerrar edición' : 'Editar ubicación o franja'}
          </button>
          {editandoEntrega && <EditarPlanificacionEntrega pedidoId={pedido.id} entrega={pedido.entrega} alGuardar={() => {
            establecerEditandoEntrega(false);
            consulta.Recargar();
          }} />}
        </div>}
      </section>}
    </>}</VistaConsulta>
  </>;
}
