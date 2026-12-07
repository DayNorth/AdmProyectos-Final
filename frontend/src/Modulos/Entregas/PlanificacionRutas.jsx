import { useState } from 'react';
import { Campo } from '../../Compartido/Componentes/Campo';
import { Formulario } from '../../Compartido/Componentes/Formulario';
import { FormatearFecha } from '../../Compartido/Formato/FormatearFecha';
import { Hoy } from '../../Compartido/Formato/Hoy';
import { Solicitar } from '../../Servicios/Solicitar';
import { ResultadoRutas } from './ResultadoRutas';

function Hora(formulario, nombre) {
  return formulario.get(nombre) + ':00';
}

export function PlanificacionRutas({ pedidos, fechaInicial, alGuardar, cargando }) {
  const [fecha, establecerFecha] = useState(() => fechaInicial < Hoy() ? Hoy() : fechaInicial);
  const [resultado, establecerResultado] = useState(null);
  const [guardado, establecerGuardado] = useState(null);
  const pendientes = pedidos.filter(({ entrega }) => entrega.fechaProgramada === fecha && entrega.estado === 'Pendiente');
  const vigente = resultado && !cargando && resultado.rutas.every(ruta =>
    ruta.paradas.every(parada => pendientes.some(pedido => pedido.id === parada.pedidoId)));

  return <>
    <section className="panel panel-formulario">
      <h2>Optimizar ruta</h2>
      <p>Los recorridos salen de la bodega y regresan al mismo punto. Los horarios se muestran en hora de Costa Rica.</p>
      <p className="periodo">Los trayectos se estiman a partir de las coordenadas y una velocidad de 30 km/h.
        Se reservan 10 minutos por parada. Podés comparar la agenda con la propuesta optimizada antes de despachar.</p>
      <div onChange={() => establecerResultado(null)}>
        <Formulario etiqueta="Comparar rutas" alEnviar={async formulario => {
          const segundoVehiculo = formulario.get('vehiculoDos').trim();
          establecerResultado(await Solicitar('/deliveries/routes', { metodo: 'POST', cuerpo: {
            fecha,
            salida: Hora(formulario, 'salida'),
            regresoLimite: Hora(formulario, 'regresoLimite'),
            vehiculos: [formulario.get('vehiculoUno'), ...(segundoVehiculo ? [segundoVehiculo] : [])],
          } }));
        }}>
          <div className="cuadricula-formulario">
            <Campo etiqueta="Fecha de reparto"><input type="date" min={Hoy()} value={fecha} required
              onChange={evento => establecerFecha(evento.target.value)} /></Campo>
            <Campo etiqueta="Hora de salida"><input name="salida" type="time" defaultValue="08:00" required /></Campo>
            <Campo etiqueta="Regreso límite"><input name="regresoLimite" type="time" defaultValue="17:00" required /></Campo>
            <Campo etiqueta="Primer vehículo"><input name="vehiculoUno" defaultValue="Carro" maxLength="60" required /></Campo>
            <Campo etiqueta="Segundo vehículo (opcional)"><input name="vehiculoDos" defaultValue="Motocicleta" maxLength="60" /></Campo>
          </div>
        </Formulario>
      </div>
    </section>
    {vigente && <ResultadoRutas resultado={resultado} />}
    <section className="panel panel-formulario">
      <h2>Ubicaciones y franjas de entrega</h2>
      {guardado && <p role="status">{guardado}</p>}
      {cargando ? <p role="status">Cargando entregas…</p> : pendientes.length === 0
        ? <p>No hay entregas pendientes para {fecha ? FormatearFecha(fecha) : 'esta fecha'}.</p>
        : pendientes.map(({ id, cliente, entrega }) => <details className="planificacion-parada" key={id}>
          <summary>#{id} · {cliente.nombre} · {entrega.latitud != null && entrega.longitud != null && entrega.ventanaInicio && entrega.ventanaFin ? 'Lista para planificar' : 'Faltan datos'}</summary>
          <p>{entrega.direccion} · Hora programada {entrega.horaProgramada.slice(0, 5)}</p>
          <Formulario etiqueta="Guardar ubicación y franja" alEnviar={async formulario => {
            await Solicitar('/deliveries/' + id + '/planning', { metodo: 'PUT', cuerpo: {
              latitud: Number(formulario.get('latitud')),
              longitud: Number(formulario.get('longitud')),
              ventanaInicio: Hora(formulario, 'ventanaInicio'),
              ventanaFin: Hora(formulario, 'ventanaFin'),
            } });
            establecerResultado(null);
            establecerGuardado('Ubicación y franja guardadas para el pedido #' + id + '.');
            alGuardar();
          }}>
            <div className="cuadricula-formulario">
              <Campo etiqueta="Latitud de entrega"><input name="latitud" type="number" step="any" min="-90" max="90" required defaultValue={entrega.latitud ?? ''} /></Campo>
              <Campo etiqueta="Longitud de entrega"><input name="longitud" type="number" step="any" min="-180" max="180" required defaultValue={entrega.longitud ?? ''} /></Campo>
              <Campo etiqueta="Inicio de la franja"><input name="ventanaInicio" type="time" required defaultValue={(entrega.ventanaInicio || entrega.horaProgramada).slice(0, 5)} /></Campo>
              <Campo etiqueta="Fin de la franja"><input name="ventanaFin" type="time" required defaultValue={entrega.ventanaFin?.slice(0, 5) || ''} /></Campo>
            </div>
          </Formulario>
        </details>)}
    </section>
  </>;
}
