import { useState, useEffect } from 'react';
import { useConsulta } from '../Servicios/useConsulta';
import { EspacioTrabajo } from './EspacioTrabajo';
import { Acceso } from './Acceso';
import { VistaConsulta } from '../Compartido/Componentes/VistaConsulta';

export function Aplicacion() {
  const consulta = useConsulta('/session');
  const [sesionActualizada, establecerSesion] = useState(undefined);
  useEffect(() => {
    function ExpirarSesion() { establecerSesion(null); }
    window.addEventListener("sesion-caducada", ExpirarSesion);
    return () => window.removeEventListener("sesion-caducada", ExpirarSesion);
  }, []);
  const sesion = sesionActualizada === undefined ? consulta.datos : sesionActualizada;
  if (sesion) return <EspacioTrabajo sesion={sesion} alCerrarSesion={() => establecerSesion(null)} />;
  if (sesion === null || consulta.error?.estado === 401) return <Acceso alIngresar={establecerSesion} />;
  return <main className="contenido"><VistaConsulta consulta={consulta}>{() => null}</VistaConsulta></main>;
}
