import { useState } from 'react';
import { Solicitar } from '../../Servicios/Solicitar';

export function AccionesPedido({ pedido, alCambiar, soloEntrega = false }) {
  const [error, establecerError] = useState('');
  const [enCurso, establecerEnCurso] = useState(false);
  const acciones = [];
  if (pedido.estado === "Pendiente") acciones.push(["Preparar", 'Preparar pedido']);
  if (pedido.estado === "EnPreparacion") acciones.push(pedido.entrega ? ["Iniciar", 'Iniciar entrega'] : ["Completar", 'Completar retiro']);
  if (pedido.estado === "EnCamino") acciones.push(["Completar", 'Marcar como entregado']);
  if (!soloEntrega && ["Pendiente", "EnPreparacion"].includes(pedido.estado)) acciones.push(["Cancelar", 'Cancelar pedido']);

  async function Cambiar(accion) {
    establecerEnCurso(true);
    establecerError('');
    try {
      await Solicitar('/orders/' + pedido.id + '/status', { metodo: 'POST', cuerpo: { accion } });
      alCambiar();
    } catch (fallo) { establecerError(fallo.message); }
    finally { establecerEnCurso(false); }
  }

  return <div className="acciones">{acciones.map(([accion, etiqueta]) =>
    <button key={accion} className={accion === "Cancelar" ? 'boton-peligro' : 'principal'} disabled={enCurso} onClick={() => Cambiar(accion)}>
      {etiqueta}
    </button>)}
    {error && <p className="fallo" role="alert">{error}</p>}
  </div>;
}
