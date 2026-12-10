import { useState } from 'react';
import { useConsulta } from '../../Servicios/useConsulta';
import { TituloPagina } from '../../Compartido/Componentes/TituloPagina';
import { Formulario } from '../../Compartido/Componentes/Formulario';
import { Solicitar } from '../../Servicios/Solicitar';
import { Campo } from '../../Compartido/Componentes/Campo';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { TablaPaginada } from '../../Compartido/Componentes/TablaPaginada';
import { Indicadores } from '../../Compartido/Componentes/Indicadores';
import { FormatearNumero } from '../../Compartido/Formato/FormatearNumero';
import { FormatearMoneda } from '../../Compartido/Formato/FormatearMoneda';
import { EtiquetaEstado } from '../../Compartido/Componentes/EtiquetaEstado';
import { DetalleProducto } from './DetalleProducto';

export function Inventario({ parametros, filtrar }) {
  const consulta = useConsulta('/inventario');
  const [mostrarProducto, establecerMostrarProducto] = useState(false);
  const [idSeleccionado, establecerIdSeleccionado] = useState(null);
  const categoria = parametros.get('categoria') || '';
  const stockBajo = parametros.has('alerta');
  const busqueda = parametros.get('q') || '';
  return <>
    <TituloPagina titulo="Inventario" descripcion="Existencias por producto, entradas y saldos por lote.">
      <button className="principal" onClick={() => establecerMostrarProducto(!mostrarProducto)}>{mostrarProducto ? 'Cerrar formulario' : '+ Agregar producto'}</button>
    </TituloPagina>
    {mostrarProducto && <section className="panel panel-formulario"><h2>Agregar producto</h2>
      <Formulario etiqueta="Guardar producto" alEnviar={async formulario => {
        const costoUnitario = formulario.get('costoUnitario');
        await Solicitar('/productos', { metodo: 'POST', cuerpo: {
          nombre: formulario.get("nombre"), categoria: formulario.get("categoria"), descripcion: formulario.get("descripcion"),
          precio: Number(formulario.get("precio")), stockMinimo: Number(formulario.get("stockMinimo")),
          costoUnitario: costoUnitario === '' ? null : Number(costoUnitario),
        } });
        establecerMostrarProducto(false);
        consulta.Recargar();
      }}>
        <div className="cuadricula-formulario">
          <Campo etiqueta="Nombre"><input name="nombre" maxLength="100" required /></Campo>
          <Campo etiqueta="Categoría"><input name="categoria" maxLength="50" required /></Campo>
          <Campo etiqueta="Precio (₡)"><input type="number" name="precio" min="0" max="99999999.99" step="0.01" required /></Campo>
          <Campo etiqueta="Costo unitario opcional (₡)"><input type="number" name="costoUnitario" min="0" max="99999999.99" step="0.01" /></Campo>
          <Campo etiqueta="Stock mínimo"><input type="number" name="stockMinimo" min="0" max="2147483647" required /></Campo>
          <Campo etiqueta="Descripción"><input name="descripcion" maxLength="250" /></Campo>
        </div>
      </Formulario>
    </section>}
    <VistaConsulta consulta={consulta}>{elementos => {
      const categorias = [...new Set(elementos.map(elemento => elemento.producto.categoria))].sort();
      const alertas = elementos.filter(elemento => elemento.disponible < elemento.producto.stockMinimo);
      const filtrados = elementos.filter(elemento =>
        (!categoria || elemento.producto.categoria === categoria)
        && (!stockBajo || elemento.disponible < elemento.producto.stockMinimo)
        && elemento.producto.nombre.toLocaleLowerCase('es-CR').includes(busqueda.toLocaleLowerCase('es-CR')));
      return <>
        <section className="panel panel-listado">
        <div className="filtros">
          <Campo etiqueta="Buscar productos"><input type="search" placeholder="Nombre del producto" value={busqueda}
            onChange={evento => filtrar('q', evento.target.value)} /></Campo>
          <Campo etiqueta="Categoría"><select value={categoria} onChange={evento => filtrar('categoria', evento.target.value)}>
            <option value="">Todas las categorías</option>{categorias.map(nombre => <option key={nombre}>{nombre}</option>)}
          </select></Campo>
          <button type="button" aria-pressed={stockBajo} onClick={() => filtrar('alerta', stockBajo ? '' : '1')}>
            Bajo mínimo ({FormatearNumero(alertas.length)})</button>
          <small className="contador-listado">{FormatearNumero(filtrados.length)} productos</small>
        </div>
        <TablaPaginada key={parametros.toString()} columnas={['Producto', 'Categoría', 'Disponible', 'Stock mínimo', 'Precio', 'Estado', 'Acciones']}
          filas={filtrados.map(({ producto, disponible, estado }) => ({ id: producto.id,
            destacado: disponible < producto.stockMinimo, celdas: [<strong>{producto.nombre}</strong>, producto.categoria,
              <strong>{FormatearNumero(disponible)} uds.</strong>, FormatearNumero(producto.stockMinimo), FormatearMoneda(producto.precio), <EtiquetaEstado estado={estado} />,
              <button id={'ver-lotes-' + producto.id} onClick={() => establecerIdSeleccionado(producto.id)}>Ver lotes</button>,
            ] }))} />
        </section>
        <Indicadores entradas={[
          ['Productos registrados', FormatearNumero(elementos.length), categorias.length + ' categorías activas', '◇'],
          ['Unidades disponibles', FormatearNumero(elementos.reduce((suma, elemento) => suma + elemento.disponible, 0)), 'Inventario total actual', '▦'],
          ['Existencias suficientes', elementos.length ? FormatearNumero(100 * (elementos.length - alertas.length) / elementos.length) + '%' : '—', 'Productos en el mínimo o por encima', '✓'],
          ['Stock bajo', FormatearNumero(alertas.length), alertas.filter(elemento => elemento.estado === 'Stock crítico').length + ' en nivel crítico', '!'],
        ]} />
      </>;
    }}</VistaConsulta>
    {idSeleccionado !== null && <VistaConsulta consulta={consulta}>{elementos => {
      const elemento = elementos.find(registro => registro.producto.id === idSeleccionado);
      return elemento && <DetalleProducto key={idSeleccionado} elemento={elemento} alCerrar={() => {
        establecerIdSeleccionado(null);
        document.getElementById('ver-lotes-' + idSeleccionado)?.focus();
      }} alCambiar={consulta.Recargar} />;
    }}</VistaConsulta>}
  </>;
}
