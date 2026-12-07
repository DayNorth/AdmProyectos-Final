import { DetalleCliente } from './DetalleCliente';
import { ListaClientes } from './ListaClientes';

export function Clientes({ id, parametros, filtrar }) {
  if (id) return <DetalleCliente id={id} parametros={parametros} />;
  return <ListaClientes parametros={parametros} filtrar={filtrar} />;
}
