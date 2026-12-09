import { useState } from 'react';
import { Solicitar } from '../../Servicios/Solicitar';
import { Campo } from '../../Compartido/Componentes/Campo';
import { Formulario } from '../../Compartido/Componentes/Formulario';
import { useConsulta } from '../../Servicios/useConsulta';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';

export function AccionesPedido({ pedido, alCambiar, soloEntrega = false }) {
  const [error, establecerError] = useState('');
  const [enCurso, establecerEnCurso] = useState(false);
  const [asignando, establecerAsignando] = useState(false);
  const [confirmandoCancelar, establecerConfirmandoCancelar] = useState(false);
  const express = pedido.entrega?.franja === 'express';
  const acciones = [];
  if (pedido.estado === "Pendiente") acciones.push(["Preparar", 'Preparar pedido']);
  if (pedido.estado === "EnPreparacion") acciones.push(["MarcarListo", 'Marcar listo para entrega']);
  if (pedido.estado === "ListoParaEntrega") acciones.push(pedido.entrega ? ["Iniciar", 'Iniciar entrega'] : ["Completar", 'Completar retiro']);
  if (pedido.estado === "EnCamino") acciones.push(["Completar", 'Marcar como entregado']);
  if (pedido.estado === 'Entregado' && pedido.entrega?.vehiculoExpress && !pedido.entrega.regresoBodega)
    acciones.push(['RegistrarRegreso', 'Confirmar regreso a bodega']);
  if (!soloEntrega && ["Pendiente", "EnPreparacion", "ListoParaEntrega"].includes(pedido.estado)) acciones.push(["Cancelar", 'Cancelar pedido']);

  async function GuardarAccion(accion, responsable, vehiculo) {
    await Solicitar('/orders/' + pedido.id + '/status', { metodo: 'POST', cuerpo: { accion, responsable, vehiculo } });
    establecerAsignando(false);
    alCambiar();
  }

  async function Cambiar(accion) {
    if (accion === 'Cancelar' && !confirmandoCancelar) { establecerConfirmandoCancelar(true); return; }
    if (accion === 'Iniciar' && (express || pedido.entrega?.responsable === 'Sin asignar')) {
      establecerError('');
      establecerAsignando(true);
      return;
    }
    establecerEnCurso(true);
    establecerError('');
    try {
      await GuardarAccion(accion);
    } catch (fallo) { establecerError(fallo.message); }
    finally { establecerEnCurso(false); }
  }

  if (asignando && pedido.estado === 'ListoParaEntrega') return <div className="asignar-reparto">
    <Formulario etiqueta="Confirmar salida" alEnviar={formulario => {
      const vehiculo = formulario.get('vehiculo');
      if (express && !vehiculo) throw new Error('Seleccioná un vehículo.');
      return GuardarAccion('Iniciar', formulario.get('responsable'), vehiculo);
    }}>
      <Campo etiqueta="Responsable del reparto"><input name="responsable" maxLength="100" required autoFocus
        defaultValue={pedido.entrega.responsable === 'Sin asignar' ? '' : pedido.entrega.responsable} /></Campo>
      {express && <VehiculoExpress />}
      <button type="button" onClick={() => establecerAsignando(false)}>Volver</button>
    </Formulario>
  </div>;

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

function VehiculoExpress() {
  const jornada = useConsulta('/deliveries/schedule');
  return <VistaConsulta consulta={jornada}>{({ vehiculos }) =>
    <Campo etiqueta="Vehículo"><select name="vehiculo" required>
      <option value="">Seleccioná un vehículo</option>
      {vehiculos.map(vehiculo => <option key={vehiculo}>{vehiculo}</option>)}
    </select></Campo>
  }</VistaConsulta>;
}
