export function TituloPagina({ titulo, descripcion, children: hijos }) {
  return <div className="titulo-pagina"><div><h1>{titulo}</h1>{descripcion && <p>{descripcion}</p>}</div>{hijos}</div>;
}
