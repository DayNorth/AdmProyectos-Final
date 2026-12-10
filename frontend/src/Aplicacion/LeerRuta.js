export function LeerRuta() {
  const [ruta, consulta] = window.location.hash.slice(1).split('?');
  const [, seccion, id] = ruta.split('/');
  return { seccion: seccion || 'inicio', id, parametros: new URLSearchParams(consulta) };
}
