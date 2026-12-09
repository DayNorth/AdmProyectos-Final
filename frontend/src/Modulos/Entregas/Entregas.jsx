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
import { FranjaEntrega } from './FranjaEntrega';

const FILTROS = [['', 'Todos'], ['Pendiente', 'Pendiente'], ['EnCamino', 'En camino'], ['Entregado', 'Entregado']];

export function Entregas({ parametros, filtrar }) {
  const consulta = useConsulta('/deliveries');
  const [planificando, establecerPlanificando] = useState(false);
  const estado = LeerCodigoEstado(parametros.get('estado') || '');
  const todas = parametros.get('fecha') === 'todas';
  const fechaReparto = todas ? Hoy() : parametros.get('fecha') || Hoy();
  const fecha = todas ? '' : fechaReparto;
  const express = parametros.get('modo') === 'express';
  const busqueda = new URLSearchParams(parametros);
  busqueda.set('origen', 'entregas');

  return <>
    <TituloPagina titulo="Entregas" descripcion="Coordiná el despacho y consultá el estado de cada entrega.">
      <div className="acciones">
        <Campo etiqueta="Fecha programada"><input type="date" value={fecha}
          onChange={evento => filtrar('fecha', evento.target.value || 'todas')} /></Campo>
        <button type="button" aria-pressed={todas} onClick={() => filtrar('fecha', todas ? '' : 'todas')}>Todas las fechas</button>
        {!express && <button type="button" aria-expanded={planificando} onClick={() => establecerPlanificando(!planificando)}>
          {planificando ? 'Cerrar planificación' : 'Optimizar ruta para ' + FormatearFecha(fechaReparto)}
        </button>}
      </div>
    </TituloPagina>
    {!express && planificando && <PlanificacionRutas key={fechaReparto} pedidos={consulta.datos ?? []}
      cargando={!consulta.datos && !consulta.error} fecha={fechaReparto} alGuardar={consulta.Recargar} />}
    <VistaConsulta consulta={consulta}>{pedidos => {
      const delDia = pedidos.filter(({ entrega }) => !fecha || entrega.fechaProgramada === fecha);
      const enCamino = delDia.filter(({ entrega }) => entrega.estado === 'EnCamino');
      const pendientes = delDia.filter(({ entrega }) => entrega.estado === 'Pendiente');
      const filtrados = delDia.filter(({ entrega }) => (entrega.franja === 'express') === express
        && (!estado || entrega.estado === estado));
      const cuando = fecha === Hoy() ? 'de hoy' : fecha ? 'del ' + FormatearFecha(fecha) : 'de todas las fechas';
      return <>
        <Indicadores entradas={[
          ['Entregas ' + cuando, FormatearNumero(delDia.length), delDia.filter(({ entrega }) => entrega.estado === 'Entregado').length + ' completadas', '▦'],
          ['En camino', FormatearNumero(enCamino.length), new Set(enCamino.map(({ entrega }) => entrega.responsable)).size + ' responsables en reparto', '⇢'],
          ['Pendientes', FormatearNumero(pendientes.length), 'En espera de despacho', '◷'],
        ]} />
        <section className="panel panel-listado">
          <div className="filtros filtros-entregas">
            <div className="segmentos" role="group" aria-label="Tipo de entrega">
              <button type="button" aria-pressed={!express} onClick={() => filtrar('modo', '')}>Programadas</button>
              <button type="button" aria-pressed={express} onClick={() => filtrar('modo', 'express')}>Express</button>
            </div>
            <div className="segmentos" role="group" aria-label="Filtrar por estado">
              {FILTROS.map(([codigo, etiqueta]) => <button type="button" key={codigo} aria-pressed={estado === codigo}
                onClick={() => filtrar('estado', EscribirCodigoEstado(codigo))}>{etiqueta}</button>)}
            </div>
          </div>
          <TablaPaginada key={parametros.toString()} columnas={['Pedido', 'Destino', 'Entrega programada', 'Estado', 'Acción']}
            filas={filtrados.map(pedido => ({ id: pedido.id, celdas: [
              <a href={'#/pedidos/' + pedido.id + '?' + busqueda}>#{pedido.id}</a>,
              <><strong>{pedido.cliente.nombre}</strong><small>{pedido.entrega.direccion}</small></>,
              <><strong>{FormatearFecha(pedido.entrega.fechaProgramada)} · {FranjaEntrega(pedido.entrega)}</strong>
                {pedido.entrega.responsable !== 'Sin asignar' && <small>{pedido.entrega.responsable}</small>}</>,
              <><EtiquetaEstado estado={pedido.entrega.estado === 'Pendiente' && pedido.estado === 'EnPreparacion'
                ? pedido.estado : pedido.entrega.estado} />
                {pedido.entrega.vehiculoExpress && !pedido.entrega.regresoBodega && <small>{pedido.entrega.vehiculoExpress} fuera de bodega</small>}</>,
              pedido.entrega.estado === 'Entregado' && (!pedido.entrega.vehiculoExpress || pedido.entrega.regresoBodega) ? <small>✓ Completada</small>
                : <AccionesPedido pedido={pedido} alCambiar={consulta.Recargar} soloEntrega />,
            ] }))} />
        </section>
      </>;
    }}</VistaConsulta>
  </>;
}
