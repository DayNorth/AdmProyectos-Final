import { ETIQUETAS_ESTADO } from './ETIQUETAS_ESTADO';

export function EtiquetaEstado({ estado }) {
  return <span className={'etiqueta-estado ' + (estado === 'Stock bajo' ? 'advertencia' : estado === 'Stock crítico' ? 'peligro' : estado)}>
    {ETIQUETAS_ESTADO[estado] || estado}
  </span>;
}
