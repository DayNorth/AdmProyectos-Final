// Nombres del contrato HTTP que consumen las versiones anteriores.
const CAMPOS_HTTP = {
  nombre: 'name',
  correo: 'email',
  telefono: 'phone',
  direccion: 'address',
  categoria: 'category',
  descripcion: 'description',
  precio: 'price',
  stockMinimo: 'minimumStock',
  disponibleDesde: 'availableFrom',
  productoId: 'productId',
  fechaIngreso: 'receivedOn',
  cantidad: 'quantity',
  claveConfirmacion: 'confirmationKey',
  clienteId: 'customerId',
  fechaPedido: 'orderedOn',
  canal: 'channel',
  estado: 'status',
  lineas: 'lines',
  precioUnitario: 'unitPrice',
  asignaciones: 'allocations',
  loteId: 'lotId',
  fechaProgramada: 'scheduledOn',
  horaProgramada: 'scheduledAt',
  responsable: 'assignee',
  fechaEntrega: 'deliveredAt',
  elementos: 'items',
  disponible: 'available',
  ventas: 'sales',
  pedidos: 'orders',
  ticketPromedio: 'averageTicket',
  porSemana: 'byWeek',
  porCategoria: 'byCategory',
  semana: 'week',
  origen: 'source',
  evento: 'event',
  corte: 'cutoff',
  estimacion: 'estimate',
  reposicion: 'replenishment',
  historial: 'history',
  proyecciones: 'projections',
  semanasEvaluadas: 'evaluatedWeeks',
  errorAbsolutoMedio: 'meanAbsoluteError',
  errorUltimaSemana: 'lastWeekError',
  desde: 'from',
  hasta: 'to',
  periodo: 'period',
  resumen: 'summary',
  productosDisponibles: 'availableProducts',
  alertas: 'alerts',
  porEstado: 'byStatus',
  pedidosRecientes: 'recentOrders',
  horizonte: 'horizon',
  fechaRegistro: 'recordedOn',
  motivo: 'reason',
  ubicacion: 'location',
  contrasena: 'password',
  recordarme: 'rememberMe',
  accion: 'action',
  cliente: 'customer',
  producto: 'product',
  entrega: 'delivery',
  hoy: 'today',
  lotes: 'lots',
  cantidadPedidos: 'count',
  totalCompras: 'totalPurchases',
};

const CODIGOS_HTTP = {
  Pendiente: 'Pending',
  EnPreparacion: 'Preparing',
  ListoParaEntrega: 'Ready',
  EnCamino: 'OnTheWay',
  Entregado: 'Delivered',
  Cancelado: 'Cancelled',
  Preparar: 'Prepare',
  MarcarListo: 'MarkReady',
  Iniciar: 'Start',
  Completar: 'Complete',
  Cancelar: 'Cancel',
  RegistrarRegreso: 'ReturnToWarehouse',
};

const CAMPOS_APLICACION = Invertir(CAMPOS_HTTP);
const CODIGOS_APLICACION = Invertir(CODIGOS_HTTP);

function Invertir(mapa) {
  return Object.fromEntries(Object.entries(mapa).map(([clave, valor]) => [valor, clave]));
}

function Buscar(mapa, clave) {
  return Object.hasOwn(mapa, clave) ? mapa[clave] : clave;
}

function Convertir(valor, campos, codigos) {
  if (valor === null || typeof valor !== 'object') return valor;
  if (Array.isArray(valor)) return valor.map(elemento => Convertir(elemento, campos, codigos));

  return Object.fromEntries(Object.entries(valor).map(([clave, contenido]) => {
    const esCodigo = ['status', 'action', 'estado', 'accion'].includes(clave);
    const convertido = esCodigo && typeof contenido === 'string'
      ? Buscar(codigos, contenido) : Convertir(contenido, campos, codigos);
    return [Buscar(campos, clave), convertido];
  }));
}

export function CodificarSolicitud(cuerpo) {
  return Convertir(cuerpo, CAMPOS_HTTP, CODIGOS_HTTP);
}

export function DecodificarRespuesta(datos) {
  return Convertir(datos, CAMPOS_APLICACION, CODIGOS_APLICACION);
}

export function LeerCodigoEstado(codigo) {
  return Buscar(CODIGOS_APLICACION, codigo);
}

export function EscribirCodigoEstado(estado) {
  return Buscar(CODIGOS_HTTP, estado);
}
