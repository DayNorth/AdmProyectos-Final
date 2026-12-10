import { useState } from 'react';
import { Campo } from '../../Compartido/Componentes/Campo';
import { Indicadores } from '../../Compartido/Componentes/Indicadores';
import { SinResultados } from '../../Compartido/Componentes/SinResultados';
import { Tabla } from '../../Compartido/Componentes/Tabla';
import { FormatearFecha } from '../../Compartido/Formato/FormatearFecha';
import { FormatearMoneda } from '../../Compartido/Formato/FormatearMoneda';
import { FormatearNumero } from '../../Compartido/Formato/FormatearNumero';
import { DetallePronostico } from './DetallePronostico';
import { GraficoDemanda } from './GraficoDemanda';

export function PanelPronosticos({ datos, productoId, alSeleccionarProducto }) {
  const [viendoTodas, establecerViendoTodas] = useState(false);
  const disponibles = datos.elementos.filter(elemento => elemento.estimacion !== null);
  const destacados = disponibles.filter(elemento => elemento.estimacion > 0).slice(0, 4);
  const lider = destacados[0];
  const seleccionado = datos.elementos.find(elemento => String(elemento.productoId) === productoId)
    ?? lider ?? datos.elementos[0];
  const faltantes = disponibles.filter(elemento => elemento.reposicion > 0)
    .map(elemento => ({ ...elemento, diasStock: Math.floor(elemento.disponible * datos.horizonte / elemento.estimacion) }))
    .sort((primero, segundo) => primero.diasStock - segundo.diasStock || segundo.reposicion - primero.reposicion);
  const estimacion = disponibles.reduce((suma, elemento) => suma + elemento.estimacion, 0);
  const valorizados = disponibles.filter(elemento => elemento.valorEstimado != null);
  const valor = valorizados.reduce((suma, elemento) => suma + elemento.valorEstimado, 0);

  return <>
    <section className="panel pronosticos-reposicion">
      <div className="pronosticos-encabezado">
        <div><h2>Qué reponer en los próximos {datos.horizonte} días</h2><p>Según la demanda estimada y las existencias actuales.</p></div>
        <a className="boton" href="#/inventario">Ver inventario</a>
      </div>
      {faltantes.length ? <div className="pronosticos-recomendaciones">
        {faltantes.slice(0, 6).map(elemento => {
          const prioridad = elemento.diasStock <= datos.horizonte / 2 ? 'Alta' : 'Media';
          return <article key={elemento.productoId} aria-current={seleccionado?.productoId === elemento.productoId || undefined}>
            <div><span className={'pronosticos-prioridad ' + prioridad.toLowerCase()}>Prioridad {prioridad.toLowerCase()}</span>
              <button type="button" aria-pressed={seleccionado?.productoId === elemento.productoId}
                onClick={() => alSeleccionarProducto(String(elemento.productoId))}><strong>{elemento.producto}</strong></button></div>
            <p>{elemento.diasStock === 0 ? 'Stock para menos de un día'
              : 'Stock para ' + elemento.diasStock + (elemento.diasStock === 1 ? ' día' : ' días')}</p>
            <strong>Reponer {FormatearNumero(elemento.reposicion)} uds.</strong>
          </article>;
        })}
      </div> : <SinResultados>{disponibles.length ? 'Sin faltantes previstos en este período.' : 'Historial insuficiente para sugerir reposición.'}</SinResultados>}
      <div className="pronosticos-detalle">
        <button type="button" aria-expanded={viendoTodas} onClick={() => establecerViendoTodas(!viendoTodas)}>
          {viendoTodas ? 'Ocultar estimaciones' : 'Ver estimaciones de todos los productos'}
        </button>
        {viendoTodas && <Tabla columnas={['Producto', 'Disponible', 'Demanda estimada', 'Reposición']}
          filas={datos.elementos.map(elemento => ({ id: elemento.productoId, celdas: [
            elemento.producto, elemento.disponible,
            elemento.estimacion === null ? 'Historial insuficiente' : FormatearNumero(elemento.estimacion),
            FormatearNumero(elemento.reposicion),
          ] }))} />}
      </div>
    </section>
    <div className="pronosticos-analisis">
      <section className="panel pronosticos-demanda">
        <div className="pronosticos-encabezado">
          <div><h2>Demanda prevista</h2><p>Unidades vendidas y estimadas por semana.</p></div>
          {seleccionado && <Campo etiqueta="Producto">
            <select value={String(seleccionado.productoId)} onChange={evento => alSeleccionarProducto(evento.target.value)}>
              {datos.elementos.map(elemento => <option key={elemento.productoId} value={elemento.productoId}>{elemento.producto}</option>)}
            </select>
          </Campo>}
        </div>
        {seleccionado ? <GraficoDemanda historial={seleccionado.historial} proyecciones={seleccionado.proyecciones} />
          : <SinResultados>Sin productos para pronosticar.</SinResultados>}
      </section>
      <section className="panel pronosticos-mayor-demanda">
        <div className="pronosticos-encabezado">
          <div><h2>Mayor demanda</h2><p>Productos destacados para {datos.horizonte} días.</p></div>
        </div>
        {destacados.length ? <ol className="pronosticos-ranking">
          {destacados.map(elemento => <li key={elemento.productoId}>
            <button type="button" aria-pressed={seleccionado?.productoId === elemento.productoId}
              onClick={() => alSeleccionarProducto(String(elemento.productoId))}>
              <span><strong>{elemento.producto}</strong><small>{FormatearNumero(elemento.estimacion)} uds.</small></span>
              <span className="pronosticos-ranking-pista" aria-hidden="true">
                <i style={{ width: (elemento.estimacion / lider.estimacion * 100) + '%' }} />
              </span>
            </button>
          </li>)}
        </ol> : <SinResultados>Sin demanda estimada para este período.</SinResultados>}
      </section>
    </div>
    <Indicadores entradas={[
      ['Demanda estimada', disponibles.length ? FormatearNumero(estimacion) + ' uds.' : '—', 'Unidades de venta del período', '▦'],
      ['Ventas proyectadas', FormatearMoneda(valorizados.length ? valor : null), 'A precios actuales de catálogo', '₡'],
      ['Producto líder', lider?.producto ?? 'Sin estimación', lider ? 'Est. ' + FormatearNumero(lider.estimacion) + ' uds.' : 'Mayor demanda del período', '◇'],
      ['Riesgo de faltante', disponibles.length ? faltantes.length + (faltantes.length === 1 ? ' producto' : ' productos') : '—', 'Requieren reposición', '!'],
    ]} />
    <p className="periodo pronosticos-corte">Corte {FormatearFecha(datos.corte)} · {datos.horizonte} días desde el {FormatearFecha(datos.inicio ?? datos.hoy)}.
      Las semanas parciales se prorratean por día.</p>
    {seleccionado && <DetallePronostico producto={seleccionado} />}
  </>;
}
