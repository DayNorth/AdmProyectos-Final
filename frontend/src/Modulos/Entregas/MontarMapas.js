const TESELAS = 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
const ATRIBUCION = '© <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>';
const COLORES = ['#285d4a', '#514293'];

export function AgregarCalles(leaflet, mapa, alFallarTeselas) {
  mapa.attributionControl.setPrefix('<a href="https://leafletjs.com/">Leaflet</a>');
  leaflet.tileLayer(TESELAS, { attribution: ATRIBUCION, maxZoom: 19, keepBuffer: 1,
    referrerPolicy: 'strict-origin-when-cross-origin',
  }).on('tileerror', alFallarTeselas).addTo(mapa);
}

export function TieneCoordenadas({ latitud, longitud }) {
  return Number.isFinite(latitud) && Number.isFinite(longitud);
}

function Punto({ latitud, longitud }) {
  return [latitud, longitud];
}

export function ColorVehiculo(vehiculos, nombre) {
  return COLORES[vehiculos.indexOf(nombre) % COLORES.length];
}

export function MontarMapas(leaflet, contenedores, modos, bodega, nombreBodega, vehiculos, alFallarTeselas) {
  const ventanas = [];
  try {
    modos.forEach(({ rutas, discontinua }, indice) => {
      const contenedor = contenedores[indice];
      const mapa = leaflet.map(contenedor, { scrollWheelZoom: false, maxZoom: 19 });
      ventanas.push(mapa);
      AgregarCalles(leaflet, mapa, alFallarTeselas);
      leaflet.control.scale({ imperial: false }).addTo(mapa);

      const grupos = new Map();
      rutas.forEach(ruta => {
        const color = ColorVehiculo(vehiculos, ruta.vehiculo);
        leaflet.polyline([bodega, ...ruta.paradas, bodega].map(Punto),
          { color, weight: 4, dashArray: discontinua ? '8 6' : undefined }).addTo(mapa);

        ruta.paradas.forEach((parada, indiceParada) => {
          const clave = Punto(parada).join(',');
          const grupo = grupos.get(clave) ?? { punto: Punto(parada), color, paradas: [] };
          grupo.paradas.push({ ...parada, orden: indiceParada + 1, vehiculo: ruta.vehiculo });
          grupos.set(clave, grupo);
        });
      });

      const claveBodega = Punto(bodega).join(',');
      const entregasEnBodega = grupos.get(claveBodega)?.paradas ?? [];
      grupos.delete(claveBodega);
      AgregarMarcador(leaflet, mapa, contenedor.ownerDocument, Punto(bodega), 'B', 'Bodega · salida y regreso',
        [nombreBodega, ...entregasEnBodega.map(EtiquetaParada)], '#244636');
      for (const grupo of grupos.values()) {
        const [primera] = grupo.paradas;
        const numero = grupo.paradas.length === 1 ? String(primera.orden) : '×' + grupo.paradas.length;
        const etiquetas = grupo.paradas.map(EtiquetaParada);
        AgregarMarcador(leaflet, mapa, contenedor.ownerDocument, grupo.punto, numero, etiquetas.join(' / '), etiquetas, grupo.color);
      }
    });

    const puntos = modos.flatMap(({ rutas }) => rutas.flatMap(ruta => ruta.paradas));
    const limites = leaflet.latLngBounds([bodega, ...puntos].map(Punto));
    const centro = limites.getCenter();
    const zoom = Math.min(17, ...ventanas.map(mapa => mapa.getBoundsZoom(limites, false, [64, 64])));
    ventanas.forEach(mapa => mapa.setView(centro, zoom, { animate: false }));

    let sincronizando = false;
    ventanas.forEach(mapa => mapa.on('moveend', () => {
      if (sincronizando) return;
      sincronizando = true;
      try {
        ventanas.filter(otra => otra !== mapa)
          .forEach(otra => otra.setView(mapa.getCenter(), mapa.getZoom(), { animate: false }));
      } finally {
        sincronizando = false;
      }
    }));
  } catch (error) {
    ventanas.forEach(mapa => mapa.remove());
    throw error;
  }

  return () => ventanas.forEach(mapa => mapa.remove());
}

function EtiquetaParada(parada) {
  return parada.vehiculo + ' · parada ' + parada.orden + ' · #' + parada.pedidoId + ' ' + parada.direccion;
}

function AgregarMarcador(leaflet, mapa, documento, punto, numero, etiqueta, lineas, color) {
  const insignia = documento.createElement('span');
  insignia.textContent = numero;
  insignia.style.backgroundColor = color;

  const detalle = documento.createElement('div');
  for (const linea of lineas) {
    const parrafo = documento.createElement('p');
    parrafo.textContent = linea;
    detalle.append(parrafo);
  }

  const icono = leaflet.divIcon({ className: 'mapa-leaflet-marca', html: insignia, iconSize: [24, 24], iconAnchor: [12, 12] });
  leaflet.marker(punto, { icon: icono, title: etiqueta, alt: etiqueta })
    .addTo(mapa).bindPopup(detalle);
}
