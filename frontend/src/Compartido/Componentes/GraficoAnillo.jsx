import { FormatearNumero } from '../Formato/FormatearNumero';
import { SinResultados } from './SinResultados';

const COLORES = ['#315842', '#799c7d', '#d89fa2', '#cba45d', '#91a59c', '#9b887d'];

export function GraficoAnillo({ titulo, descripcion, centro, unidad, segmentos, formatear = FormatearNumero }) {
  const total = segmentos.reduce((suma, { valor }) => suma + valor, 0);
  let avance = 0;
  const franjas = segmentos.map(({ valor }, indice) => {
    const inicio = avance;
    avance += total ? valor / total * 100 : 0;
    return COLORES[indice % COLORES.length] + ' ' + inicio + '% ' + avance + '%';
  });

  return <section className="panel panel-anillo">
    <header className="encabezado-seccion"><div><h2>{titulo}</h2><small>{descripcion}</small></div></header>
    {total > 0 ? <div className="anillo-contenido">
      <div className="anillo" aria-hidden="true" style={{ background: 'conic-gradient(' + franjas.join(', ') + ')' }}>
        <div><strong>{centro}</strong><small>{unidad}</small></div>
      </div>
      <ul className="anillo-leyenda">{segmentos.map(({ etiqueta, valor }, indice) =>
        <li key={etiqueta}><i aria-hidden="true" style={{ background: COLORES[indice % COLORES.length] }} />
          <span>{etiqueta}</span><strong>{formatear(valor)}</strong></li>,
      )}</ul>
    </div> : <SinResultados>Sin datos en el período.</SinResultados>}
  </section>;
}
