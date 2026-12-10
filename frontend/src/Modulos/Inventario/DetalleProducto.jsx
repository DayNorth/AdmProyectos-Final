import { useEffect, useRef, useState } from 'react';
import { useConsulta } from '../../Servicios/useConsulta';
import { Tabla } from '../../Compartido/Componentes/Tabla';
import { FormatearFecha } from '../../Compartido/Formato/FormatearFecha';
import { Formulario } from '../../Compartido/Componentes/Formulario';
import { Solicitar } from '../../Servicios/Solicitar';
import { Campo } from '../../Compartido/Componentes/Campo';
import { Hoy } from '../../Compartido/Formato/Hoy';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';

export function DetalleProducto({ elemento, alCerrar, alCambiar }) {
  const [loteMerma, establecerLoteMerma] = useState(null);
  const { producto, lotes } = elemento;
  const titulo = useRef(null);
  useEffect(() => { titulo.current?.focus(); }, []);
  const proveedores = useConsulta('/productos/' + producto.id + '/proveedores');
  return <section className="panel panel-formulario"><div className="encabezado-seccion">
    <h2 ref={titulo} tabIndex={-1}>{producto.nombre} · Lotes</h2><button onClick={alCerrar}>Cerrar detalle</button>
  </div>
    <Tabla columnas={['Lote', 'Ingreso', 'Disponibles', '']}
      filas={lotes.map(lote => ({ id: lote.id, celdas: ['#' + lote.id, FormatearFecha(lote.fechaIngreso), lote.cantidad,
        lote.cantidad > 0 && <button onClick={() => establecerLoteMerma(lote.id)}>Registrar merma</button>,
      ] }))} />
    {loteMerma !== null && <Formulario clave={loteMerma} etiqueta="Guardar merma" alEnviar={async formulario => {
      await Solicitar('/lotes/' + loteMerma + '/mermas', { metodo: 'POST', cuerpo: {
        cantidad: Number(formulario.get("cantidad")), motivo: formulario.get("motivo"),
      } });
      establecerLoteMerma(null);
      alCambiar();
    }}>
      <h3>Merma del lote #{loteMerma}</h3><div className="filtros">
        <Campo etiqueta="Cantidad"><input type="number" name="cantidad" min="1" max={lotes.find(lote => lote.id === loteMerma)?.cantidad} required /></Campo>
        <Campo etiqueta="Motivo"><input name="motivo" maxLength="200" required /></Campo>
      </div>
    </Formulario>}
    <div className="formularios-detalle">
      <Formulario etiqueta="Registrar entrada" alEnviar={async formulario => {
        await Solicitar('/productos/' + producto.id + '/lotes', { metodo: 'POST', cuerpo: {
          cantidad: Number(formulario.get("cantidad")), fechaIngreso: formulario.get("fechaIngreso"),
        } });
        alCambiar();
      }}>
        <h3>Entrada de inventario</h3>
        <div className="filtros"><Campo etiqueta="Cantidad"><input type="number" name="cantidad" min="1" max="2147483647" required /></Campo>
          <Campo etiqueta="Fecha de ingreso"><input type="date" name="fechaIngreso" defaultValue={Hoy()} max={Hoy()} required /></Campo></div>
      </Formulario>
    </div>
    <details className="panel-plegable"><summary>Precio, costo y proveedores</summary>
    <div className="formularios-detalle">
      <Formulario etiqueta="Actualizar precio" alEnviar={async formulario => {
        await Solicitar('/productos/' + producto.id + '/precio', { metodo: 'PUT', cuerpo: { precio: Number(formulario.get("precio")) } });
        alCambiar();
      }}>
        <h3>Precio de catálogo</h3>
        <Campo etiqueta="Precio (₡)"><input name="precio" type="number" min="0" max="99999999.99" step="0.01" defaultValue={producto.precio} required /></Campo>
      </Formulario>
      <Formulario etiqueta="Actualizar costo" alEnviar={async formulario => {
        await Solicitar('/productos/' + producto.id + '/costo', { metodo: 'PUT', cuerpo: {
          costoUnitario: Number(formulario.get('costoUnitario')),
        } });
        alCambiar();
      }}>
        <h3>Costo de catálogo</h3>
        <p>Se guarda en los pedidos nuevos. {producto.costoSimulado && 'El costo actual es simulado.'}</p>
        <Campo etiqueta="Costo unitario (₡)"><input name="costoUnitario" type="number" min="0" max="99999999.99"
          step="0.01" defaultValue={producto.costoUnitario ?? ''} required /></Campo>
      </Formulario>
    </div>
    <div className="formularios-detalle"><div>
      <h3>Proveedores</h3>
      <VistaConsulta consulta={proveedores}>{contactos => <Tabla columnas={['Proveedor', 'Teléfono', 'Correo', 'Ubicación']}
        filas={contactos.map((proveedor, indice) => ({ id: indice, celdas: [proveedor.nombre, proveedor.telefono, proveedor.correo, proveedor.ubicacion] }))}
        vacio="Este producto no tiene proveedores asociados." />}</VistaConsulta>
    </div></div>
    </details>
  </section>;
}
