import { useState } from 'react';
import { useConsulta } from '../../Servicios/useConsulta';
import { GenerarClave } from '../../Compartido/GenerarClave';
import { VistaConsulta } from '../../Compartido/Componentes/VistaConsulta';
import { SinResultados } from '../../Compartido/Componentes/SinResultados';
import { Formulario } from '../../Compartido/Componentes/Formulario';
import { Solicitar } from '../../Servicios/Solicitar';
import { Campo } from '../../Compartido/Componentes/Campo';
import { FormatearMoneda } from '../../Compartido/Formato/FormatearMoneda';
import { Hoy } from '../../Compartido/Formato/Hoy';
import { CamposPlanificacionEntrega, LeerPlanificacionEntrega, useFranjaEntrega } from '../Entregas/CamposPlanificacionEntrega';

export function NuevoPedido({ parametros }) {
  const clientes = useConsulta('/clientes');
  const inventario = useConsulta('/inventario');
  const [clienteId, establecerClienteId] = useState(parametros.get('cliente') || '');
  const [envio, establecerEnvio] = useState(false);
  const [fechaEntrega, establecerFechaEntrega] = useState(Hoy);
  const seleccionFranja = useFranjaEntrega({ fecha: fechaEntrega, activo: envio });
  const [lineas, establecerLineas] = useState(() => [GenerarClave()]);
  const [valores, establecerValores] = useState({});
  const [clientesNuevos, establecerClientesNuevos] = useState([]);
  const [registrando, establecerRegistrando] = useState(false);
  function Cambiar(linea, campo, valor) { establecerValores(previo => ({ ...previo, [linea]: { ...previo[linea], [campo]: valor } })); }
  const [claveConfirmacion] = useState(GenerarClave);
  return <section className="panel panel-formulario"><h2>Nuevo pedido</h2>
    <VistaConsulta consulta={clientes}>{clientesBase => <VistaConsulta consulta={inventario}>{existencias => {
      const personas = [...clientesBase, ...clientesNuevos];
      // El tope descuenta lo ya pedido del mismo producto en otras líneas.
      function MaximoLinea(linea, existencias) {
        const producto = Number(valores[linea]?.producto);
        const disponible = existencias.find(elemento => elemento.producto.id === producto)?.disponible;
        if (disponible === undefined) return 100000;
        const otras = lineas.filter(otra => otra !== linea && Number(valores[otra]?.producto) === producto)
          .reduce((suma, otra) => suma + (Number(valores[otra]?.cantidad) || 0), 0);
        return Math.max(1, Math.min(100000, disponible - otras));
      }
      const total = lineas.reduce((suma, linea) => {
        const { producto, cantidad = 1 } = valores[linea] ?? {};
        const precio = existencias.find(elemento => elemento.producto.id === Number(producto))?.producto.precio ?? 0;
        return suma + precio * (Number(cantidad) || 0);
      }, 0);
      if (!personas.length || !existencias.some(elemento => elemento.disponible > 0))
        return <SinResultados>Para registrar un pedido necesitás al menos un cliente y un producto con existencias.</SinResultados>;
      return <>
      {registrando && <section className="panel-plegable" aria-label="Registrar cliente nuevo">
        <Formulario etiqueta="Guardar cliente y volver al pedido"
          acciones={<button type="button" onClick={() => establecerRegistrando(false)}>Cancelar cliente nuevo</button>} alEnviar={async formulario => {
          const creado = await Solicitar('/clientes', { metodo: 'POST', cuerpo: Object.fromEntries(formulario) });
          establecerClientesNuevos(previos => [...previos, creado]);
          establecerClienteId(String(creado.id));
          establecerRegistrando(false);
        }}>
          <h3>Cliente nuevo</h3>
          <div className="cuadricula-formulario">
            <Campo etiqueta="Nombre"><input name="nombre" maxLength="100" required /></Campo>
            <Campo etiqueta="Correo"><input name="correo" type="email" maxLength="100" required /></Campo>
            <Campo etiqueta="Teléfono"><input name="telefono" type="tel" maxLength="20" required /></Campo>
            <Campo etiqueta="Dirección"><input name="direccion" maxLength="200" /></Campo>
          </div>
        </Formulario>
      </section>}
      <Formulario clase="formulario-ancho" etiqueta="Confirmar pedido" deshabilitado={envio && !seleccionFranja.franja} alEnviar={async formulario => {
        const cuerpo = {
          claveConfirmacion, clienteId: Number(clienteId), canal: formulario.get("canal"),
          elementos: lineas.map(linea => ({ productoId: Number(formulario.get('producto-' + linea)), cantidad: Number(formulario.get('cantidad-' + linea)) })),
          entrega: envio ? {
            direccion: formulario.get("direccion"), fechaProgramada: formulario.get("fechaProgramada"),
            ...LeerPlanificacionEntrega(formulario, seleccionFranja.franja),
          } : null,
        };
        let resultado;
        try { resultado = await Solicitar('/pedidos', { metodo: 'POST', cuerpo }); }
        catch (fallo) { seleccionFranja.recargarDisponibilidad(); throw fallo; }
        const conservados = new URLSearchParams(parametros);
        conservados.delete('nuevo'); conservados.delete('cliente');
        window.location.hash = '/pedidos/' + resultado.id + (conservados.size ? '?' + conservados : '');
      }}>
        <div className="filtros">
          <Campo etiqueta="Cliente"><select required value={clienteId} onChange={evento => establecerClienteId(evento.target.value)}>
            <option value="">Seleccioná un cliente</option>
            {personas.map(persona => <option value={persona.id} key={persona.id}>{persona.nombre}</option>)}
          </select></Campo>
          {!registrando && <button type="button" onClick={() => establecerRegistrando(true)}>+ Cliente nuevo</button>}
          <Campo etiqueta="Canal"><select name="canal">{['Local', 'WhatsApp', 'Redes sociales', 'Tienda en línea'].map(canal =>
            <option key={canal}>{canal}</option>)}</select></Campo>
          <Campo etiqueta="Modalidad"><select value={envio ? 'envio' : 'retiro'} onChange={evento => establecerEnvio(evento.target.value === 'envio')}>
            <option value="retiro">Retiro en local</option><option value="envio">Envío</option>
          </select></Campo>
        </div>
        {lineas.map((linea, indice) => <div className="linea" key={linea}>
          <Campo etiqueta={'Producto ' + (indice + 1)}><select name={'producto-' + linea} required value={valores[linea]?.producto ?? ''}
            onChange={evento => Cambiar(linea, 'producto', evento.target.value)}>
            <option value="">Seleccioná un producto</option>
            {existencias.filter(elemento => elemento.disponible > 0).map(({ producto, disponible }) =>
              <option key={producto.id} value={producto.id}>{producto.nombre} · {FormatearMoneda(producto.precio)} · {disponible} disponibles</option>)}
          </select></Campo>
          <Campo etiqueta="Cantidad"><input type="number" name={'cantidad-' + linea} min="1" max={MaximoLinea(linea, existencias)} value={valores[linea]?.cantidad ?? '1'}
            onChange={evento => Cambiar(linea, 'cantidad', evento.target.value)} required /></Campo>
          {lineas.length > 1 && <button type="button" onClick={() => establecerLineas(lineas.filter(elemento => elemento !== linea))}>Quitar línea</button>}
        </div>)}
        {lineas.length < 100 && <button type="button" onClick={() => establecerLineas([...lineas, GenerarClave()])}>+ Agregar línea</button>}
        {envio && <section className="datos-entrega-pedido" aria-label="Datos de entrega">
          <h3>Entrega a domicilio</h3>
          <div className="cuadricula-formulario">
            <Campo etiqueta="Dirección"><input name="direccion" key={clienteId} defaultValue={personas.find(persona => persona.id === Number(clienteId))?.direccion}
              maxLength="200" required /></Campo>
            <Campo etiqueta="Fecha de entrega"><input type="date" name="fechaProgramada" min={Hoy()} value={fechaEntrega}
              onChange={evento => establecerFechaEntrega(evento.target.value)} required /></Campo>
          </div>
          <CamposPlanificacionEntrega key={clienteId} seleccionFranja={seleccionFranja} />
        </section>}
        <p className="total-pedido" aria-live="polite"><strong>Total estimado: {FormatearMoneda(total)}</strong></p>
      </Formulario></>;
    }}</VistaConsulta>}</VistaConsulta>
  </section>;
}
