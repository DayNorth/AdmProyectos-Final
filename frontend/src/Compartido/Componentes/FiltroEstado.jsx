import { ETIQUETAS_ESTADO } from './ETIQUETAS_ESTADO';
import { Campo } from './Campo';

export function FiltroEstado({ valor, alCambiar, entregas = false }) {
  const estados = entregas ? ["Pendiente", "EnCamino", "Entregado"] : Object.keys(ETIQUETAS_ESTADO);
  return <Campo etiqueta="Estado"><select value={valor} onChange={evento => alCambiar(evento.target.value)}>
    <option value="">Todos los estados</option>
    {estados.map(estado => <option key={estado} value={estado}>{ETIQUETAS_ESTADO[estado]}</option>)}
  </select></Campo>;
}
