export function Hoy() {
  const horaCostaRica = Date.now() - 6 * 60 * 60 * 1000;
  return new Date(horaCostaRica).toISOString().slice(0, 10);
}
