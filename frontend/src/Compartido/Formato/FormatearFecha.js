const FORMATO_FECHA = new Intl.DateTimeFormat('es-CR', { dateStyle: 'medium', timeZone: 'UTC' });

export function FormatearFecha(valor) { return valor ? FORMATO_FECHA.format(new Date(valor + 'T12:00:00Z')) : '—'; }
