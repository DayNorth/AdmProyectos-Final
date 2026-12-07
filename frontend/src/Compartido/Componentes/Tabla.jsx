import { SinResultados } from './SinResultados';

export function Tabla({ columnas, filas, vacio }) {
  if (!filas.length) return <SinResultados>{vacio || 'No hay resultados para esta consulta.'}</SinResultados>;
  return <div className="tabla-desplazable"><table>
    <thead><tr>{columnas.map(columna => <th scope="col" key={columna}>{columna}</th>)}</tr></thead>
    <tbody>{filas.map(({ id, celdas, destacado }) => <tr key={id} className={destacado ? 'fila-destacada' : undefined}>{celdas.map((celda, indice) => <td key={indice}>{celda}</td>)}</tr>)}</tbody>
  </table></div>;
}
