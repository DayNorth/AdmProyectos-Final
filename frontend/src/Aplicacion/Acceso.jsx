import { useState } from 'react';
import { Marca } from '../Compartido/Componentes/Marca';
import { Formulario } from '../Compartido/Componentes/Formulario';
import { Solicitar } from '../Servicios/Solicitar';
import { Campo } from '../Compartido/Componentes/Campo';

export function Acceso({ alIngresar }) {
  const [mostrarContrasena, establecerMostrarContrasena] = useState(false);
  return <main className="acceso">
    <div className="marca-acceso"><Marca />
      <p>Transformamos cada detalle en una experiencia que florece.</p>
    </div>
    <div className="cuerpo-acceso"><div className="tarjeta-acceso">
      <h1>Bienvenido a Pétalo Verde</h1><p>Ingresá tus credenciales para acceder al sistema.</p>
      <Formulario etiqueta="Iniciar sesión" etiquetaEnCurso="Ingresando…" alEnviar={async formulario => {
        const sesion = await Solicitar('/ingresar', { metodo: 'POST', cuerpo: {
          correo: formulario.get("correo"), contrasena: formulario.get("contrasena"), recordarme: formulario.has('recordarme'),
        } });
        window.location.hash = '/inicio';
        alIngresar(sesion);
      }}>
        <Campo etiqueta="Correo electrónico"><input name="correo" type="email" placeholder="nombre@petaloverde.cr" autoComplete="username" required /></Campo>
        <div className="campo">
          <label htmlFor="acceso-contrasena">Contraseña</label>
          <div className="entrada-contrasena">
            <input id="acceso-contrasena" name="contrasena" placeholder="Ingresá tu contraseña" type={mostrarContrasena ? 'text' : 'password'}
              autoComplete="current-password" required />
            <button type="button" className="boton-icono" aria-pressed={mostrarContrasena}
              aria-label={mostrarContrasena ? 'Ocultar contraseña' : 'Mostrar contraseña'} title={mostrarContrasena ? 'Ocultar contraseña' : 'Mostrar contraseña'}
              onClick={() => establecerMostrarContrasena(!mostrarContrasena)}>
              <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                <path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7-10-7-10-7z" />
                <circle cx="12" cy="12" r="3" />
                {mostrarContrasena && <path d="M4 4l16 16" />}
              </svg>
            </button>
          </div>
        </div>
        <label className="casilla"><input name="recordarme" type="checkbox" /> Recordarme</label>
      </Formulario>
    </div></div>
  </main>;
}
