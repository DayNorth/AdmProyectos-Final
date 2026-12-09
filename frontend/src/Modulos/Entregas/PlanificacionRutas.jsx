import { useState } from 'react';
import { Campo } from '../../Compartido/Componentes/Campo';
import { Formulario } from '../../Compartido/Componentes/Formulario';
import { Hoy } from '../../Compartido/Formato/Hoy';
import { Solicitar } from '../../Servicios/Solicitar';
import { EntregasEnCamino, ResultadoRutas } from './ResultadoRutas';
import { EditarPlanificacionEntrega } from './EditarPlanificacionEntrega';
import { useConsulta } from '../../Servicios/useConsulta';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { SugerirFranja } from './FranjaEntrega';

export function PlanificacionRutas({ pedidos, fecha, alGuardar, cargando }) {
  const [codigo, establecerCodigo] = useState('');
  const jornada = useConsulta('/deliveries/schedule');
  const franjas = jornada.datos?.franjas ?? [];
  const franja = franjas.find(opcion => opcion.codigo === codigo)
    ?? SugerirFranja(franjas, fecha) ?? franjas.at(-1);
  const [resultado, establecerResultado] = useState(null);
  const [guardado, establecerGuardado] = useState(null);
  const entregasDelDia = pedidos.filter(({ entrega }) => entrega.fechaProgramada === fecha);
  const enCamino = entregasDelDia.filter(({ entrega }) => entrega.estado === 'EnCamino' && entrega.franja !== 'express');
  const incompletas = entregasDelDia.filter(({ entrega }) => entrega.estado === 'Pendiente' && entrega.franja !== 'express'
    && (!entrega.franjaOperativa || (entrega.franjaOperativa === franja?.codigo && (entrega.latitud == null || entrega.longitud == null))));
  const [editando, establecerEditando] = useState(null);
  const vigente = resultado && !cargando && resultado.agenda === pedidos;

  return <>
    <section className="panel panel-formulario">
      <h2>Optimizar ruta</h2>
      <VistaConsulta consulta={jornada}>{({ vehiculos }) => <Formulario etiqueta={vigente ? "Rutas comparadas" : "Comparar rutas"}
        deshabilitado={fecha < Hoy() || !franja || vigente} alEnviar={async () => {
          const propuesta = await Solicitar('/deliveries/routes', { metodo: 'POST', cuerpo: {
            fecha, franja: franja.codigo, vehiculos,
          } });
          establecerResultado({ ...propuesta, agenda: pedidos });
        }}>
        <Campo etiqueta="Franja de reparto"><select name="franja" value={franja?.codigo} onChange={evento => {
          establecerCodigo(evento.target.value);
          establecerResultado(null);
        }}>
          {franjas.map(opcion => <option key={opcion.codigo} value={opcion.codigo}>{opcion.nombre}</option>)}
        </select></Campo>
        {fecha < Hoy() && <p role="status">Elegí hoy o una fecha futura en Entregas.</p>}
      </Formulario>}</VistaConsulta>
    </section>
    {guardado && <p role="status">{guardado}</p>}
    {incompletas.length > 0 && <details className="panel panel-formulario">
      <summary>Entregas con datos pendientes · {incompletas.length}</summary>
      {incompletas.map(({ id, cliente, entrega }) => <div className="planificacion-parada" key={id}>
        <button type="button" aria-expanded={editando === id} onClick={() => establecerEditando(editando === id ? null : id)}>
          #{id} · {cliente.nombre} · Completar datos
        </button>
        {editando === id && <>
          <p>{entrega.direccion}</p>
          <EditarPlanificacionEntrega pedidoId={id} entrega={entrega} alGuardar={() => {
            establecerResultado(null);
            establecerEditando(null);
            establecerGuardado('Datos guardados para el pedido #' + id + '.');
            alGuardar();
          }} />
        </>}
      </div>)}
    </details>}
    {!vigente && enCamino.length > 0 && <div className="panel"><EntregasEnCamino pedidos={enCamino} /></div>}
    {resultado && !vigente && !cargando && <p role="status">La agenda cambió. Volvé a comparar para actualizar la propuesta.</p>}
    {vigente && <ResultadoRutas resultado={resultado} enCamino={enCamino} />}
  </>;
}
