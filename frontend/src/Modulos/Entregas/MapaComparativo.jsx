import { useEffect, useMemo, useRef, useState } from 'react';
import { CargarLeaflet } from './CargarLeaflet';
import { MapaEsquematico } from './MapaEsquematico';
import { ColorVehiculo, MontarMapas, TieneCoordenadas } from './MontarMapas';

export function MapaComparativo({ resultado }) {
  const contenedores = useRef([]);
  const [carga, establecerCarga] = useState(null);
  const [callesFallidas, establecerCallesFallidas] = useState(null);
  const estado = carga?.resultado === resultado ? carga.estado : 'cargando';
  const { bodega, modos, vehiculos, hayRecorridos } = useMemo(() => {
    const bodega = { latitud: resultado.latitudDeposito, longitud: resultado.longitudDeposito };
    const modos = [
      { titulo: 'Ruta normal', rutas: resultado.rutasNormales, discontinua: true },
      { titulo: 'Ruta optimizada', rutas: resultado.rutas, discontinua: false },
    ].map(modo => ({ ...modo, rutas: modo.rutas.filter(ruta => ruta.paradas.length && ruta.paradas.every(TieneCoordenadas)) }));
    return {
      bodega, modos,
      vehiculos: [...new Set(modos.flatMap(modo => modo.rutas.map(ruta => ruta.vehiculo)))],
      hayRecorridos: TieneCoordenadas(bodega) && modos.some(modo => modo.rutas.length > 0),
    };
  }, [resultado]);

  useEffect(() => {
    if (!hayRecorridos) return;
    let activo = true;
    let desmontar;

    CargarLeaflet().then(leaflet => {
      if (!activo) return;
      desmontar = MontarMapas(leaflet, contenedores.current, modos, bodega, resultado.deposito, vehiculos,
        () => { if (activo) establecerCallesFallidas(resultado); });
      establecerCarga({ resultado, estado: 'listo' });
    }).catch(() => { if (activo) establecerCarga({ resultado, estado: 'error' }); });

    return () => { activo = false; desmontar?.(); };
  }, [bodega, hayRecorridos, modos, resultado, vehiculos]);

  if (!hayRecorridos) return null;

  return <>
    <section className="planificacion-parada" aria-label="Mapas interactivos" hidden={estado === 'error'}>
      <h3>Mapa de recorridos estimados</h3>
      <p className="periodo">Los mapas se desplazan y amplían juntos. Los trazos conectan las paradas en línea recta.</p>
      {estado === 'cargando' && <p role="status">Cargando mapas interactivos…</p>}
      {callesFallidas === resultado && <p role="status">Algunas calles no cargaron. Los recorridos siguen disponibles.</p>}
      <div className="comparacion-rutas">
        {modos.map(({ titulo, rutas, discontinua }, indice) => <figure className="mapa-recorrido" key={titulo}>
          <figcaption><strong>{titulo}</strong>{rutas.length === 0 && <small> · Sin entregas planificadas</small>}</figcaption>
          <div className="mapa-leaflet" role="region" aria-label={titulo + ' · mapa interactivo'}
            ref={contenedor => { contenedores.current[indice] = contenedor; }} />
          <ul className="mapa-leyenda" aria-label={'Vehículos de la ' + titulo.toLowerCase()}>
            <li>B · Bodega</li>
            {rutas.map(ruta => <li key={ruta.vehiculo}>
              <i aria-hidden="true" style={{ borderColor: ColorVehiculo(vehiculos, ruta.vehiculo), borderTopStyle: discontinua ? 'dashed' : 'solid' }} />
              {ruta.vehiculo}
            </li>)}
          </ul>
        </figure>)}
      </div>
    </section>
    {estado === 'error' && <>
      <p role="status">El mapa interactivo no se pudo cargar. Se muestra el plano de respaldo.</p>
      <MapaEsquematico resultado={resultado} />
    </>}
  </>;
}
