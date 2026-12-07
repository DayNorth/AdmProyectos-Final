export function Indicadores({ entradas }) {
  return <div className="indicadores" style={{ '--cantidad-indicadores': entradas.length }}>
    {entradas.map(([etiqueta, valor, nota, simbolo]) =>
      <article className="indicador" key={etiqueta}>
        {simbolo && <span className="indicador-simbolo" aria-hidden="true">{simbolo}</span>}
        <span className="indicador-etiqueta">{etiqueta}</span>
        <strong>{valor}</strong><small>{nota}</small>
      </article>,
    )}
  </div>;
}
