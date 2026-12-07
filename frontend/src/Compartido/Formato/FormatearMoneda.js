const FORMATO_MONEDA = new Intl.NumberFormat('es-CR', {
  style: 'currency', currency: 'CRC', maximumFractionDigits: 2, minimumFractionDigits: 0,
});

export function FormatearMoneda(valor) { return valor == null ? 'Sin datos' : FORMATO_MONEDA.format(valor); }
