import { useState } from 'react';
import { Tabla } from './Tabla';

const TAMANO_PAGINA = 8;

export function TablaPaginada({ columnas, filas, vacio }) {
  const [pagina, establecerPagina] = useState(0);
  const paginas = Math.ceil(filas.length / TAMANO_PAGINA);
  const actual = Math.min(pagina, Math.max(0, paginas - 1));
  const inicio = actual * TAMANO_PAGINA;
  return <>
    <Tabla columnas={columnas} filas={filas.slice(inicio, inicio + TAMANO_PAGINA)} vacio={vacio} />
    {filas.length > 0 && <div className="paginacion">
      <small>Mostrando {inicio + 1}–{Math.min(inicio + TAMANO_PAGINA, filas.length)} de {filas.length} resultados</small>
      {paginas > 1 && <div aria-label="Paginación">
        <button type="button" aria-label="Página anterior" disabled={actual === 0} onClick={() => establecerPagina(actual - 1)}>‹</button>
        <span aria-live="polite">{actual + 1} / {paginas}</span>
        <button type="button" aria-label="Página siguiente" disabled={actual === paginas - 1} onClick={() => establecerPagina(actual + 1)}>›</button>
      </div>}
    </div>}
  </>;
}
