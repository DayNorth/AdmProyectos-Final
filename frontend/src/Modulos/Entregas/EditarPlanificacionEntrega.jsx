import { Formulario } from '../../Compartido/Componentes/Formulario';
import { Solicitar } from '../../Servicios/Solicitar';
import { CamposPlanificacionEntrega, LeerPlanificacionEntrega, useFranjaEntrega } from './CamposPlanificacionEntrega';

export function EditarPlanificacionEntrega({ pedidoId, entrega, alGuardar }) {
  const seleccionFranja = useFranjaEntrega({ entrega });
  return <Formulario etiqueta="Guardar ubicación y franja" deshabilitado={!seleccionFranja.franja} alEnviar={async formulario => {
    await Solicitar('/entregas/' + pedidoId + '/planificacion', {
      metodo: 'PUT', cuerpo: LeerPlanificacionEntrega(formulario, seleccionFranja.franja),
    });
    alGuardar();
  }}>
    <CamposPlanificacionEntrega entrega={entrega} seleccionFranja={seleccionFranja} />
  </Formulario>;
}
