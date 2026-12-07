import { FormatearMoneda } from '../Formato/FormatearMoneda';
import { FormatearFecha } from '../Formato/FormatearFecha';
import { SinResultados } from './SinResultados';

const ANCHO = 600;
const ALTO = 170;
const FECHA_EJE = new Intl.DateTimeFormat('es-CR', { day: 'numeric', month: 'short', timeZone: 'UTC' });

export function TendenciaVentas({ semanas, titulo = 'Ventas por semana' }) {
  const maximo = Math.max(1, ...semanas.map(semana => semana.ventas));
  const puntos = semanas.map(({ ventas }, indice) => [
    semanas.length === 1 ? ANCHO / 2 : indice * ANCHO / (semanas.length - 1),
    ALTO - ventas / maximo * (ALTO - 5),
  ]);
  const trayectoria = puntos.map(punto => punto.join(',')).join(' ');
  const salto = Math.max(1, Math.ceil(semanas.length / 6));

  return <section className="panel tendencia-ventas">
    <header className="encabezado-seccion">
      <div><h2>{titulo}</h2><small>Pedidos entregados en el período</small></div>
      <span className="leyenda-ingresos">Ingresos</span>
    </header>
    {semanas.length ? <>
      <div className="tendencia-area" aria-hidden="true">
        <div className="tendencia-eje">{[4, 3, 2, 1, 0].map(nivel =>
          <span key={nivel}>{FormatearMoneda(Math.round(maximo * nivel / 4))}</span>)}</div>
        <svg viewBox={`0 0 ${ANCHO} ${ALTO}`} preserveAspectRatio="none">
          <polygon points={`${puntos[0][0]},${ALTO} ${trayectoria} ${puntos.at(-1)[0]},${ALTO}`} />
          <polyline points={trayectoria} vectorEffect="non-scaling-stroke" />
          {puntos.filter((_, indice) => indice % salto === 0 || indice === puntos.length - 1)
            .map(([x, y]) => <circle key={x} cx={x} cy={y} r="3" vectorEffect="non-scaling-stroke" />)}
        </svg>
      </div>
      <div className="tendencia-fechas" aria-hidden="true">{semanas.filter((_, indice) => indice % salto === 0 || indice === semanas.length - 1)
        .map(({ semana }) => <span key={semana}>{FECHA_EJE.format(new Date(semana + 'T12:00:00Z'))}</span>)}</div>
      <ul className="solo-lectores" aria-label="Ingresos por semana">
        {semanas.map(semana => <li key={semana.semana}>{FormatearFecha(semana.semana)} · {FormatearMoneda(semana.ventas)}</li>)}
      </ul>
    </> : <SinResultados>Sin ventas en el período.</SinResultados>}
  </section>;
}
