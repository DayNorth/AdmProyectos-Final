export function VistaConsulta({ consulta, children: hijos }) {
  if (consulta.error) return <div className="aviso" role="alert">
    <p>{consulta.error.message}</p><button type="button" onClick={consulta.Recargar}>Volver a intentar</button>
  </div>;
  if (consulta.datos === undefined) return <p className="vacio" role="status">Cargando…</p>;
  return hijos(consulta.datos);
}
