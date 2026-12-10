import { useState } from 'react';
import { Tabla } from '../../Compartido/Componentes/Tabla';
import { FormatearFecha } from '../../Compartido/Formato/FormatearFecha';
import { FormatearNumero } from '../../Compartido/Formato/FormatearNumero';
import { MapaComparativo } from './MapaComparativo';
import { FranjaEntrega } from './FranjaEntrega';

function Resumir(rutas) {
  const pedidos = new Set(rutas.flatMap(ruta => ruta.paradas.map(parada => parada.pedidoId)));
  return {
    pedidos,
    viaje: rutas.reduce((total, ruta) => total + ruta.minutosViaje, 0),
    duracion: Math.max(0, ...rutas.map(ruta => ruta.minutosDuracion)),
    kilometros: rutas.reduce((total, ruta) => total + ruta.kilometros, 0),
  };
}

export function FormatearMinutos(minutos) {
  const horas = Math.floor(minutos / 60);
  return horas ? horas + ' h ' + (minutos % 60) + ' min' : minutos + ' min';
}

export function ResultadoRutas({ resultado, enCamino = [], comparacionAbierta = false }) {
  const [comparando, establecerComparando] = useState(comparacionAbierta);
  const normal = Resumir(resultado.rutasNormales);
  const optimizada = Resumir(resultado.rutas);
  const comparables = normal.pedidos.size > 0 && normal.pedidos.size === optimizada.pedidos.size
    && [...normal.pedidos].every(pedido => optimizada.pedidos.has(pedido));
  const ahorro = normal.viaje - optimizada.viaje;

  const regreso = resultado.rutas.map(ruta => ruta.regreso).sort().at(-1)?.slice(0, 5);
  const vehiculos = resultado.rutas.length;
  const sinRutas = normal.pedidos.size + optimizada.pedidos.size === 0;

  return <section className="panel resultado-rutas" aria-label="Comparación de reparto">
    <h2>Ruta propuesta · {FormatearFecha(resultado.fecha)}</h2>
    {!!resultado.vehiculosOcupados?.length && <p role="status">
      En reparto Express: {resultado.vehiculosOcupados.join(', ')}. Se liberan al registrar su regreso.
    </p>}
    <EntregasSinRuta entregas={resultado.sinRuta} />
    {sinRutas ? <p>No hay recorridos nuevos para el horario seleccionado.</p> : <>
      <p className="resumen-ruta">
        <strong>{optimizada.pedidos.size} {optimizada.pedidos.size === 1 ? 'entrega' : 'entregas'}</strong> en {vehiculos} {vehiculos === 1 ? 'vehículo' : 'vehículos'}
        {' · '}regreso a las {regreso}{' · '}{FormatearNumero(optimizada.kilometros)} km
        {resultado.deposito && <small className="salida-bodega">Sale y regresa a {resultado.deposito}</small>}
        {comparables && ahorro > 0 && <> · <strong>{FormatearMinutos(ahorro)} menos de viaje</strong> que la ruta normal</>}
      </p>
      <DesgloseRutas rutas={resultado.rutas} />
      <section className="planificacion-parada">
        <button type="button" aria-expanded={comparando} onClick={() => establecerComparando(!comparando)}>
          {comparando ? 'Ocultar comparación de recorridos' : 'Comparar recorridos'}
        </button>
        {comparando && <>
        <Tabla columnas={['Indicador', 'Ruta normal', 'Ruta optimizada']} filas={[
        { id: 'viaje', celdas: ['Tiempo de viaje estimado', FormatearMinutos(normal.viaje), FormatearMinutos(optimizada.viaje)] },
        { id: 'jornada', celdas: ['Tiempo hasta el último regreso', FormatearMinutos(normal.duracion), FormatearMinutos(optimizada.duracion)] },
        { id: 'distancia', celdas: ['Distancia estimada', FormatearNumero(normal.kilometros) + ' km', FormatearNumero(optimizada.kilometros) + ' km'] },
        ]} />
        <p className="comparacion-rutas-nota">
          {comparables ? <strong>{ahorro > 0 ? FormatearMinutos(ahorro) + ' menos de viaje estimado.' : 'Ambas rutas tienen el mismo tiempo de viaje estimado.'}</strong>
            : 'El ahorro se calcula cuando ambos recorridos incluyen las mismas entregas.'}
        </p>
        {/* Leaflet mide su contenedor al crearse: los mapas solo se montan con el panel abierto. */}
        <MapaComparativo resultado={resultado} />
        <h3>Ruta normal</h3>
        <DesgloseRutas rutas={resultado.rutasNormales} />
        <EntregasSinRuta entregas={resultado.sinRutaNormal} titulo="Sin ruta en la ruta normal" />
        </>}
      </section>
    </>}
    <EntregasEnCamino pedidos={enCamino} />
  </section>;
}

export function EntregasEnCamino({ pedidos }) {
  if (pedidos.length === 0) return null;
  return <details className="planificacion-parada">
    <summary>En camino · {pedidos.length} <small>(ya salieron, no entran en el cálculo)</small></summary>
    <ul>{pedidos.map(({ id, cliente, entrega }) => <li key={id}>
      <a href={'#/pedidos/' + id + '?origen=entregas'}>#{id} · {cliente.nombre}</a>
      {entrega.direccion && ' · ' + entrega.direccion}
      {FranjaEntrega(entrega) && ' · ' + FranjaEntrega(entrega)}
    </li>)}</ul>
  </details>;
}

function DesgloseRutas({ rutas }) {
  if (rutas.length === 0) return <p>Sin recorridos posibles con los datos y horarios seleccionados.</p>;
  return rutas.map(ruta => <section className="planificacion-parada" key={ruta.vehiculo}>
    <h3>{ruta.vehiculo} <small>Sale {ruta.salida.slice(0, 5)} · regresa {ruta.regreso.slice(0, 5)} · {FormatearMinutos(ruta.minutosDuracion)}</small></h3>
    <Tabla columnas={['N.º', 'Cliente y destino', 'Llegada']}
      filas={ruta.paradas.map((parada, indice) => ({ id: parada.pedidoId, celdas: [
        indice + 1, <><a href={'#/pedidos/' + parada.pedidoId + '?origen=entregas'}>{parada.cliente} · #{parada.pedidoId}</a><small>{parada.direccion}</small></>,
        <strong>{parada.inicioEntrega.slice(0, 5)}</strong>,
      ] }))} />
  </section>);
}

function EntregasSinRuta({ entregas, titulo = 'No entran en esta ruta' }) {
  return entregas?.length > 0 && <section className="aviso-sin-ruta" role="alert">
    <h3>{titulo} · {entregas.length}</h3>
    <ul>{entregas.map(parada => <li key={parada.pedidoId}>
      <a href={'#/pedidos/' + parada.pedidoId + '?origen=entregas'}>#{parada.pedidoId} · {parada.cliente}</a>
      <small>{parada.motivo}</small>
    </li>)}</ul>
  </section>;
}
