const FORMATO_NUMERO = new Intl.NumberFormat('es-CR', { maximumFractionDigits: 2 });

export function FormatearNumero(valor) { return valor == null ? '—' : FORMATO_NUMERO.format(valor); }
