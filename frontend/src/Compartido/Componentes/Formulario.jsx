import { useState } from 'react';

export function Formulario({ alEnviar, etiqueta, deshabilitado = false, etiquetaEnCurso = 'Guardando…', clase, acciones, children: hijos }) {
  const [error, establecerError] = useState('');
  const [enCurso, establecerEnCurso] = useState(false);
  async function Enviar(evento) {
    evento.preventDefault();
    if (enCurso || deshabilitado) return;
    const datos = new FormData(evento.currentTarget);
    establecerError('');
    establecerEnCurso(true);
    try { await alEnviar(datos); }
    catch (fallo) { establecerError(fallo.message); }
    finally { establecerEnCurso(false); }
  }
  return <form className={clase} onSubmit={Enviar}>
    <fieldset disabled={enCurso}>
      {hijos}
      {error && <p className="fallo" role="alert">{error}</p>}
      <div className="acciones">
        <button className="principal" type="submit" disabled={deshabilitado}>{enCurso ? etiquetaEnCurso : etiqueta}</button>
        {acciones}
      </div>
    </fieldset>
  </form>;
}
