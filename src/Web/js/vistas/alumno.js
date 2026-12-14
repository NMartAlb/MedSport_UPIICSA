import { api } from "../api.js";
import { obtenerSesion } from "../sesion.js";
import {
  $,
  $$,
  esc,
  mostrar,
  aviso,
  fecha,
  intentar,
  insignia
} from "../ui.js";
import {
  requisitosHtml,
  enlazarCargas,
  abrirArchivo,
  vistaCampanas,
  vistaNotificaciones
} from "./comun.js";

// ---------- Horarios estructurados: solo lectura ----------

const diasSemana = [
  "Lunes",
  "Martes",
  "Miércoles",
  "Jueves",
  "Viernes",
  "Sábado",
  "Domingo",
];

function horaCorta(valor) {
  const texto = String(valor ?? "");
  return /^\d{2}:\d{2}/.test(texto)
    ? texto.slice(0, 5)
    : texto;
}

function horariosHtml(actividad) {
  const horarios = Array.isArray(actividad.horarios)
    ? actividad.horarios
    : [];

  if (!horarios.length) {
    return `<span class="vacio">${esc(
      actividad.horario || "Horario por confirmar"
    )}</span>`;
  }

  // Agrupar los días que comparten horario y grupo.
  const grupos = new Map();

  horarios.forEach((h) => {
    const clave = `${h.grupo ?? ""}|${h.horaInicio}|${h.horaFin}`;

    if (!grupos.has(clave)) {
      grupos.set(clave, {
        grupo: h.grupo,
        horaInicio: h.horaInicio,
        horaFin: h.horaFin,
        dias: [],
      });
    }

    const grupo = grupos.get(clave);

    if (!grupo.dias.includes(h.dia)) {
      grupo.dias.push(h.dia);
    }
  });

  // Ordenar los días y unir los consecutivos.
  function diasAgrupados(dias) {
    const ordenados = [...new Set(dias)]
      .sort((a, b) => diasSemana.indexOf(a) - diasSemana.indexOf(b));

    const rangos = [];
    let inicio = 0;

    for (let i = 1; i <= ordenados.length; i++) {
      const anterior = diasSemana.indexOf(ordenados[i - 1]);
      const actual = diasSemana.indexOf(ordenados[i]);

      if (i === ordenados.length || actual !== anterior + 1) {
        const tramo = ordenados.slice(inicio, i);

        rangos.push(
          tramo.length > 1
            ? `${tramo[0]} a ${tramo[tramo.length - 1]}`
            : tramo[0]
        );

        inicio = i;
      }
    }

    return rangos.join(", ");
  }

  return `
    <div class="horarios-lectura">
      ${[...grupos.values()].map((h) => `
        <div class="horario-bloque">
          <strong>${esc(diasAgrupados(h.dias))}</strong>
          ${h.grupo
            ? `<span> · ${esc(h.grupo)}</span>`
            : ""
          }
          <div>
            ${esc(horaCorta(h.horaInicio))}
            -
            ${esc(horaCorta(h.horaFin))}
          </div>
        </div>
      `).join("")}
    </div>
  `;
}

// ---------- Actividades deportivas ----------

async function actividades() {
  const [lista, mias] = await Promise.all([
    api.get("/api/actividades"),
    api.get("/api/inscripciones/mias"),
  ]);

  const inscritas = new Set(mias.map((i) => i.actividadId));
  const yaTieneActividad = mias.length > 0;

  const filas = lista.map((a) => {
    let boton;

    if (inscritas.has(a.id)) {
      boton = insignia("Completado").replace("Completado", "Inscrito");
    } else if (yaTieneActividad) {
      boton = '<span class="vacio">Límite de actividades alcanzado</span>';
    } else if (a.cupoDisponible === 0) {
      boton = '<span class="vacio">Sin cupo</span>';
    } else {
      boton = `<button type="button" data-inscribir="${a.id}">Inscribirme</button>`;
    }

    return `<tr>
      <td>${esc(a.nombre)}</td>
      <td>${esc(a.deporte)}</td>
      <td>${horariosHtml(a)}</td>
      <td>${esc(a.coach)}</td>
      <td>${a.cupoDisponible} de ${a.cupoMaximo}</td>
      <td>${boton}</td>
    </tr>`;
  });

  mostrar(`<h2>Actividades deportivas</h2>` + (filas.length
    ? `<div class="tabla-envoltura">
        <table>
          <thead>
            <tr>
              <th>Actividad</th>
              <th>Deporte</th>
              <th>Horario</th>
              <th>Coach / Instructor</th>
              <th>Cupo disponible</th>
              <th></th>
            </tr>
          </thead>
          <tbody>${filas.join("")}</tbody>
        </table>
      </div>`
    : '<p class="vacio">Todavía no hay actividades deportivas publicadas.</p>'
  ));

  $("#contenido tbody")?.addEventListener("click", async (e) => {
    const boton = e.target.closest("button[data-inscribir]");
    if (!boton) return;

    boton.disabled = true;

    let listo = false;

    await intentar(async () => {
      await api.post("/api/inscripciones", {
        actividadId: Number(boton.dataset.inscribir),
      });

      listo = true;
    });

    if (listo) {
      aviso("Inscripción realizada. Ahora sube tus documentos en «Mis trámites».");
      await actividades();
    } else {
      boton.disabled = false;
    }
  });
}

// ---------- Mis trámites ----------

async function misTramites() {
  const inscripciones = await api.get("/api/inscripciones/mias");

  const tarjetas = inscripciones.map((i) => `<article class="tarjeta" data-id="${i.id}">
      <h3>${esc(i.actividad)} ${insignia(i.estadoTramite)}</h3>
      <p class="vacio">Inscrito el ${fecha(i.fecha)}</p>
      ${i.requisitos.length
        ? requisitosHtml(i.requisitos)
        : '<p class="vacio">Esta actividad no requiere documentos.</p>'
      }
      <div class="acciones">
        <button type="button" class="peligro" data-cancelar>
          Cancelar inscripción
        </button>
      </div>
    </article>`);

  mostrar(`<h2>Mis trámites</h2>
    <p class="vacio">
      Además de subir tus documentos aquí, recuerda presentar los originales
      para cotejo en el Gimnasio UPIICSA.
    </p>
    ${tarjetas.join("") || '<p class="vacio">Aún no te has inscrito a ninguna actividad.</p>'}`);

  $$("#contenido article").forEach((articulo) => {
    const id = Number(articulo.dataset.id);

    enlazarCargas(articulo, "Actividad", id, misTramites);

    $("[data-cancelar]", articulo)?.addEventListener("click", async () => {
      if (!confirm("¿Seguro que quieres cancelar esta inscripción?")) return;

      let listo = false;

      await intentar(async () => {
        await api.borrar(`/api/inscripciones/${id}`);
        listo = true;
      });

      if (listo) {
        aviso("Inscripción cancelada.");
        await misTramites();
      }
    });
  });
}

// ---------- Servicio médico ----------

function mostrarDato(valor, unidad = "") {
  if (valor === null || valor === undefined || valor === "") {
    return "Sin registro";
  }

  return `${esc(String(valor))}${unidad ? ` ${esc(unidad)}` : ""}`;
}

function etiquetaTriage(valor) {
  const niveles = {
    1: "Verde",
    2: "Amarillo",
    3: "Rojo",
    Verde: "Verde",
    Amarillo: "Amarillo",
    Rojo: "Rojo",
  };

  return niveles[valor] ?? String(valor ?? "Sin especificar");
}

function tarjetaValoracion(v) {
  return `
    <article class="tarjeta">
      <h3>Valoración del ${fecha(v.fecha)}</h3>

      <div class="fila-formulario">
        <p><strong>Peso:</strong> ${mostrarDato(v.pesoKg, "kg")}</p>
        <p><strong>Estatura:</strong> ${mostrarDato(v.estaturaCm, "cm")}</p>
        <p><strong>Presión arterial:</strong> ${mostrarDato(v.presionArterial, "mmHg")}</p>
        <p><strong>Frecuencia cardiaca:</strong> ${mostrarDato(v.frecuenciaCardiaca, "lpm")}</p>
        <p><strong>Temperatura:</strong> ${mostrarDato(v.temperaturaC, "°C")}</p>
        <p><strong>IMC:</strong> ${mostrarDato(v.imc, "kg/m²")}</p>
      </div>

      <div>
        <p><strong>Resultado:</strong></p>
        <p>${esc(v.resultado)}</p>
      </div>

      ${v.observaciones
        ? `<div>
            <p><strong>Observaciones:</strong></p>
            <p>${esc(v.observaciones)}</p>
          </div>`
        : ""
      }

      <small>Registrada por ${esc(v.medico || "Personal médico")}</small>
    </article>
  `;
}

function tarjetaUrgencia(u) {
  return `
    <article class="tarjeta">
      <h3>Atención de urgencia del ${fecha(u.fecha)}</h3>
      <p><strong>Nivel de triage:</strong> ${esc(etiquetaTriage(u.triage))}</p>
      <p><strong>Diagnóstico preliminar:</strong>
        ${esc(u.diagnosticoPreliminar || "Sin registro")}
      </p>
      ${u.derivacion
        ? `<p><strong>Derivación:</strong> ${esc(u.derivacion)}</p>`
        : ""
      }
    </article>
  `;
}

// ---------- Afiliación médica del alumno ----------

async function servicioMedico() {
  const sesion = obtenerSesion();
  const alumnoId = Number(sesion?.usuarioId);

  if (!Number.isInteger(alumnoId) || alumnoId <= 0) {
    aviso("No se pudo identificar tu sesión. Inicia sesión nuevamente.", "error");
    return;
  }

  const [
    tramite,
    valoraciones,
    urgencias,
    afiliacion,
    documentos
  ] = await Promise.all([
    api.get("/api/servicio-medico/nuevo-ingreso"),
    api.get("/api/servicio-medico/valoraciones/mias"),
    api.get("/api/servicio-medico/urgencias/mias"),
    api.get("/api/alumnos/mi-afiliacion-medica"),
    api.get("/api/documentos/mi-afiliacion-medica")
  ]);

  const esImss =
    String(afiliacion.institucion ?? "").trim().toLowerCase() === "imss";

  const tipos = esImss
    ? await api.get("/api/documentos/tipos?contexto=AfiliacionMedica")
    : [];

  // ---------- Nuevo ingreso ----------

  const bloqueTramite = tramite
    ? `<article class="tarjeta" id="tramite" data-id="${tramite.id}">
         <h3>Nuevo ingreso al servicio médico ${insignia(tramite.estadoTramite)}</h3>
         <p>Sube tus documentos antes de acudir al servicio médico.</p>
         ${requisitosHtml(tramite.requisitos)}
       </article>`
    : `<article class="tarjeta">
         <h3>Nuevo ingreso al servicio médico</h3>
         <p>Inicia tu trámite y carga tus documentos desde aquí, antes de ir en persona.</p>
         <button type="button" id="iniciar-tramite">Iniciar trámite</button>
       </article>`;

  // ---------- Datos de afiliación ----------

  const bloqueNss = afiliacion.tieneNss
    ? `<p>
         <strong>Número de afiliación registrado:</strong>
         ${esc(afiliacion.nssEnmascarado || "Registrado")}
       </p>
       <p class="vacio">
         Por seguridad, el número completo no se muestra.
         Deja el campo vacío si deseas conservarlo.
       </p>`
    : `<p class="vacio">
         Todavía no tienes un número de afiliación registrado.
       </p>`;

  const bloqueEliminarNss = afiliacion.tieneNss
    ? `<label>
         <input type="checkbox" name="limpiarNss">
         Eliminar el número de afiliación guardado
       </label>`
    : "";

  // ---------- Historial de documentos ----------

  const bloqueDocumentos = documentos.length
    ? documentos.map((d) => `
        <article class="tarjeta documento-afiliacion">
          <h4>${esc(d.tipoDocumento)}</h4>
          <p>${esc(d.nombreOriginal)}</p>
          <p>
            Estado: ${insignia(d.estado)}
            <br>
            <small>Cargado: ${fecha(d.fechaCarga)}</small>
            ${d.fechaRevision
              ? `<br><small>Revisado: ${fecha(d.fechaRevision)}</small>`
              : ""}
          </p>
          ${d.motivoRechazo
            ? `<p><strong>Observaciones:</strong> ${esc(d.motivoRechazo)}</p>`
            : ""}
          <button
            type="button"
            class="secundario"
            data-archivo="${d.id}">
            Consultar documento
          </button>
        </article>
      `).join("")
    : `<p class="vacio">
         Aún no has cargado una constancia de afiliación médica.
       </p>`;

  // ---------- Tipos de documentos IMSS ----------

  const opcionesTipos = tipos.length
    ? tipos.map((t) => `
        <option value="${t.id}">${esc(t.nombre)}</option>
      `).join("")
    : "";

  const bloqueCargaImss = esImss
    ? `<article class="tarjeta">
         <h3>Constancia de vigencia de derechos IMSS</h3>
         <p>
           Carga tu constancia vigente para que el personal médico
           pueda revisarla.
         </p>
         ${tipos.length
           ? `<form id="form-carga-afiliacion">
                <label>Tipo de documento
                  <select name="tipoDocumentoId" required>
                    <option value="">Selecciona</option>
                    ${opcionesTipos}
                  </select>
                </label>
                <label>Archivo PDF o imagen
                  <input
                    type="file"
                    name="archivo"
                    accept=".pdf,.jpg,.jpeg,.png"
                    required>
                </label>
                <p class="vacio">Tamaño máximo: 5 MB.</p>
                <button type="submit">Enviar constancia</button>
              </form>`
           : `<p class="vacio">
                No hay tipos de documento configurados para afiliación médica.
              </p>`}
       </article>`
    : `<article class="tarjeta">
         <h3>Constancia de vigencia de derechos</h3>
         <p>
           La carga de la constancia IMSS estará disponible cuando
           registres IMSS como institución de afiliación.
         </p>
       </article>`;

  const bloqueAfiliacion = `
    <article class="tarjeta">
      <h3>Mi afiliación médica</h3>

      ${!afiliacion.completo
        ? `<p class="aviso">
             Completa tus datos de afiliación y contacto de emergencia.
             Esto no impide que utilices el resto del sistema.
           </p>`
        : `<p>Datos de afiliación registrados.</p>`}

      <form id="form-afiliacion">
        <label>Institución de afiliación
          <input
            type="text"
            name="institucion"
            maxlength="100"
            required
            value="${esc(afiliacion.institucion || "")}"
            placeholder="IMSS, ISSSTE u otra institución">
        </label>

        ${bloqueNss}

        <label>Número de afiliación o NSS
          <input
            type="text"
            name="nss"
            maxlength="40"
            autocomplete="off"
            inputmode="numeric"
            placeholder="Deja vacío para conservar el registrado">
        </label>

        ${bloqueEliminarNss}

        <label>UMF o unidad médica
          <input
            type="text"
            name="umf"
            maxlength="100"
            value="${esc(afiliacion.umf || "")}">
        </label>

        <h4>Contacto de emergencia</h4>

        <label>Nombre completo
          <input
            type="text"
            name="contactoEmergenciaNombre"
            maxlength="160"
            value="${esc(afiliacion.contactoEmergenciaNombre || "")}">
        </label>

        <label>Parentesco
          <input
            type="text"
            name="contactoEmergenciaParentesco"
            maxlength="60"
            value="${esc(afiliacion.contactoEmergenciaParentesco || "")}">
        </label>

        <label>Teléfono
          <input
            type="tel"
            name="contactoEmergenciaTelefono"
            maxlength="20"
            inputmode="tel"
            value="${esc(afiliacion.contactoEmergenciaTelefono || "")}">
        </label>

        <button type="submit">Guardar afiliación médica</button>
      </form>

      ${afiliacion.fechaActualizacion
        ? `<p class="vacio">
             Última actualización: ${fecha(afiliacion.fechaActualizacion)}
           </p>`
        : ""}
    </article>

    ${bloqueCargaImss}

    <h3>Mis documentos de afiliación</h3>
    <div id="documentos-afiliacion">
      ${bloqueDocumentos}
    </div>
  `;

  // ---------- Valoraciones y urgencias ----------

  const bloqueValoraciones = valoraciones.length
    ? valoraciones.map(tarjetaValoracion).join("")
    : '<p class="vacio">Aún no tienes una valoración médica registrada.</p>';

  const bloqueUrgencias = urgencias.length
    ? urgencias.map(tarjetaUrgencia).join("")
    : '<p class="vacio">No tienes atenciones de urgencia registradas.</p>';

  mostrar(`
    <h2>Servicio médico</h2>

    ${bloqueAfiliacion}

    ${bloqueTramite}

    <h2>Mi valoración médica</h2>
    <p class="vacio">
      Aquí puedes consultar los reportes registrados por el personal médico.
    </p>
    ${bloqueValoraciones}

    <h2>Mi historial de urgencias</h2>
    <p class="vacio">
      Aquí aparecen las atenciones de urgencia asociadas a tu expediente.
    </p>
    ${bloqueUrgencias}
  `);

  // ---------- Guardar afiliación ----------

  $("#form-afiliacion").addEventListener("submit", async (e) => {
    e.preventDefault();

    const formulario = e.currentTarget;
    const datos = new FormData(formulario);

    const nssCapturado = String(datos.get("nss") || "").trim();
    const eliminarNss = datos.get("limpiarNss") === "on";

    const solicitud = {
      institucion: String(datos.get("institucion") || "").trim(),
      nss: eliminarNss
        ? ""
        : nssCapturado || null,
      umf: String(datos.get("umf") || "").trim(),
      contactoEmergenciaNombre:
        String(datos.get("contactoEmergenciaNombre") || "").trim(),
      contactoEmergenciaParentesco:
        String(datos.get("contactoEmergenciaParentesco") || "").trim(),
      contactoEmergenciaTelefono:
        String(datos.get("contactoEmergenciaTelefono") || "").trim()
    };

    let guardado = false;

    await intentar(async () => {
      await api.put("/api/alumnos/mi-afiliacion-medica", solicitud);
      guardado = true;
    });

    if (guardado) {
      aviso("Datos de afiliación guardados.");
      await servicioMedico();
    }
  });

  // ---------- Cargar constancia IMSS ----------

  $("#form-carga-afiliacion")?.addEventListener("submit", async (e) => {
    e.preventDefault();

    const formulario = e.currentTarget;
    const archivo = formulario.elements.archivo.files[0];
    const tipoDocumentoId = formulario.elements.tipoDocumentoId.value;

    if (!archivo || !tipoDocumentoId) {
      aviso("Selecciona el tipo de documento y el archivo.", "error");
      return;
    }

    if (archivo.size > 5 * 1024 * 1024) {
      aviso("El archivo supera el límite de 5 MB.", "error");
      return;
    }

    const datos = new FormData();
    datos.append("contexto", "AfiliacionMedica");
    datos.append("referenciaId", String(alumnoId));
    datos.append("tipoDocumentoId", tipoDocumentoId);
    datos.append("archivo", archivo);

    let subido = false;

    await intentar(async () => {
      await api.post("/api/documentos", datos);
      subido = true;
    });

    if (subido) {
      aviso("Constancia enviada para revisión.");
      await servicioMedico();
    }
  });

  // ---------- Consultar documentos ----------

  $("#documentos-afiliacion")?.addEventListener("click", async (e) => {
    const boton = e.target.closest("button[data-archivo]");
    if (!boton) return;

    const id = Number(boton.dataset.archivo);

    const archivo = await intentar(
      () => api.archivo(`/api/documentos/${id}/archivo`)
    );

    if (archivo) {
      abrirArchivo(archivo);
    }
  });

  // ---------- Iniciar nuevo ingreso ----------

  $("#iniciar-tramite")?.addEventListener("click", async () => {
    let listo = false;

    await intentar(async () => {
      await api.post("/api/servicio-medico/nuevo-ingreso");
      listo = true;
    });

    if (listo) await servicioMedico();
  });

  const caja = $("#tramite");

  if (caja) {
    enlazarCargas(
      caja,
      "NuevoIngresoMedico",
      Number(caja.dataset.id),
      servicioMedico
    );
  }
}

export const secciones = [
  { id: "actividades", titulo: "Actividades", mostrar: actividades },
  { id: "tramites", titulo: "Mis trámites", mostrar: misTramites },
  { id: "medico", titulo: "Servicio médico", mostrar: servicioMedico },
  { id: "campanas", titulo: "Campañas", mostrar: vistaCampanas },
  { id: "notificaciones", titulo: "Notificaciones", mostrar: vistaNotificaciones },
];