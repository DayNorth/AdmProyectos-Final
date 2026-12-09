import { useState, useEffect } from 'react';
import { LeerRuta } from './LeerRuta';
import { BusquedaGeneral } from './BusquedaGeneral';
import { AvisoInventario } from './AvisoInventario';
import { SECCIONES } from './SECCIONES';
import { Solicitar } from '../Servicios/Solicitar';
import { Panel } from '../Modulos/Panel/Panel';
import { DetallePedido } from '../Modulos/Pedidos/DetallePedido';
import { Pedidos } from '../Modulos/Pedidos/Pedidos';
import { Inventario } from '../Modulos/Inventario/Inventario';
import { Clientes } from '../Modulos/Clientes/Clientes';
import { Entregas } from '../Modulos/Entregas/Entregas';
import { Pronosticos } from '../Modulos/Pronosticos/Pronosticos';
import { Reportes } from '../Modulos/Reportes/Reportes';
import { Marca } from '../Compartido/Componentes/Marca';

const FECHA_CABECERA = new Intl.DateTimeFormat('es-CR', {
  timeZone: 'America/Costa_Rica', weekday: 'long', day: 'numeric', month: 'long',
});

function IconoMenu({ trazado }) {
  return <svg className="icono-menu" viewBox="0 0 24 24" fill="none" stroke="currentColor"
    strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true" focusable="false">
    <path d={trazado} />
  </svg>;
}

export function EspacioTrabajo({ sesion, alCerrarSesion }) {
  const [ruta, establecerRuta] = useState(LeerRuta);
  const [errorCierreSesion, establecerErrorCierreSesion] = useState('');
  const [cerrandoSesion, establecerCerrandoSesion] = useState(false);
  const [menuAbierto, establecerMenuAbierto] = useState(false);
  useEffect(() => {
    function LeerUbicacion() { establecerRuta(LeerRuta()); establecerMenuAbierto(false); window.scrollTo(0, 0); }
    window.addEventListener('hashchange', LeerUbicacion);
    return () => window.removeEventListener('hashchange', LeerUbicacion);
  }, []);
  const seccion = SECCIONES.find(([clave]) => clave === ruta.seccion) || SECCIONES[0];
  function Filtrar(nombre, valor) {
    const parametros = new URLSearchParams(ruta.parametros);
    if (valor) parametros.set(nombre, valor);
    else parametros.delete(nombre);
    const fragmento = '/' + seccion[0] + (parametros.size ? '?' + parametros : '');
    window.history.replaceState(null, '', '#' + fragmento);
    establecerRuta(LeerRuta());
  }
  async function CerrarSesion() {
    establecerCerrandoSesion(true);
    establecerErrorCierreSesion('');
    try { await Solicitar('/logout', { metodo: 'POST' }); alCerrarSesion(); }
    catch (error) { establecerErrorCierreSesion(error.message); }
    finally { establecerCerrandoSesion(false); }
  }
  const pagina = {
    dashboard: <Panel />,
    pedidos: ruta.id ? <DetallePedido id={ruta.id} parametros={ruta.parametros} /> : <Pedidos parametros={ruta.parametros} filtrar={Filtrar} />,
    inventario: <Inventario parametros={ruta.parametros} filtrar={Filtrar} />,
    clientes: <Clientes id={ruta.id} parametros={ruta.parametros} filtrar={Filtrar} />,
    entregas: <Entregas parametros={ruta.parametros} filtrar={Filtrar} />,
    pronosticos: <Pronosticos />,
    reportes: <Reportes />,
  }[seccion[0]];
  return <div className="espacio-trabajo">
    <AvisoInventario />
    <aside className={'menu-lateral' + (menuAbierto ? ' menu-abierto' : '')}>
      <div className="menu-cabecera"><Marca />
        <button type="button" className="boton-menu" aria-expanded={menuAbierto} aria-controls="menu-principal"
          onClick={() => establecerMenuAbierto(!menuAbierto)}>{menuAbierto ? 'Cerrar' : 'Menú'}</button>
      </div>
      <div id="menu-principal" className="menu-contenido"><nav aria-label="Módulos">{SECCIONES.map(([clave, etiqueta, trazado]) =>
      <a key={clave} href={'#/' + clave} aria-current={clave === seccion[0] ? 'page' : undefined}>
        <IconoMenu trazado={trazado} />{etiqueta}
      </a>,
    )}</nav>
      <div className="cuenta-lateral">
        <span className="avatar" aria-hidden="true">{sesion.correo?.slice(0, 1).toUpperCase()}</span>
        <div><strong>Cuenta de personal</strong><small title={sesion.correo}>{sesion.correo}</small></div>
        <button type="button" title="Cerrar sesión" aria-label="Cerrar sesión" onClick={CerrarSesion} disabled={cerrandoSesion}>
          <IconoMenu trazado="M10 4H6a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2h4 M9 12h11m-4-4 4 4-4 4" />
        </button>
      </div>
      </div>
    </aside>
    <div className="cuerpo-trabajo"><header className="barra-superior">
      <BusquedaGeneral seccion={seccion[0]} />
      <div className="barra-superior-fecha">
        <a className="boton aviso-cabecera" href="#/inventario?alerta=1" aria-label="Ver alertas de inventario" title="Alertas de inventario">!</a>
        <time>{FECHA_CABECERA.format(new Date())}</time>
      </div>
    </header><main className="contenido">
      {errorCierreSesion && <p role="alert" className="fallo">{errorCierreSesion}</p>}
      <div key={seccion[0] + '/' + (ruta.id || '')}>{pagina}</div>
    </main></div>
  </div>;
}
