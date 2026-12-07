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

export function NuevoPedido({ parametros }) {
  const clientes = useConsulta('/customers');
  const inventario = useConsulta('/inventory');
  const [clienteId, establecerClienteId] = useState('');
  const [envio, establecerEnvio] = useState(false);
  const [lineas, establecerLineas] = useState(() => [GenerarClave()]);
  const [claveConfirmacion] = useState(GenerarClave);
  return <section className="panel panel-formulario"><h2>Nuevo pedido</h2>
    <VistaConsulta consulta={clientes}>{personas => <VistaConsulta consulta={inventario}>{existencias => {
      if (!personas.length || !existencias.some(elemento => elemento.disponible > 0))
        return <SinResultados>Para registrar un pedido necesitás al menos un cliente y un producto con existencias.</SinResultados>;
      return <Formulario etiqueta="Confirmar pedido" alEnviar={async formulario => {
        const cuerpo = {
          claveConfirmacion, clienteId: Number(clienteId), canal: formulario.get("canal"),
          elementos: lineas.map(linea => ({ productoId: Number(formulario.get('producto-' + linea)), cantidad: Number(formulario.get('cantidad-' + linea)) })),
          entrega: envio ? {
            direccion: formulario.get("direccion"), fechaProgramada: formulario.get("fechaProgramada"),
            horaProgramada: formulario.get("horaProgramada") + ':00', responsable: formulario.get("responsable"),
          } : null,
        };
        const resultado = await Solicitar('/orders', { metodo: 'POST', cuerpo });
        window.location.hash = '/pedidos/' + resultado.id + (parametros.size ? '?' + parametros : '');
      }}>
        <div className="filtros">
          <Campo etiqueta="Cliente"><select required value={clienteId} onChange={evento => establecerClienteId(evento.target.value)}>
            <option value="">Seleccioná un cliente</option>
            {personas.map(persona => <option value={persona.id} key={persona.id}>{persona.nombre}</option>)}
          </select></Campo>
          <Campo etiqueta="Canal"><select name="canal">{['Local', 'WhatsApp', 'Redes sociales', 'Tienda en línea'].map(canal =>
            <option key={canal}>{canal}</option>)}</select></Campo>
          <Campo etiqueta="Modalidad"><select value={envio ? 'envio' : 'retiro'} onChange={evento => establecerEnvio(evento.target.value === 'envio')}>
            <option value="retiro">Retiro en local</option><option value="envio">Envío</option>
          </select></Campo>
        </div>
        {lineas.map((linea, indice) => <div className="linea" key={linea}>
          <Campo etiqueta={'Producto ' + (indice + 1)}><select name={'producto-' + linea} required>
            <option value="">Seleccioná un producto</option>
            {existencias.filter(elemento => elemento.disponible > 0).map(({ producto, disponible }) =>
              <option key={producto.id} value={producto.id}>{producto.nombre} · {FormatearMoneda(producto.precio)} · {disponible} disponibles</option>)}
          </select></Campo>
          <Campo etiqueta="Cantidad"><input type="number" name={'cantidad-' + linea} min="1" max="100000" defaultValue="1" required /></Campo>
          {lineas.length > 1 && <button type="button" onClick={() => establecerLineas(lineas.filter(elemento => elemento !== linea))}>Quitar línea</button>}
        </div>)}
        {lineas.length < 100 && <button type="button" onClick={() => establecerLineas([...lineas, GenerarClave()])}>+ Agregar línea</button>}
        {envio && <div className="cuadricula-formulario">
          <Campo etiqueta="Dirección"><input name="direccion" key={clienteId} defaultValue={personas.find(persona => persona.id === Number(clienteId))?.direccion}
            maxLength="200" required /></Campo>
          <Campo etiqueta="Responsable"><input name="responsable" maxLength="100" required /></Campo>
          <Campo etiqueta="Fecha de entrega"><input type="date" name="fechaProgramada" min={Hoy()} defaultValue={Hoy()} required /></Campo>
          <Campo etiqueta="Hora programada"><input type="time" name="horaProgramada" required /></Campo>
        </div>}
      </Formulario>;
    }}</VistaConsulta>}</VistaConsulta>
  </section>;
}
