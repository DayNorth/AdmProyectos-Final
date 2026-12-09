import { useConsulta } from '../../Servicios/useConsulta';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { TituloPagina } from '../../Compartido/Componentes/TituloPagina';
import { FormatearMoneda } from '../../Compartido/Formato/FormatearMoneda';
import { TablaPedidos } from '../Pedidos/TablaPedidos';

export function DetalleCliente({ id, parametros }) {
  const consulta = useConsulta('/customers/' + encodeURIComponent(id));
  const busqueda = new URLSearchParams(parametros);
  busqueda.set('origen', 'clientes');
  busqueda.set('cliente', id);
  return <>
    <a className="volver" href={'#/clientes' + (parametros.size ? '?' + parametros : '')}>← Volver a clientes</a>
    <VistaConsulta consulta={consulta}>{({ cliente, pedidos, totalCompras }) => <>
      <TituloPagina titulo={cliente.nombre} descripcion="Ficha del cliente">
        <a className="boton principal" href={'#/pedidos?nuevo=1&cliente=' + cliente.id}>Crear pedido para este cliente</a>
      </TituloPagina>
      <section className="panel">
        <h2>Datos de contacto</h2>
        <dl className="datos-contacto">
          <div><dt>Correo</dt><dd>{cliente.correo}</dd></div>
          <div><dt>Teléfono</dt><dd>{cliente.telefono}</dd></div>
          <div><dt>Dirección</dt><dd>{cliente.direccion || 'Sin dirección'}</dd></div>
          <div><dt>Pedidos</dt><dd>{pedidos.length}</dd></div>
          <div><dt>Compras entregadas</dt><dd>{FormatearMoneda(totalCompras)}</dd></div>
        </dl>
      </section>
      <section className="panel"><h2>Historial de pedidos</h2><TablaPedidos pedidos={pedidos} busqueda={busqueda.toString()} paginada sinCliente /></section>
    </>}</VistaConsulta>
  </>;
}
