import { useEffect, useRef, useState } from 'react';
import { Campo } from '../../Compartido/Componentes/Campo';
import { CargarLeaflet } from './CargarLeaflet';
import { AgregarCalles } from './MontarMapas';

const CENTRO_INICIAL = [9.864, -83.921];

function CoordenadaValida(latitud, longitud) {
  return Number.isFinite(latitud) && Math.abs(latitud) <= 90
    && Number.isFinite(longitud) && Math.abs(longitud) <= 180;
}

export function SelectorUbicacion({ latitud, longitud }) {
  const contenedor = useRef(null);
  const mapaActivo = useRef(null);
  const marcador = useRef(null);
  const [punto, establecerPunto] = useState(() => CoordenadaValida(latitud, longitud) ? [latitud, longitud] : null);
  const [estado, establecerEstado] = useState('cargando');
  const [callesFallidas, establecerCallesFallidas] = useState(false);
  const [entrada, establecerEntrada] = useState('');
  const [error, establecerError] = useState('');

  useEffect(() => {
    let activo = true;
    CargarLeaflet().then(leaflet => {
      if (!activo) return;
      const mapa = leaflet.map(contenedor.current, { scrollWheelZoom: false, maxZoom: 19 });
      mapaActivo.current = mapa;
      AgregarCalles(leaflet, mapa, () => { if (activo) establecerCallesFallidas(true); });
      mapa.setView(CoordenadaValida(latitud, longitud) ? [latitud, longitud] : CENTRO_INICIAL, 12);
      mapa.on('click', evento => {
        const posicion = evento.latlng.wrap();
        establecerPunto([posicion.lat, posicion.lng]);
        establecerError('');
      });
      marcador.current = leaflet.marker(mapa.getCenter(), { interactive: false, keyboard: false });
      establecerEstado('listo');
    }).catch(() => {
      if (!activo) return;
      mapaActivo.current?.remove();
      mapaActivo.current = null;
      establecerEstado('error');
    });
    return () => {
      activo = false;
      mapaActivo.current?.remove();
      mapaActivo.current = null;
      marcador.current = null;
    };
  }, [latitud, longitud]);

  useEffect(() => {
    if (estado === 'listo' && punto && marcador.current) marcador.current.setLatLng(punto).addTo(mapaActivo.current);
  }, [estado, punto]);

  function UsarCentro() {
    const centro = mapaActivo.current.getCenter().wrap();
    establecerPunto([centro.lat, centro.lng]);
    establecerError('');
  }

  function UsarCoordenadas() {
    const partes = entrada.split(',').map(valor => valor.trim());
    const [norte, este] = partes.map(Number);
    if (partes.length !== 2 || partes.some(valor => !valor) || !CoordenadaValida(norte, este)) {
      establecerError('Ingresá latitud y longitud válidas, separadas por una coma.');
      return;
    }
    establecerPunto([norte, este]);
    mapaActivo.current?.setView([norte, este], 15);
    establecerError('');
  }

  return <div className="selector-ubicacion">
    <strong>Ubicación de entrega</strong>
    {estado === 'cargando' && <p role="status">Cargando mapa…</p>}
    {estado === 'error' && <p role="status">El mapa no cargó. Podés ingresar las coordenadas.</p>}
    {callesFallidas && estado === 'listo' && <p role="status">No se pudieron cargar algunas calles.</p>}
    <div className="mapa-leaflet mapa-ubicacion" role="region" aria-label="Mapa para marcar la entrega"
      hidden={estado === 'error'} ref={contenedor} />
    <div className="acciones">
      {estado === 'listo' && <button type="button" onClick={UsarCentro}>Marcar centro del mapa</button>}
      <small role="status">{punto ? 'Ubicación marcada.' : estado === 'listo' ? 'Tocá el mapa para marcar el destino.' : ''}</small>
    </div>
    <details open={estado === 'error' ? true : undefined}>
      <summary>Ingresar coordenadas</summary>
      <div className="acciones">
        <Campo etiqueta="Latitud y longitud"><input value={entrada} onChange={evento => establecerEntrada(evento.target.value)}
          placeholder="9.864, -83.921" /></Campo>
        <button type="button" onClick={UsarCoordenadas}>Usar coordenadas</button>
      </div>
      {error && <p role="alert" className="fallo">{error}</p>}
    </details>
    <input type="hidden" name="latitud" value={punto?.[0] ?? ''} />
    <input type="hidden" name="longitud" value={punto?.[1] ?? ''} />
  </div>;
}
