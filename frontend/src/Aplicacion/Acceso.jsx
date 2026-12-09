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
        const sesion = await Solicitar('/login', { metodo: 'POST', cuerpo: {
          correo: formulario.get("correo"), contrasena: formulario.get("contrasena"), recordarme: formulario.has('recordarme'),
        } });
        window.location.hash = '/dashboard';
        alIngresar(sesion);
      }}>
        <Campo etiqueta="Correo electrónico"><input name="correo" type="email" placeholder="nombre@petaloverde.cr" autoComplete="username" required /></Campo>
        <div className="campo-contrasena"><Campo etiqueta="Contraseña">
          <input name="contrasena" placeholder="Ingresá tu contraseña" type={mostrarContrasena ? 'text' : 'password'} autoComplete="current-password" required />
        </Campo><button type="button" onClick={() => establecerMostrarContrasena(!mostrarContrasena)}>
          {mostrarContrasena ? 'Ocultar' : 'Mostrar'}
        </button></div>
        <label className="casilla"><input name="recordarme" type="checkbox" /> Recordarme</label>
      </Formulario>
    </div></div>
  </main>;
}
