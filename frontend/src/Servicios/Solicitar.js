import { CodificarSolicitud, DecodificarRespuesta } from './ContratoHttp.js';

export async function Solicitar(ruta, { metodo = 'GET', cuerpo, senal } = {}) {
  const encabezados = { 'X-Petalo-Request': '1' };
  if (cuerpo !== undefined) encabezados['Content-Type'] = 'application/json';
  const respuesta = await fetch('/api' + ruta, {
    method: metodo, headers: encabezados, signal: senal, body: JSON.stringify(CodificarSolicitud(cuerpo)),
  });
  if (!respuesta.ok) {
    const problema = await respuesta.json().catch(() => ({}));
    const mensaje = problema.detail || (respuesta.status === 401 ? 'La sesión caducó. Ingresá de nuevo.'
      : respuesta.status === 429 ? 'Demasiados intentos. Volvé a intentar en un minuto.'
      : 'No se pudo completar la solicitud.');
    if (respuesta.status === 401 && ruta !== '/login' && ruta !== '/session')
      window.dispatchEvent(new Event('sesion-caducada'));
    throw Object.assign(new Error(mensaje), { estado: respuesta.status });
  }
  return respuesta.status === 204 ? null : DecodificarRespuesta(await respuesta.json());
}
