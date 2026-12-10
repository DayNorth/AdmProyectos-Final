import { useState } from 'react';
import { useConsulta } from '../../Servicios/useConsulta';
import { Solicitar } from '../../Servicios/Solicitar';
import { Campo } from '../../Compartido/Componentes/Campo';
import { Formulario } from '../../Compartido/Componentes/Formulario';
import { EtiquetaEstado } from '../../Compartido/Componentes/EtiquetaEstado';
import { Marca } from '../../Compartido/Componentes/Marca';
import { TituloPagina } from '../../Compartido/Componentes/TituloPagina';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { Hoy } from '../../Compartido/Formato/Hoy';
import { SugerirFranja } from '../Entregas/FranjaEntrega';

export function Reparto({ sesion, alCerrarSesion }) {
  const [codigo, establecerCodigo] = useState('');
  const [errorCierre, establecerErrorCierre] = useState('');
  const jornada = useConsulta('/entregas/jornada');
  const franjas = jornada.datos?.franjas ?? [];
  const franja = codigo || (SugerirFranja(franjas, Hoy()) ?? franjas.at(-1))?.codigo;
  const ruta = useConsulta(franja ? '/reparto/ruta?franja=' + franja : null);

  async function Cambiar(pedidoId, accion) {
    await Solicitar('/reparto/entregas/' + pedidoId + '/estado', { metodo: 'POST', cuerpo: { accion } });
    ruta.Recargar();
  }

  async function CerrarSesion() {
    try { await Solicitar('/salir', { metodo: 'POST' }); alCerrarSesion(); }
    catch (error) { establecerErrorCierre(error.message); }
  }

  return <main className="contenido">
    <Marca />
    <TituloPagina titulo="Rutas de hoy" descripcion={'Entregas asignadas a: ' + sesion.vehiculo + '.'}>
      <div className="acciones">
        <Campo etiqueta="Franja de reparto"><select value={franja ?? ''} onChange={evento => establecerCodigo(evento.target.value)}>
          {franjas.map(opcion => <option key={opcion.codigo} value={opcion.codigo}>{opcion.nombre}</option>)}
        </select></Campo>
        <button type="button" onClick={ruta.Recargar}>Actualizar</button>
        <button type="button" onClick={CerrarSesion}>Cerrar sesión</button>
      </div>
    </TituloPagina>
    {errorCierre && <p role="alert" className="fallo">{errorCierre}</p>}
    <VistaConsulta consulta={franja ? ruta : jornada}>{({ paradas = [], otrasEnCamino = [], express = [] }) => <>
      {express.length > 0 && <Grupo titulo="Express" paradas={express} alCambiar={Cambiar} />}
      <Grupo titulo="Ruta propuesta" paradas={paradas} alCambiar={Cambiar} vacio="No tenés entregas en esta franja." />
      {otrasEnCamino.length > 0 && <Grupo titulo="En camino de otras franjas" paradas={otrasEnCamino} alCambiar={Cambiar} />}
    </>}</VistaConsulta>
  </main>;
}

const SIGUIENTE = {
  ListoParaEntrega: ['Iniciar', id => 'Iniciar entrega #' + id],
  EnCamino: ['Completar', id => 'Marcar #' + id + ' como entregado'],
};

function Grupo({ titulo, paradas, alCambiar, vacio }) {
  return <section className="panel resultado-rutas" aria-label={titulo}>
    <h2>{titulo}</h2>
    {paradas.length === 0 ? <p>{vacio}</p> : <ol>{paradas.map(parada => {
      // Solo un Express entregado espera una acción más: avisar que el vehículo volvió.
      const siguiente = SIGUIENTE[parada.estado]
        ?? (titulo === 'Express' && parada.estado === 'Entregado' ? ['RegistrarRegreso', id => 'Confirmar regreso a bodega (#' + id + ')'] : null);
      return <li key={parada.pedidoId} className="planificacion-parada">
        <strong>#{parada.pedidoId} · {parada.cliente}</strong> · {parada.direccion}
        {parada.llegadaEstimada && ' · llegada ' + parada.llegadaEstimada.slice(0, 5)} <EtiquetaEstado estado={parada.estado} />
        {siguiente && <Formulario key={siguiente[0]} etiqueta={siguiente[1](parada.pedidoId)}
          alEnviar={() => alCambiar(parada.pedidoId, siguiente[0])} />}
      </li>;
    })}</ol>}
  </section>;
}
