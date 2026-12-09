import { useEffect, useRef, useState } from 'react';
import { Campo } from '../../Compartido/Componentes/Campo';
import { SelectorUbicacion } from './SelectorUbicacion';
import { useConsulta } from '../../Servicios/useConsulta';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { Hoy } from '../../Compartido/Formato/Hoy';
import { HorarioFranja, MotivoFranja, SugerirFranja } from './FranjaEntrega';

export function LeerPlanificacionEntrega(formulario, franja = formulario.get('franja')) {
  const latitud = formulario.get('latitud');
  const longitud = formulario.get('longitud');
  if (!latitud || !longitud) throw new Error('Marcá la ubicación de entrega en el mapa.');
  if (!franja) throw new Error('Seleccioná la franja de entrega.');
  return {
    latitud: Number(latitud), longitud: Number(longitud), franja,
  };
}

export function useFranjaEntrega({ entrega, fecha, activo = true }) {
  const jornada = useConsulta(activo && entrega?.franja !== 'express' ? '/deliveries/schedule' : null);
  const franjas = jornada.datos?.franjas ?? [];
  const [seleccion, establecerSeleccion] = useState('');
  const franjaSugerida = entrega ? entrega.franjaOperativa : SugerirFranja(franjas, fecha)?.codigo;
  const fechaFranja = fecha ?? entrega?.fechaProgramada;
  const disponibilidad = useConsulta(activo && entrega?.franja !== 'express' && fechaFranja >= Hoy()
    ? '/deliveries/availability?date=' + fechaFranja : null);
  // Se conserva la última respuesta de la fecha mientras se recarga para que las franjas no parpadeen.
  const ultima = useRef(null);
  if (disponibilidad.datos) ultima.current = { fecha: fechaFranja, datos: disponibilidad.datos };
  const estadoFranjas = ultima.current?.fecha === fechaFranja ? ultima.current.datos : null;
  const { Recargar: recargarDisponibilidad } = disponibilidad;
  const recarga = useRef(recargarDisponibilidad);
  recarga.current = recargarDisponibilidad;
  useEffect(() => {
    if (!activo || entrega?.franja === 'express') return;
    const temporizador = setInterval(() => recarga.current(), 60000);
    return () => clearInterval(temporizador);
  }, [activo, entrega?.franja]);
  // Al editar, la franja ya registrada sigue permitida aunque haya cerrado o se haya llenado.
  const Motivo = opcion => MotivoFranja(opcion, { fecha: fechaFranja, estadoFranjas, franjaActual: entrega?.franjaOperativa });
  const Cerrada = opcion => Motivo(opcion) !== null;
  const abierta = seleccion === 'express' ? seleccion : franjas.find(opcion => opcion.codigo === seleccion && !Cerrada(opcion))?.codigo;
  const franja = entrega?.franja === 'express' ? 'express'
    : jornada.datos ? abierta || franjaSugerida || '' : '';
  const sinFranjasAbiertas = !entrega && jornada.datos && franjas.length > 0 && franjas.every(Cerrada);
  return { jornada, franjas, franja, establecerSeleccion, Cerrada, Motivo, sinFranjasAbiertas, recargarDisponibilidad };
}

export function CamposPlanificacionEntrega({ entrega, seleccionFranja }) {
  const { jornada, franjas, franja, establecerSeleccion, Cerrada, Motivo, sinFranjasAbiertas } = seleccionFranja;
  return <>
    {entrega?.franja === 'express' ? <input type="hidden" name="franja" value="express" />
      : <>
        <Campo etiqueta="Franja de entrega"><select name="franja" value={franja} required
          onChange={evento => establecerSeleccion(evento.target.value)}>
          <option value="" disabled>{jornada.datos ? 'Seleccioná una franja' : 'Horario pendiente de cargar'}</option>
          {franjas.map(opcion => <option key={opcion.codigo} value={opcion.codigo} disabled={Cerrada(opcion)}>
            {opcion.nombre} · {HorarioFranja(opcion)}{Motivo(opcion) === 'llena' ? ' · sin cupo' : Motivo(opcion) ? ' · cerrada' : ''}</option>)}
          {jornada.datos && !entrega && <option value="express">Express · despacho directo</option>}
        </select></Campo>
        {sinFranjasAbiertas && <p className="fallo" role="alert">Ya no hay franjas con cupo para esta fecha. Elegí otra fecha o el despacho Express.</p>}
        {!jornada.datos && <VistaConsulta consulta={jornada}>{() => null}</VistaConsulta>}
      </>}
    <SelectorUbicacion latitud={entrega?.latitud} longitud={entrega?.longitud} />
  </>;
}
