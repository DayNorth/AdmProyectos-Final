import { FormatearFecha } from '../../Compartido/Formato/FormatearFecha';
import { FormatearNumero } from '../../Compartido/Formato/FormatearNumero';
import { Tabla } from '../../Compartido/Componentes/Tabla';

export function DetallePronostico({ producto }) {
  return <details className="panel pronosticos-detalle">
    <summary>Datos del pronóstico · {producto.producto}</summary>
    <p>Evaluación del método (nivel reciente × índice estacional) en {producto.semanasEvaluadas} semanas ordinarias.
      Error absoluto medio: {FormatearNumero(producto.errorAbsolutoMedio)} unidades.
      Referencia de repetir la semana anterior: {FormatearNumero(producto.errorUltimaSemana)} unidades.</p>
    <h3>Pronóstico semanal</h3>
    <Tabla columnas={['Semana del', 'Unidades estimadas', 'Método']}
      filas={producto.proyecciones.map(punto => ({ id: punto.semana, celdas: [
        FormatearFecha(punto.semana), FormatearNumero(punto.cantidad), punto.metodo || '—',
      ] }))}
      vacio="Historial insuficiente." />
    <h3>Cobertura del histórico</h3>
    <Tabla columnas={['Semana del', 'Unidades', 'Origen', 'Evento']}
      filas={producto.historial.map(punto => ({ id: punto.semana, celdas: [
        FormatearFecha(punto.semana), FormatearNumero(punto.cantidad), punto.origen || 'Sin cobertura', punto.evento || '—',
      ] }))} />
  </details>;
}
