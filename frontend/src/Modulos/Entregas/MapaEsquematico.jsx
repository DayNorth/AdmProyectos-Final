import { FormatearNumero } from '../../Compartido/Formato/FormatearNumero';

const ANCHO = 420;
const ALTO = 275;
const MARGEN = 40;
const KM_POR_GRADO = 111.195;
const COLORES = ['#285d4a', '#514293'];

function TieneCoordenadas({ latitud, longitud }) {
  return Number.isFinite(latitud) && Number.isFinite(longitud);
}

function CrearProyeccion(bodega, puntos) {
  const factorLongitud = Math.cos(bodega.latitud * Math.PI / 180);
  const PosicionLocal = punto => [
    (((punto.longitud - bodega.longitud + 540) % 360) - 180) * factorLongitud,
    bodega.latitud - punto.latitud,
  ];
  const posiciones = puntos.map(PosicionLocal);
  const ejes = [0, 1].map(indice => {
    const valores = posiciones.map(posicion => posicion[indice]);
    return [Math.min(...valores), Math.max(...valores)];
  });
  const [[xMin, xMax], [yMin, yMax]] = ejes;
  const escala = Math.min((ANCHO - 2 * MARGEN) / Math.max(xMax - xMin, .002),
    (ALTO - 2 * MARGEN) / Math.max(yMax - yMin, .002));
  const centroX = (xMin + xMax) / 2;
  const centroY = (yMin + yMax) / 2;
  const maximoKilometros = 80 * KM_POR_GRADO / escala;
  const unidad = 10 ** Math.floor(Math.log10(maximoKilometros));
  const kilometros = unidad * [5, 2, 1].find(paso => paso * unidad <= maximoKilometros);

  return {
    Proyectar(punto) {
      const [x, y] = PosicionLocal(punto);
      return [ANCHO / 2 + (x - centroX) * escala, ALTO / 2 + (y - centroY) * escala];
    },
    kilometros,
    longitudEscala: kilometros * escala / KM_POR_GRADO,
  };
}

export function MapaEsquematico({ resultado }) {
  const bodega = { latitud: resultado.latitudDeposito, longitud: resultado.longitudDeposito };
  const modos = [
    ['Ruta normal', resultado.rutasNormales, true],
    ['Ruta optimizada', resultado.rutas, false],
  ];
  const puntos = modos.flatMap(([, rutas]) => rutas.flatMap(ruta => ruta.paradas)).filter(TieneCoordenadas);
  if (!TieneCoordenadas(bodega) || puntos.length === 0) return null;

  const proyeccion = CrearProyeccion(bodega, [bodega, ...puntos]);
  const vehiculos = [...new Set(modos.flatMap(([, rutas]) => rutas.map(ruta => ruta.vehiculo)))];
  return <section className="planificacion-parada">
    <h3>Mapa de recorridos estimados</h3>
    <p className="periodo">Ambos mapas usan la misma escala. Las líneas unen las paradas en el orden indicado.</p>
    <div className="comparacion-rutas">
      {modos.map(([titulo, rutas, discontinua]) => <MapaRecorrido key={titulo} titulo={titulo}
        rutas={rutas} bodega={bodega} proyeccion={proyeccion} vehiculos={vehiculos} discontinua={discontinua} />)}
    </div>
  </section>;
}

function MapaRecorrido({ titulo, rutas, bodega, proyeccion, vehiculos, discontinua }) {
  const [baseX, baseY] = proyeccion.Proyectar(bodega);
  const recorridos = rutas.filter(ruta => ruta.paradas.length && ruta.paradas.every(TieneCoordenadas));
  const marcas = new Map();
  for (const ruta of recorridos) {
    ruta.paradas.forEach((parada, indice) => {
      const clave = parada.latitud + ',' + parada.longitud;
      const grupo = marcas.get(clave) ?? [];
      grupo.push({ parada, orden: indice + 1, vehiculo: ruta.vehiculo });
      marcas.set(clave, grupo);
    });
  }

  function Color(vehiculo) {
    return COLORES[vehiculos.indexOf(vehiculo) % COLORES.length];
  }

  return <figure className="mapa-recorrido">
    <figcaption><strong>{titulo}</strong></figcaption>
    {recorridos.length === 0 ? <p className="vacio">Sin paradas para mostrar.</p> : <>
      <svg viewBox={`0 0 ${ANCHO} ${ALTO}`} role="img" aria-label={titulo + ': bodega y paradas numeradas. El orden completo está en la tabla posterior.'}>
        <g className="mapa-referencia" aria-hidden="true">
          <text x={ANCHO - 23} y="21" textAnchor="middle">N ↑</text>
          <line x1="16" x2={16 + proyeccion.longitudEscala} y1={ALTO - 15} y2={ALTO - 15} />
          <text x="16" y={ALTO - 21}>{FormatearNumero(proyeccion.kilometros)} km</text>
        </g>
        {recorridos.map(ruta => <polyline key={ruta.vehiculo} className="mapa-trazo" stroke={Color(ruta.vehiculo)}
          strokeDasharray={discontinua ? '6 4' : undefined}
          points={[bodega, ...ruta.paradas, bodega].map(punto => proyeccion.Proyectar(punto).map(coordenada => coordenada.toFixed(2)).join(',')).join(' ')} />)}
        <g className="mapa-bodega" transform={`translate(${baseX} ${baseY})`}>
          <title>Bodega · salida y regreso</title><rect x="-11" y="-11" width="22" height="22" rx="5" /><text y="4">B</text>
        </g>
        {[...marcas.entries()].map(([clave, grupo]) => {
          const primero = grupo[0];
          const [x, y] = proyeccion.Proyectar(primero.parada);
          const xMarca = x === baseX && y === baseY ? x + 24 : x;
          return <g key={clave} className="mapa-marca" transform={`translate(${xMarca} ${y})`}>
            <title>{grupo.map(({ orden, parada, vehiculo }) => vehiculo + ' · parada ' + orden + ' · #' + parada.pedidoId + ' ' + parada.direccion).join(' / ')}</title>
            <circle r="10" stroke={Color(primero.vehiculo)} />
            <text y="4">{grupo.length === 1 ? primero.orden : '×' + grupo.length}</text>
          </g>;
        })}
      </svg>
      <ul className="mapa-leyenda" aria-label={'Vehículos de la ' + titulo.toLowerCase()}>
        <li>B · Bodega</li>
        {recorridos.map(ruta => <li key={ruta.vehiculo}>
          <i aria-hidden="true" style={{ borderColor: Color(ruta.vehiculo), borderTopStyle: discontinua ? 'dashed' : 'solid' }} />
          {ruta.vehiculo}
        </li>)}
      </ul>
    </>}
  </figure>;
}
