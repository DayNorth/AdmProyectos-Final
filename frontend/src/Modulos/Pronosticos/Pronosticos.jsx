import { useState } from 'react';
import { useConsulta } from '../../Servicios/useConsulta';
import { TituloPagina } from '../../Compartido/Componentes/TituloPagina';
import { Campo } from '../../Compartido/Componentes/Campo';
import { Formulario } from '../../Compartido/Componentes/Formulario';
import { Solicitar } from '../../Servicios/Solicitar';
import { Hoy } from '../../Compartido/Formato/Hoy';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { PanelPronosticos } from './PanelPronosticos';
import './pronosticos.css';

export function Pronosticos() {
  const [dias, establecerDias] = useState(7);
  const [inicio, establecerInicio] = useState(Hoy);
  const [productoId, establecerProductoId] = useState('');
  const consulta = useConsulta('/pronosticos?' + new URLSearchParams({ dias, inicio: inicio || Hoy() }));

  return <div className="pronosticos">
    <TituloPagina titulo="Pronósticos" descripcion="Anticipá la demanda y planificá tus compras con datos históricos.">
      <div className="pronosticos-periodo">
        <Campo etiqueta="Período">
          <select value={dias} onChange={evento => establecerDias(Number(evento.target.value))}>
            <option value="7">Próximos 7 días</option>
            <option value="14">Próximos 14 días</option>
            <option value="28">Próximos 28 días</option>
          </select>
        </Campo>
        <Campo etiqueta="Fecha de inicio"><input type="date" min={Hoy()} value={inicio}
          onChange={evento => establecerInicio(evento.target.value)} /></Campo>
      </div>
    </TituloPagina>
    <VistaConsulta consulta={consulta}>{datos => <PanelPronosticos datos={datos} productoId={productoId} alSeleccionarProducto={establecerProductoId} />}</VistaConsulta>
    <details className="panel pronosticos-detalle">
      <summary>Registrar cobertura semanal</summary>
      <p>Confirmá una semana completa cuando el registro de ventas esté verificado, incluso si no hubo ventas.</p>
      <Formulario etiqueta="Registrar semana" alEnviar={async formulario => {
        await Solicitar('/pronosticos/cobertura', { metodo: 'POST', cuerpo: Object.fromEntries(formulario) });
        consulta.Recargar();
      }}>
        <div className="cuadricula-formulario">
          <Campo etiqueta="Lunes de la semana"><input type="date" name="semana" max={Hoy()} required /></Campo>
          <Campo etiqueta="Evento comercial (opcional)"><input name="evento" maxLength="100" /></Campo>
        </div>
      </Formulario>
    </details>
  </div>;
}
