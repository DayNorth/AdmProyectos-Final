import { FormatearFecha } from '../../Compartido/Formato/FormatearFecha';
import { FormatearNumero } from '../../Compartido/Formato/FormatearNumero';
import { SinResultados } from '../../Compartido/Componentes/SinResultados';

export function GraficoDemanda({ historial, proyecciones }) {
  const semanas = [
    ...historial.slice(-6).map(punto => ({ ...punto, serie: 'historico' })),
    ...proyecciones.map(punto => ({ ...punto, serie: 'estimado' })),
  ];
  const mayor = Math.max(1, ...semanas.map(punto => punto.cantidad ?? 0));
  const paso = Math.ceil(mayor / 4);
  const maximo = paso * 4;

  return <>
    <ul className="pronosticos-leyenda" aria-hidden="true">
      <li className="historico">Histórico</li>
      <li className="estimado">Pronóstico</li>
    </ul>
    {semanas.some(punto => punto.cantidad !== null) ? <div className="pronosticos-grafico"
      role="img" aria-label="Unidades vendidas por semana y unidades previstas para las próximas semanas. Consultá los valores en Datos del pronóstico.">
      <div className="pronosticos-eje" aria-hidden="true">
        {[4, 3, 2, 1, 0].map(nivel => <span key={nivel}>{FormatearNumero(nivel * paso)}</span>)}
      </div>
      <div className="pronosticos-columnas" aria-hidden="true">
        {semanas.map(({ semana, cantidad, serie }) => <div className={'pronosticos-columna ' + serie} key={serie + semana}>
          {cantidad !== null && <i style={{ height: (cantidad / maximo * 100) + '%' }}
            title={FormatearFecha(semana) + ' · ' + FormatearNumero(cantidad) + ' unidades'} />}
          <span>{semana.slice(8)}/{semana.slice(5, 7)}</span>
        </div>)}
      </div>
    </div> : <SinResultados>Historial insuficiente.</SinResultados>}
  </>;
}

