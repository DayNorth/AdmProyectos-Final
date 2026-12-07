const CDN = 'https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/';
const INTEGRIDAD_JS = 'sha256-20nQCchB9co0qIjJZRGuk2/Z9VM+kNiyxNV1lvTlZBo=';
const INTEGRIDAD_CSS = 'sha256-p4NxAoJBhIIN+hmNHrzRCf9tD/miZyoHS5obTRR9BMY=';
let carga;

function EsperarRecurso(recurso) {
  return new Promise((resolver, rechazar) => {
    recurso.addEventListener('load', resolver, { once: true });
    recurso.addEventListener('error', rechazar, { once: true });
    document.head.append(recurso);
  });
}

export function CargarLeaflet() {
  if (carga) return carga;

  const hoja = document.createElement('link');
  Object.assign(hoja, { rel: 'stylesheet', href: CDN + 'leaflet.css', integrity: INTEGRIDAD_CSS, crossOrigin: 'anonymous' });
  const codigo = document.createElement('script');
  Object.assign(codigo, { src: CDN + 'leaflet.js', integrity: INTEGRIDAD_JS, crossOrigin: 'anonymous', async: true });

  carga = Promise.all([EsperarRecurso(hoja), EsperarRecurso(codigo)]).then(() => {
    if (!window.L?.map) throw new Error('Leaflet no está disponible.');
    return window.L;
  }).catch(error => {
    hoja.remove();
    codigo.remove();
    carga = undefined;
    throw error;
  });

  return carga;
}
