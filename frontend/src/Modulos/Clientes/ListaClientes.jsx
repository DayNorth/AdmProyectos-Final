import { useState } from 'react';
import { useConsulta } from '../../Servicios/useConsulta';
import { TituloPagina } from '../../Compartido/Componentes/TituloPagina';
import { Formulario } from '../../Compartido/Componentes/Formulario';
import { Solicitar } from '../../Servicios/Solicitar';
import { Campo } from '../../Compartido/Componentes/Campo';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { TablaPaginada } from '../../Compartido/Componentes/TablaPaginada';
import { Indicadores } from '../../Compartido/Componentes/Indicadores';
import { FormatearMoneda } from '../../Compartido/Formato/FormatearMoneda';
import { FormatearNumero } from '../../Compartido/Formato/FormatearNumero';

export function ListaClientes({ parametros, filtrar }) {
  const consulta = useConsulta('/customers/activity');
  const busqueda = parametros.get('q') || '';
  const [mostrarNuevo, establecerMostrarNuevo] = useState(false);
  return <>
    <TituloPagina titulo="Clientes" descripcion="Contactos e historial de pedidos.">
      <button className="principal" onClick={() => establecerMostrarNuevo(!mostrarNuevo)}>{mostrarNuevo ? 'Cerrar formulario' : '+ Nuevo cliente'}</button>
    </TituloPagina>
    {mostrarNuevo && <section className="panel panel-formulario"><h2>Nuevo cliente</h2>
      <Formulario etiqueta="Guardar cliente" alEnviar={async formulario => {
        await Solicitar('/customers', { metodo: 'POST', cuerpo: Object.fromEntries(formulario) });
        establecerMostrarNuevo(false);
        filtrar('q', formulario.get("nombre").trim());
        consulta.Recargar();
      }}>
        <div className="cuadricula-formulario">
          <Campo etiqueta="Nombre"><input name="nombre" maxLength="100" required /></Campo>
          <Campo etiqueta="Correo"><input name="correo" type="email" maxLength="100" required /></Campo>
          <Campo etiqueta="Teléfono"><input name="telefono" type="tel" maxLength="20" required /></Campo>
          <Campo etiqueta="Dirección"><input name="direccion" maxLength="200" /></Campo>
        </div>
      </Formulario>
    </section>}
    <VistaConsulta consulta={consulta}>{actividad => {
      const activos = actividad.filter(registro => registro.comprasRecientes > 0);
      const frecuentes = activos.filter(registro => registro.comprasRecientes >= 2).length;
      const promedio = activos.length ? activos.reduce((suma, registro) => suma + registro.importeReciente, 0) / activos.length : null;
      const filtrados = actividad.filter(({ cliente }) => [cliente.nombre, cliente.correo, cliente.telefono]
        .some(valor => valor.toLowerCase().includes(busqueda.toLowerCase())));
      return <>
        <Indicadores entradas={[
          ['Clientes activos', FormatearNumero(activos.length), 'Compraron en los últimos 90 días', '♙'],
          ['Clientes frecuentes', FormatearNumero(frecuentes), 'Dos o más compras en 90 días', '↻'],
          ['Compras por cliente', FormatearMoneda(promedio), 'Promedio por cliente activo en 90 días', '₡'],
        ]} />
        <section className="panel panel-listado">
          <div className="filtros"><Campo etiqueta="Buscar cliente"><input type="search" placeholder="Nombre, correo o teléfono"
            value={busqueda} onChange={evento => filtrar('q', evento.target.value)} /></Campo>
            <small className="contador-listado">{FormatearNumero(filtrados.length)} clientes</small>
          </div>
          <TablaPaginada key={busqueda} columnas={['Cliente', 'Teléfono', 'Correo', 'Dirección', 'Pedidos', 'Acciones']}
            filas={filtrados.map(({ cliente, pedidos }) => ({ id: cliente.id, celdas: [
              <span className="cliente-celda"><span className="avatar" aria-hidden="true">{cliente.nombre.split(/\s+/).slice(0, 2).map(palabra => palabra[0]).join('')}</span>
                <strong>{cliente.nombre}</strong></span>,
              cliente.telefono, cliente.correo, cliente.direccion || '—', FormatearNumero(pedidos),
              <a className="boton" href={'#/clientes/' + cliente.id + (parametros.size ? '?' + parametros : '')}>Ver detalles</a>,
            ] }))} />
        </section>
      </>;
    }}</VistaConsulta>
  </>;
}
