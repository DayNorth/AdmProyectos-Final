import { EscribirCodigoEstado, LeerCodigoEstado } from '../../Servicios/ContratoHttp';
import { useState } from 'react';
import { useConsulta } from '../../Servicios/useConsulta';
import { TituloPagina } from '../../Compartido/Componentes/TituloPagina';
import { NuevoPedido } from './NuevoPedido';
import { Campo } from '../../Compartido/Componentes/Campo';
import { FiltroEstado } from '../../Compartido/Componentes/FiltroEstado';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { TablaPedidos } from './TablaPedidos';
import { Indicadores } from '../../Compartido/Componentes/Indicadores';
import { FormatearMoneda } from '../../Compartido/Formato/FormatearMoneda';
import { FormatearNumero } from '../../Compartido/Formato/FormatearNumero';
import { Hoy } from '../../Compartido/Formato/Hoy';

export function Pedidos({ parametros, filtrar }) {
  const pedidos = useConsulta('/orders');
  const [mostrarNuevo, establecerMostrarNuevo] = useState(parametros.has('nuevo'));
  const busqueda = parametros.get('q') || '';
  const estado = LeerCodigoEstado(parametros.get('estado') || '');
  function Coincide(pedido) {
    const campos = ['#' + pedido.id, pedido.cliente.nombre, ...pedido.lineas.map(linea => linea.producto.nombre)];
    return (!estado || pedido.estado === estado) && campos.some(campo => campo.toLowerCase().includes(busqueda.toLowerCase()));
  }
  return <>
    <TituloPagina titulo="Pedidos" descripcion="Administrá los pedidos de la floristería y consultá su estado.">
      <button className="principal" onClick={() => establecerMostrarNuevo(!mostrarNuevo)}>{mostrarNuevo ? 'Cerrar formulario' : '+ Nuevo pedido'}</button>
    </TituloPagina>
    {mostrarNuevo && <NuevoPedido parametros={parametros} />}
    <VistaConsulta consulta={pedidos}>{elementos => {
      const mes = Hoy().slice(0, 7);
      const deEsteMes = elementos.filter(pedido => pedido.fechaPedido.startsWith(mes));
      const entregados = deEsteMes.filter(pedido => pedido.estado === 'Entregado');
      const promedio = entregados.length ? entregados.reduce((suma, pedido) => suma + pedido.total, 0) / entregados.length : null;
      const filtrados = elementos.filter(Coincide);
      return <>
      <section className="panel panel-listado">
      <div className="filtros">
        <Campo etiqueta="Buscar pedido"><input type="search" placeholder="Número, cliente o producto" value={busqueda}
          onChange={evento => filtrar('q', evento.target.value)} /></Campo>
        <FiltroEstado valor={estado} alCambiar={valor => filtrar('estado', EscribirCodigoEstado(valor))} />
        <small className="contador-listado">{FormatearNumero(filtrados.length)} pedidos</small>
      </div>
      <TablaPedidos pedidos={filtrados} busqueda={parametros.toString()} paginada />
    </section>
      <Indicadores entradas={[
        ['Pedidos este mes', FormatearNumero(deEsteMes.length), 'Todos los estados', '▤'],
        ['Pendientes', FormatearNumero(elementos.filter(pedido => pedido.estado === 'Pendiente').length), 'Por preparar', '◷'],
        ['Valor promedio', FormatearMoneda(promedio), 'Pedidos entregados este mes', '₡'],
      ]} />
    </>;
  }}</VistaConsulta>
  </>;
}
