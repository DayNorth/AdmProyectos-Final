import { useState } from 'react';

const DESTINOS = [['pedidos', 'Pedidos'], ['clientes', 'Clientes'], ['inventario', 'Inventario']];

export function BusquedaGeneral({ seccion }) {
  const [busqueda, establecerBusqueda] = useState('');
  const [activa, establecerActiva] = useState(false);
  const termino = busqueda.trim();
  const destinoActual = DESTINOS.find(([destino]) => destino === seccion)?.[0] ?? 'pedidos';

  function Enlace(destino) {
    return '#/' + destino + '?' + new URLSearchParams({ q: termino });
  }

  return <form className="busqueda-general" role="search"
    onBlur={evento => { if (!evento.currentTarget.contains(evento.relatedTarget)) establecerActiva(false); }}
    onKeyDown={evento => { if (evento.key === 'Escape') establecerActiva(false); }}
    onSubmit={evento => {
      evento.preventDefault();
      if (termino) {
        window.location.hash = Enlace(destinoActual);
        establecerActiva(false);
      }
    }}>
    <input type="search" aria-label="Buscar pedidos, clientes o productos" placeholder="Buscar pedidos, clientes, productos…"
      value={busqueda} onFocus={() => establecerActiva(true)}
      onChange={evento => { establecerBusqueda(evento.target.value); establecerActiva(true); }} />
    <button type="submit" aria-label="Buscar" className="boton-buscar" disabled={!termino}><i aria-hidden="true" /></button>
    {activa && <ul className="busqueda-destinos">
      <li><small>Enter busca en {DESTINOS.find(([destino]) => destino === destinoActual)[1]}</small></li>
      {termino && DESTINOS.map(([destino, etiqueta]) => <li key={destino}>
        <a href={Enlace(destino)} onClick={() => establecerActiva(false)}>Buscar en {etiqueta}</a>
      </li>)}
    </ul>}
  </form>;
}
