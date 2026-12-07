export function GenerarClave() {
  if (crypto.randomUUID) return crypto.randomUUID();
  const octetos = crypto.getRandomValues(new Uint8Array(16));
  octetos[6] = (octetos[6] & 15) | 64;
  octetos[8] = (octetos[8] & 63) | 128;
  const hexadecimal = Array.from(octetos, valor => valor.toString(16).padStart(2, '0')).join('');
  return [hexadecimal.slice(0, 8), hexadecimal.slice(8, 12), hexadecimal.slice(12, 16), hexadecimal.slice(16, 20), hexadecimal.slice(20)].join('-');
}
