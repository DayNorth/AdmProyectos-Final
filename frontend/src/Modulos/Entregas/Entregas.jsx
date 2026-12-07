import { useState } from 'react';
import { EscribirCodigoEstado, LeerCodigoEstado } from '../../Servicios/ContratoHttp';
import { useConsulta } from '../../Servicios/useConsulta';
import { TituloPagina } from '../../Compartido/Componentes/TituloPagina';
import { Campo } from '../../Compartido/Componentes/Campo';
import { Indicadores } from '../../Compartido/Componentes/Indicadores';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { TablaPaginada } from '../../Compartido/Componentes/TablaPaginada';
import { FormatearFecha } from '../../Compartido/Formato/FormatearFecha';
import { FormatearNumero } from '../../Compartido/Formato/FormatearNumero';
import { Hoy } from '../../Compartido/Formato/Hoy';
import { EtiquetaEstado } from '../../Compartido/Componentes/EtiquetaEstado';
import { AccionesPedido } from '../Pedidos/AccionesPedido';
import { PlanificacionRutas } from './PlanificacionRutas';

const FILTROS = [['', 'Todos'], ['Pendiente', 'Pendiente'], ['EnCamino', 'En camino'], ['Entregado', 'Entregado']];

export function Entregas({ parametros, filtrar }) {
  const consulta = useConsulta('/deliveries');
  const [planificando, establecerPlanificando] = useState(false);
  const estado = LeerCodigoEstado(parametros.get('estado') || '');
  const fecha = parametros.get('fecha') || '';
  const busqueda = new URLSearchParams(parametros);
  busqueda.set('origen', 'entregas');

  return <>
    <TituloPagina titulo="Entregas" descripcion="Coordiná el despacho y consultá el estado de cada entrega.">
      <button type="button" aria-expanded={planificando} onClick={() => establecerPlanificando(!planificando)}>
        {planificando ? 'Cerrar planificación' : 'Optimizar ruta'}
      </button>
    </TituloPagina>
    {planificando && <PlanificacionRutas pedidos={consulta.datos ?? []} cargando={!consulta.datos && !consulta.error}
      fechaInicial={fecha || Hoy()} alGuardar={consulta.Recargar} />}
    <VistaConsulta consulta={consulta}>{pedidos => {
      const hoy = Hoy();
      const delDia = pedidos.filter(({ entrega }) => entrega.fechaProgramada === hoy);
      const enCamino = pedidos.filter(({ entrega }) => entrega.estado === 'EnCamino');
      const pendientes = pedidos.filter(({ entrega }) => entrega.estado === 'Pendiente');
      const filtrados = pedidos.filter(({ entrega }) => (!estado || entrega.estado === estado) && (!fecha || entrega.fechaProgramada === fecha));
      const responsables = [...new Set(delDia.map(({ entrega }) => entrega.responsable))];
      return <>
        <Indicadores entradas={[
          ['Entregas de hoy', FormatearNumero(delDia.length), delDia.filter(({ entrega }) => entrega.estado === 'Entregado').length + ' completadas hoy', '▦'],
          ['En camino', FormatearNumero(enCamino.length), new Set(enCamino.map(({ entrega }) => entrega.responsable)).size + ' responsables en reparto', '⇢'],
          ['Pendientes', FormatearNumero(pendientes.length), 'En espera de despacho', '◷'],
        ]} />
        <section className="panel panel-listado">
          <div className="filtros filtros-entregas">
            <div className="segmentos" role="group" aria-label="Filtrar por estado">
              {FILTROS.map(([codigo, etiqueta]) => <button type="button" key={codigo} aria-pressed={estado === codigo}
                onClick={() => filtrar('estado', EscribirCodigoEstado(codigo))}>{etiqueta}</button>)}
            </div>
            <Campo etiqueta="Fecha programada"><input type="date" value={fecha} onChange={evento => filtrar('fecha', evento.target.value)} /></Campo>
          </div>
          <TablaPaginada key={parametros.toString()} columnas={['Pedido', 'Cliente', 'Dirección de entrega', 'Fecha programada', 'Responsable', 'Estado', 'Acción']}
            filas={filtrados.map(pedido => ({ id: pedido.id, celdas: [
              <a href={'#/pedidos/' + pedido.id + '?' + busqueda}>#{pedido.id}</a>, pedido.cliente.nombre, pedido.entrega.direccion,
              <strong>{FormatearFecha(pedido.entrega.fechaProgramada)} · {pedido.entrega.horaProgramada.slice(0, 5)}</strong>,
              pedido.entrega.responsable, <EtiquetaEstado estado={pedido.entrega.estado} />,
              pedido.entrega.estado === 'Entregado' ? <small>✓ Completada</small>
                : <AccionesPedido pedido={pedido} alCambiar={consulta.Recargar} soloEntrega />,
            ] }))} />
        </section>
        {responsables.length > 0 && <section className="panel panel-salud">
          <h2>Despachos de hoy por responsable</h2>
          <div className="despachos">{responsables.map(responsable => {
            const asignados = delDia.filter(({ entrega }) => entrega.responsable === responsable);
            const completados = asignados.filter(({ entrega }) => entrega.estado === 'Entregado').length;
            return <div key={responsable}><strong>{responsable}</strong>
              <progress aria-label={responsable + ' · entregas completadas'} max={asignados.length} value={completados} />
              <small>{completados} de {asignados.length} completadas</small></div>;
          })}</div>
        </section>}
      </>;
    }}</VistaConsulta>
  </>;
}
