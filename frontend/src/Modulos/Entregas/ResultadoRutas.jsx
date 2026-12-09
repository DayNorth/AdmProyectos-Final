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

function FormatearMinutos(minutos) {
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

  return <section className="panel" aria-label="Comparación de reparto">
    <h2>Comparación de rutas · {FormatearFecha(resultado.fecha)}</h2>
    {!!resultado.vehiculosOcupados?.length && <p role="status">
      En reparto Express: {resultado.vehiculosOcupados.join(', ')}. Se liberan al registrar su regreso.
    </p>}
    <EntregasEnCamino pedidos={enCamino} />
    {normal.pedidos.size + optimizada.pedidos.size === 0 ? <p>No hay recorridos nuevos para el horario seleccionado.</p> : <>
      {resultado.deposito && <p><strong>Salida y regreso:</strong> {resultado.deposito}</p>}
      <DesgloseRutas titulo="Ruta optimizada" rutas={resultado.rutas} sinRuta={[]} />
      <EntregasSinRuta entregas={resultado.sinRuta} />
      <section className="planificacion-parada">
        <button type="button" aria-expanded={comparando} onClick={() => establecerComparando(!comparando)}>
          {comparando ? 'Ocultar comparación de recorridos' : 'Comparar recorridos'}
        </button>
        {comparando && <>
        <Tabla columnas={['Indicador', 'Ruta normal', 'Ruta optimizada']} filas={[
        { id: 'entregas', celdas: ['Entregas planificadas', normal.pedidos.size, optimizada.pedidos.size] },
        { id: 'viaje', celdas: ['Tiempo de viaje estimado', FormatearMinutos(normal.viaje), FormatearMinutos(optimizada.viaje)] },
        { id: 'jornada', celdas: ['Tiempo hasta el último regreso', FormatearMinutos(normal.duracion), FormatearMinutos(optimizada.duracion)] },
        { id: 'distancia', celdas: ['Distancia estimada', FormatearNumero(normal.kilometros) + ' km', FormatearNumero(optimizada.kilometros) + ' km'] },
        ]} />
        <p className="comparacion-rutas-nota">
          {comparables ? <strong>{ahorro > 0 ? FormatearMinutos(ahorro) + ' menos de viaje estimado.' : 'Ambas rutas tienen el mismo tiempo de viaje estimado.'}</strong>
            : 'El ahorro se calcula cuando ambos recorridos incluyen las mismas entregas.'}
        </p>
        {/* Leaflet mide su contenedor al crearse: los mapas solo se montan con el panel abierto. */}
        {comparando && <MapaComparativo resultado={resultado} />}
        <DesgloseRutas titulo="Ruta normal" rutas={resultado.rutasNormales} sinRuta={resultado.sinRutaNormal} />
        </>}
      </section>
    </>}
    {normal.pedidos.size + optimizada.pedidos.size === 0 && <EntregasSinRuta entregas={resultado.sinRuta} />}
  </section>;
}

export function EntregasEnCamino({ pedidos }) {
  if (pedidos.length === 0) return null;
  return <section className="planificacion-parada">
    <h3>En camino · {pedidos.length}</h3>
    <p>Estas entregas ya salieron y se muestran aparte del cálculo de nuevas rutas.</p>
    <ul>{pedidos.map(({ id, cliente, entrega }) => <li key={id}>
      <a href={'#/pedidos/' + id + '?origen=entregas'}>#{id} · {cliente.nombre}</a>
      {entrega.direccion && ' · ' + entrega.direccion}
      {FranjaEntrega(entrega) && ' · ' + FranjaEntrega(entrega)}
    </li>)}</ul>
  </section>;
}

function DesgloseRutas({ titulo, rutas, sinRuta }) {
  return <section className="planificacion-parada">
    <h3>{titulo}</h3>
    {rutas.length === 0 && <p>Sin recorridos posibles con los datos y horarios seleccionados.</p>}
    {rutas.map(ruta => <section className="planificacion-parada" key={ruta.vehiculo}>
      <h4>{ruta.vehiculo}</h4>
      <p>Salida {ruta.salida.slice(0, 5)} · Regreso estimado {ruta.regreso.slice(0, 5)} · {FormatearMinutos(ruta.minutosDuracion)} de recorrido</p>
      <Tabla columnas={['Parada', 'Pedido y destino', 'Hora estimada', 'Franja']}
        filas={ruta.paradas.map((parada, indice) => ({ id: parada.pedidoId, celdas: [
          indice + 1, <><a href={'#/pedidos/' + parada.pedidoId + '?origen=entregas'}>#{parada.pedidoId}</a> · {parada.cliente}<small>{parada.direccion}</small></>,
          parada.inicioEntrega.slice(0, 5), parada.ventanaInicio.slice(0, 5) + '–' + parada.ventanaFin.slice(0, 5),
        ] }))} />
    </section>)}
    <EntregasSinRuta entregas={sinRuta} />
  </section>;
}

function EntregasSinRuta({ entregas }) {
  return entregas.length > 0 && <section className="planificacion-parada">
    <h3>Entregas sin ruta</h3>
    <ul>{entregas.map(parada => <li key={parada.pedidoId}>
      <a href={'#/pedidos/' + parada.pedidoId + '?origen=entregas'}>#{parada.pedidoId} · {parada.cliente}</a> · {parada.motivo}
    </li>)}</ul>
  </section>;
}
