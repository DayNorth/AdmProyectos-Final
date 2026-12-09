import { useState } from 'react';
import { EscribirCodigoEstado, LeerCodigoEstado } from '../../Servicios/ContratoHttp';
import { useConsulta } from '../../Servicios/useConsulta';
import { TituloPagina } from '../../Compartido/Componentes/TituloPagina';
import { Campo } from '../../Compartido/Componentes/Campo';
import { Tabla } from '../../Compartido/Componentes/Tabla';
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
  const todas = parametros.get('fecha') === 'todas';
  const fechaReparto = todas ? Hoy() : parametros.get('fecha') || Hoy();
  const fecha = todas ? '' : fechaReparto;
  const express = parametros.get('modo') === 'express';
  const busqueda = new URLSearchParams(parametros);
  busqueda.set('origen', 'entregas');

  return <>
    <TituloPagina titulo="Entregas" descripcion="Qué sale, a qué hora y en qué estado está cada entrega.">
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
      const delModo = delDia.filter(({ entrega }) => (entrega.franja === 'express') === express);
      const cuenta = codigo => delModo.filter(({ entrega }) => !codigo || entrega.estado === codigo).length;
      const filtrados = delModo.filter(({ entrega }) => !estado || entrega.estado === estado)
        .sort((a, b) => (a.entrega.estado === 'Entregado') - (b.entrega.estado === 'Entregado')
          || a.entrega.fechaProgramada.localeCompare(b.entrega.fechaProgramada)
          || (a.entrega.horaProgramada ?? '').localeCompare(b.entrega.horaProgramada ?? '') || a.id - b.id);
      const cuando = fecha === Hoy() ? 'hoy' : fecha ? 'el ' + FormatearFecha(fecha) : 'en total';
      const agrupar = !!fecha && !express;
      const grupos = agrupar ? Agrupar(filtrados) : [];
      const columnas = ['Hora', 'Cliente y dirección', 'Estado', 'Acción'];
      const Fila = pedido => ({ id: pedido.id, celdas: [
        <strong>{agrupar ? Hora(pedido.entrega) : express ? 'Express' : FormatearFecha(pedido.entrega.fechaProgramada) + ' · ' + Hora(pedido.entrega)}</strong>,
        <><a href={'#/pedidos/' + pedido.id + '?' + busqueda}><strong>{pedido.cliente.nombre}</strong> · #{pedido.id}</a>
          <small>{pedido.entrega.direccion}</small></>,
        <><EtiquetaEstado estado={pedido.entrega.estado === 'Pendiente' && ['EnPreparacion', 'ListoParaEntrega'].includes(pedido.estado)
          ? pedido.estado : pedido.entrega.estado} />
          {pedido.entrega.vehiculoExpress && !pedido.entrega.regresoBodega && <small>{pedido.entrega.vehiculoExpress} fuera de bodega</small>}</>,
        pedido.entrega.estado === 'Entregado' && (!pedido.entrega.vehiculoExpress || pedido.entrega.regresoBodega) ? <small>✓ Completada</small>
          : <AccionesPedido pedido={pedido} alCambiar={consulta.Recargar} soloEntrega />,
      ] });
      return <section className="panel panel-listado">
        <div className="filtros filtros-entregas">
          <div className="segmentos" role="group" aria-label="Tipo de entrega">
            <button type="button" aria-pressed={!express} onClick={() => filtrar('modo', '')}>Programadas</button>
            <button type="button" aria-pressed={express} onClick={() => filtrar('modo', 'express')}>Express</button>
          </div>
          <div className="segmentos" role="group" aria-label="Filtrar por estado">
            {FILTROS.map(([codigo, etiqueta]) => <button type="button" key={codigo} aria-pressed={estado === codigo}
              onClick={() => filtrar('estado', EscribirCodigoEstado(codigo))}>{etiqueta} · {cuenta(codigo)}</button>)}
          </div>
        </div>
        <p className="resumen-entregas" role="status">
          {FormatearNumero(cuenta(''))} {cuenta('') === 1 ? 'entrega' : 'entregas'} {cuando}: {cuenta('Pendiente')} por salir, {cuenta('EnCamino')} en camino, {cuenta('Entregado')} completadas.
        </p>
        {agrupar && grupos.length > 0 ? grupos.map(grupo => <section className="grupo-franja" key={grupo.clave} aria-label={grupo.titulo}>
          <h3>{grupo.titulo} <small>{grupo.horario && grupo.horario + ' · '}{grupo.pedidos.filter(({ entrega }) => entrega.estado !== 'Entregado').length} por completar</small></h3>
          <Tabla columnas={columnas} filas={grupo.pedidos.map(Fila)} />
        </section>) : <TablaPaginada key={parametros.toString()} columnas={columnas} filas={filtrados.map(Fila)}
          vacio="No hay entregas con estos filtros." />}
      </section>;
    }}</VistaConsulta>
  </>;
}

const NOMBRES_FRANJA = { manana: 'Mañana', mediodia: 'Mediodía', tarde: 'Tarde' };

function Hora({ horaProgramada }) { return horaProgramada?.slice(0, 5) ?? '—'; }

// Una sección por franja, en orden del día; lo que no tiene franja va al final.
function Agrupar(pedidos) {
  const porClave = Map.groupBy(pedidos, ({ entrega }) => entrega.franjaOperativa ?? entrega.franja ?? '');
  return Object.keys(NOMBRES_FRANJA).concat('').filter(clave => porClave.has(clave)).map(clave => {
    const lista = porClave.get(clave);
    const inicios = lista.map(({ entrega }) => entrega.ventanaInicio).filter(Boolean).sort();
    const fines = lista.map(({ entrega }) => entrega.ventanaFin).filter(Boolean).sort();
    return { clave, pedidos: lista, titulo: NOMBRES_FRANJA[clave] ?? 'Sin franja asignada',
      horario: clave && inicios.length ? inicios[0].slice(0, 5) + '–' + fines.at(-1).slice(0, 5) : '' };
  });
}
