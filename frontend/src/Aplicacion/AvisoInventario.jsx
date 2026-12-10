import { useEffect, useState } from 'react';
import { CAMBIO_INVENTARIO, Solicitar } from '../Servicios/Solicitar';
import { FormatearNumero } from '../Compartido/Formato/FormatearNumero';
import { ActualizarAlertasInventario } from './ActualizarAlertasInventario';

const INTERVALO_REVISION_MS = 60_000;

export function AvisoInventario() {
  const [estado, establecerEstado] = useState(() => ({ niveles: new Map(), avisos: [] }));

  useEffect(() => {
    let controlador;
    async function Revisar() {
      if (document.hidden) return;
      controlador?.abort();
      const consulta = new AbortController();
      controlador = consulta;
      try {
        const inventario = await Solicitar('/inventario', { senal: consulta.signal });
        if (!consulta.signal.aborted) establecerEstado(actual => ActualizarAlertasInventario(actual, inventario));
      } catch {
        // Se conservan los avisos hasta recuperar la conexión.
      }
    }

    Revisar();
    const intervalo = window.setInterval(Revisar, INTERVALO_REVISION_MS);
    window.addEventListener(CAMBIO_INVENTARIO, Revisar);
    document.addEventListener('visibilitychange', Revisar);
    return () => {
      controlador?.abort();
      window.clearInterval(intervalo);
      window.removeEventListener(CAMBIO_INVENTARIO, Revisar);
      document.removeEventListener('visibilitychange', Revisar);
    };
  }, []);

  const { avisos } = estado;
  const primero = avisos[0];
  const mensaje = avisos.length === 1
    ? primero.producto.nombre + ' · ' + primero.estado + ' · ' + FormatearNumero(primero.disponible) + ' disponibles'
    : FormatearNumero(avisos.length) + ' productos por debajo del stock mínimo';
  function CerrarAviso() {
    establecerEstado(actual => ({ ...actual, avisos: [] }));
  }

  return <div className={'aviso-inventario' + (primero ? ' aviso-inventario-visible' : '')}>
    <div role="status" aria-atomic="true">
      {primero && <><strong>Alerta de inventario</strong><p>{mensaje}</p></>}
    </div>
    {primero && <div className="acciones">
      <a href="#/inventario?alerta=1" onClick={CerrarAviso}>Revisar inventario</a>
      <button type="button" onClick={CerrarAviso}>Cerrar</button>
    </div>}
  </div>;
}
