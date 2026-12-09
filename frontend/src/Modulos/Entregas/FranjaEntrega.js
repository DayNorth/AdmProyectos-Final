export function FranjaEntrega(entrega) {
  if (entrega.franja === 'express') return 'Express';
  return entrega.ventanaInicio && entrega.ventanaFin
    ? entrega.ventanaInicio.slice(0, 5) + '–' + entrega.ventanaFin.slice(0, 5)
    : entrega.horaProgramada?.slice(0, 5) ?? '';
}

// Una franja cerrada ya terminó hoy; el backend también la rechaza.
export function FranjaCerrada(franja, fecha, ahora = new Date()) {
  return fecha === Hoy() && franja.fin.slice(0, 5) <= HORA_COSTA_RICA.format(ahora);
}

// 'cerrada' | 'llena' | null. La franja ya registrada de una entrega sigue permitida al editarla.
export function MotivoFranja(franja, { fecha, estadoFranjas, franjaActual, ahora }) {
  if (franja.codigo === franjaActual) return null;
  if (FranjaCerrada(franja, fecha, ahora)) return 'cerrada';
  return estadoFranjas?.franjas.find(estado => estado.codigo === franja.codigo)?.llena ? 'llena' : null;
}

export function HorarioFranja(franja) {
  return franja.inicio.slice(0, 5) + '–' + franja.fin.slice(0, 5);
}
import { Hoy } from '../../Compartido/Formato/Hoy';

const HORA_COSTA_RICA = new Intl.DateTimeFormat('en-GB', {
  timeZone: 'America/Costa_Rica', hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
});


export function SugerirFranja(franjas, fecha) {
  const hora = fecha === Hoy() ? HORA_COSTA_RICA.format(new Date()) : '';
  return franjas.find(franja => franja.fin.slice(0, 5) > hora);
}
