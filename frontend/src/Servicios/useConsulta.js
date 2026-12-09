import { useState, useEffect } from 'react';
import { Solicitar } from './Solicitar';

export function useConsulta(ruta) {
  const [solicitud, establecerSolicitud] = useState({ ruta: null });
  const [revision, establecerRevision] = useState(0);
  useEffect(() => {
    if (!ruta) return;
    const controlador = new AbortController();
    establecerSolicitud({ ruta, revision });
    Solicitar(ruta, { senal: controlador.signal }).then(
      datos => establecerSolicitud({ ruta, revision, datos }),
      error => { if (error.name !== 'AbortError') establecerSolicitud({ ruta, revision, error }); },
    );
    return () => controlador.abort();
  }, [ruta, revision]);
  return {
    ...(solicitud.ruta === ruta && solicitud.revision === revision ? solicitud : {}),
    Recargar: () => establecerRevision(actual => actual + 1),
  };
}
