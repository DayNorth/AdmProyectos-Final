import { useRef } from 'react';
import { Campo } from './Campo';
import { FormatearFecha } from '../Formato/FormatearFecha';
import { Hoy } from '../Formato/Hoy';

export function PeriodoActual() {
  const hasta = Hoy();
  return { desde: hasta.slice(0, 7) + '-01', hasta };
}

export function SelectorPeriodo({ periodo, alAplicar }) {
  const desplegable = useRef(null);
  return <details className="selector-periodo" ref={desplegable}>
    <summary><span aria-hidden="true">▦</span> {FormatearFecha(periodo.desde)} – {FormatearFecha(periodo.hasta)}</summary>
    <form className="panel selector-periodo-formulario" key={periodo.desde + periodo.hasta} onSubmit={evento => {
      evento.preventDefault();
      alAplicar(Object.fromEntries(new FormData(evento.currentTarget)));
      desplegable.current.open = false;
    }}>
      <Campo etiqueta="Desde"><input name="desde" type="date" defaultValue={periodo.desde} required /></Campo>
      <Campo etiqueta="Hasta"><input name="hasta" type="date" defaultValue={periodo.hasta} required /></Campo>
      <button className="principal">Aplicar período</button>
    </form>
  </details>;
}
