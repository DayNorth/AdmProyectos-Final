import { useState } from 'react';
import { Solicitar } from '../../Servicios/Solicitar';

export function AccionesPedido({ pedido, alCambiar, soloEntrega = false }) {
  const [error, establecerError] = useState('');
  const [enCurso, establecerEnCurso] = useState(false);
  const [confirmandoCancelar, establecerConfirmandoCancelar] = useState(false);
  const acciones = [];
  if (pedido.estado === "Pendiente") acciones.push(["Preparar", 'Preparar pedido']);
  if (pedido.estado === "EnPreparacion") acciones.push(["MarcarListo", 'Marcar listo para entrega']);
  if (pedido.estado === "ListoParaEntrega") acciones.push(pedido.entrega ? ["Iniciar", 'Iniciar entrega'] : ["Completar", 'Completar retiro']);
  if (pedido.estado === "EnCamino") acciones.push(["Completar", 'Marcar como entregado']);
  if (pedido.estado === 'Entregado' && pedido.entrega?.vehiculoExpress && !pedido.entrega.regresoBodega)
    acciones.push(['RegistrarRegreso', 'Confirmar regreso a bodega']);
  if (!soloEntrega && ["Pendiente", "EnPreparacion", "ListoParaEntrega"].includes(pedido.estado)) acciones.push(["Cancelar", 'Cancelar pedido']);

  async function Cambiar(accion) {
    if (accion === 'Cancelar' && !confirmandoCancelar) { establecerConfirmandoCancelar(true); return; }
    establecerEnCurso(true);
    establecerError('');
    try {
      await Solicitar('/pedidos/' + pedido.id + '/estado', { metodo: 'POST', cuerpo: { accion } });
      alCambiar();
    } catch (fallo) { establecerError(fallo.message); }
    finally { establecerEnCurso(false); }
  }

  if (confirmandoCancelar) return <div className="acciones" role="alertdialog" aria-label="Confirmar cancelación">
    <p>Se cancelará el pedido #{pedido.id}. Las unidades volverán al inventario.</p>
    <button className="boton-peligro" disabled={enCurso} autoFocus onClick={() => Cambiar('Cancelar')}>Sí, cancelar pedido #{pedido.id}</button>
    <button disabled={enCurso} onClick={() => establecerConfirmandoCancelar(false)}>Volver</button>
    {error && <p className="fallo" role="alert">{error}</p>}
  </div>;

  return <div className="acciones">{acciones.map(([accion, etiqueta]) =>
    <button key={accion} className={accion === "Cancelar" ? 'boton-peligro' : 'principal'} disabled={enCurso} onClick={() => Cambiar(accion)}>
      {etiqueta}
    </button>)}
    {error && <p className="fallo" role="alert">{error}</p>}
  </div>;
}
