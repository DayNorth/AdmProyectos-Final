const NIVELES = { 'Stock bajo': 1, 'Stock crítico': 2 };

export function ActualizarAlertasInventario(estado, inventario) {
  const niveles = new Map();
  const visibles = new Set(estado.avisos.map(({ producto }) => producto.id));
  const avisos = [];

  for (const existencia of inventario) {
    const nivel = NIVELES[existencia.estado];
    if (!nivel) continue;

    const id = existencia.producto.id;
    niveles.set(id, nivel);
    if (nivel > (estado.niveles.get(id) ?? 0) || visibles.has(id)) avisos.push(existencia);
  }

  return { niveles, avisos };
}
