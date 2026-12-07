import { useState } from 'react';

export function Formulario({ alEnviar, etiqueta, children: hijos }) {
  const [error, establecerError] = useState('');
  const [enCurso, establecerEnCurso] = useState(false);
  async function Enviar(evento) {
    evento.preventDefault();
    if (enCurso) return;
    establecerError('');
    establecerEnCurso(true);
    try { await alEnviar(new FormData(evento.currentTarget)); }
    catch (fallo) { establecerError(fallo.message); }
    finally { establecerEnCurso(false); }
  }
  return <form onSubmit={Enviar}>
    <fieldset disabled={enCurso}>
      {hijos}
      {error && <p className="fallo" role="alert">{error}</p>}
      <button className="principal" type="submit">{enCurso ? 'Guardando…' : etiqueta}</button>
    </fieldset>
  </form>;
}
