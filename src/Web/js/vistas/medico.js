import { api } from "../api.js";
import { $, esc, mostrar, aviso, fecha, intentar, insignia } from "../ui.js";
import {
  panelRevision,
  panelReportes,
  selectorAlumno,
  campanasHtml,
  abrirArchivo
} from "./comun.js";

const TIPOS_SANGRE = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"];

// ---------- Valoración médica ----------
async function valoracion() {
  mostrar(`<h2>Valoración médica</h2>
    <div class="tarjeta" id="buscador"></div>
    <div id="detalle"></div>`);

  selectorAlumno($("#buscador"), { alElegir: cargar });

  async function cargar(alumno) {
    await intentar(async () => {
      const lista = await api.get(
        `/api/servicio-medico/valoraciones/alumno/${alumno.id}`
      );

      $("#detalle").innerHTML = `
        <form id="form-valoracion" class="tarjeta">
          <h3 id="titulo-valoracion">Nueva valoración para ${esc(alumno.nombre)}</h3>

          <div class="fila-formulario">
            <label>Peso (kg)
              <input name="pesoKg" type="number" min="0.01" max="999"
                step="0.01" placeholder="Ej. 70.50">
            </label>

            <label>Estatura (cm)
              <input name="estaturaCm" type="number" min="0.01" max="300"
                step="0.01" placeholder="Ej. 165">
            </label>
          </div>

          <div class="fila-formulario">
            <label>Presión arterial (mmHg)
              <input name="presionArterial" maxlength="20"
                placeholder="Ej. 120/80">
            </label>

            <label>Frecuencia cardiaca (latidos por minuto)
              <input name="frecuenciaCardiaca" type="number"
                min="1" max="500" step="1" placeholder="Ej. 75">
            </label>
          </div>

          <div class="fila-formulario">
            <label>Temperatura (°C)
              <input name="temperaturaC" type="number" min="0.01"
                max="100" step="0.01" placeholder="Ej. 36.50">
            </label>

            <label>IMC (calculado automáticamente)
              <input name="imc" type="text" readonly
                placeholder="Se calcula con peso y estatura">
            </label>
          </div>

          <label>Resultado
            <textarea name="resultado" maxlength="500" required></textarea>
          </label>

          <label>Observaciones
            <textarea name="observaciones" maxlength="1000"></textarea>
          </label>

          <div class="fila-formulario">
            <button type="submit" id="btn-guardar-valoracion">
              Guardar valoración
            </button>
            <button type="button" id="btn-cancelar-edicion"
              class="secundario" hidden>
              Cancelar edición
            </button>
          </div>
        </form>

        <h3>Valoraciones anteriores</h3>

        <div id="lista-valoraciones">
          ${lista.map((v) => tarjetaValoracion(v)).join("") ||
            '<p class="vacio">Sin valoraciones registradas.</p>'}
        </div>`;

      const formulario = $("#form-valoracion");
      const f = formulario.elements;

      let valoracionEditando = null;

      function calcularImcVista() {
        const peso = Number(f.pesoKg.value);
        const estatura = Number(f.estaturaCm.value);

        if (peso > 0 && estatura > 0) {
          const metros = estatura / 100;
          f.imc.value = (peso / (metros * metros)).toFixed(2);
        } else {
          f.imc.value = "";
        }
      }

      f.pesoKg.addEventListener("input", calcularImcVista);
      f.estaturaCm.addEventListener("input", calcularImcVista);

      function limpiarFormulario() {
        formulario.reset();
        valoracionEditando = null;

        $("#titulo-valoracion").textContent =
          `Nueva valoración para ${alumno.nombre}`;

        $("#btn-guardar-valoracion").textContent =
          "Guardar valoración";

        $("#btn-cancelar-edicion").hidden = true;

        calcularImcVista();
      }

      function editarValoracion(v) {
        if (!v.puedeEditar) {
          aviso("No puedes modificar una valoración registrada por otro médico.");
          return;
        }

        valoracionEditando = v.id;

        f.pesoKg.value = v.pesoKg ?? "";
        f.estaturaCm.value = v.estaturaCm ?? "";
        f.presionArterial.value = v.presionArterial ?? "";
        f.frecuenciaCardiaca.value = v.frecuenciaCardiaca ?? "";
        f.temperaturaC.value = v.temperaturaC ?? "";
        f.resultado.value = v.resultado ?? "";
        f.observaciones.value = v.observaciones ?? "";

        calcularImcVista();

        $("#titulo-valoracion").textContent =
          `Editando valoración del ${fecha(v.fecha)}`;

        $("#btn-guardar-valoracion").textContent =
          "Guardar cambios";

        $("#btn-cancelar-edicion").hidden = false;

        formulario.scrollIntoView({
          behavior: "smooth",
          block: "start"
        });
      }

      $("#btn-cancelar-edicion").addEventListener(
        "click",
        limpiarFormulario
      );

      $("#lista-valoraciones").querySelectorAll("[data-editar]")
        .forEach((boton) => {
          boton.addEventListener("click", () => {
            const id = Number(boton.dataset.editar);
            const v = lista.find((x) => x.id === id);

            if (v) editarValoracion(v);
          });
        });

      formulario.addEventListener("submit", async (e) => {
        e.preventDefault();

        const solicitud = {
          pesoKg: f.pesoKg.value === ""
            ? null : Number(f.pesoKg.value),

          estaturaCm: f.estaturaCm.value === ""
            ? null : Number(f.estaturaCm.value),

          presionArterial: f.presionArterial.value.trim() || null,

          frecuenciaCardiaca: f.frecuenciaCardiaca.value === ""
            ? null : Number(f.frecuenciaCardiaca.value),

          temperaturaC: f.temperaturaC.value === ""
            ? null : Number(f.temperaturaC.value),

          resultado: f.resultado.value,
          observaciones: f.observaciones.value
        };

        let listo = false;

        await intentar(async () => {
          if (valoracionEditando !== null) {
            await api.put(
              `/api/servicio-medico/valoraciones/${valoracionEditando}`,
              solicitud
            );
          } else {
            await api.post("/api/servicio-medico/valoraciones", {
              alumnoId: alumno.id,
              ...solicitud
            });
          }

          listo = true;
        });

        if (listo) {
          aviso(
            valoracionEditando !== null
              ? "Valoración actualizada."
              : "Valoración guardada. Se notificó al alumno."
          );

          await cargar(alumno);
        }
      });
    });
  }
}

function tarjetaValoracion(v) {
  return `
    <article class="tarjeta">
      <div class="fila-formulario">
        <strong>${fecha(v.fecha)}</strong>
        ${v.puedeEditar
          ? `<button type="button" data-editar="${v.id}">
               Editar valoración
             </button>`
          : ""}
      </div>

      <div class="fila-formulario">
        <p><strong>Peso:</strong> ${v.pesoKg ?? "Sin dato"} kg</p>
        <p><strong>Estatura:</strong> ${v.estaturaCm ?? "Sin dato"} cm</p>
      </div>

      <div class="fila-formulario">
        <p><strong>Presión arterial:</strong> ${esc(v.presionArterial ?? "Sin dato")}</p>
        <p><strong>Frecuencia cardiaca:</strong> ${v.frecuenciaCardiaca ?? "Sin dato"} lpm</p>
      </div>

      <div class="fila-formulario">
        <p><strong>Temperatura:</strong> ${v.temperaturaC ?? "Sin dato"} °C</p>
        <p><strong>IMC:</strong> ${v.imc ?? "Sin dato"}</p>
      </div>

      <p><strong>Resultado:</strong></p>
      <p>${esc(v.resultado)}</p>

      ${v.observaciones
        ? `<p><strong>Observaciones:</strong></p><p>${esc(v.observaciones)}</p>`
        : ""}

      <p class="vacio">Médico responsable: ${esc(v.medico ?? "Personal médico")}</p>
    </article>`;
}

// ---------- Expediente clínico ----------
function parsearEntregas(texto) {
  return texto.split("\n").map((l) => l.trim()).filter(Boolean).map((linea) => {
    const m = linea.match(/^(.*?)\s*[x×]\s*(\d+)$/i);
    return m ? { descripcion: m[1].trim(), cantidad: Number(m[2]) } : { descripcion: linea, cantidad: 1 };
  });
}

async function expediente() {
  mostrar(`<h2>Expediente clínico</h2>
    <p class="vacio">Cada consulta o cambio queda registrado en la bitácora de accesos.</p>
    <div class="tarjeta" id="buscador"></div><div id="detalle"></div>`);

  selectorAlumno($("#buscador"), { alElegir: cargar });

  async function cargar(alumno) {
    await intentar(async () => {
      const e = await api.get(`/api/servicio-medico/expedientes/${alumno.id}`);
      $("#detalle").innerHTML = `
        <form id="form-expediente" class="tarjeta">
          <h3>Expediente de ${esc(e.alumnoNombre)}</h3>
          <label>Tipo de sangre
            <select name="sangre"><option value="">Sin dato</option>
              ${TIPOS_SANGRE.map((t) => `<option value="${t}" ${e.tipoSangre === t ? "selected" : ""}>${t}</option>`).join("")}
            </select></label>
          <label>Antecedentes alérgicos <textarea name="alergicos" maxlength="1000">${esc(e.antecedentesAlergicos ?? "")}</textarea></label>
          <label>Antecedentes crónicos <textarea name="cronicos" maxlength="1000">${esc(e.antecedentesCronicos ?? "")}</textarea></label>
          <label>Antecedentes patológicos <textarea name="patologicos" maxlength="1000">${esc(e.antecedentesPatologicos ?? "")}</textarea></label>
          <button type="submit">Guardar expediente</button>
        </form>

        <form id="form-consulta" class="tarjeta">
          <h3>Registrar consulta</h3>
          <label>Motivo <input name="motivo" maxlength="200" required></label>
          <label>Diagnóstico <textarea name="diagnostico" maxlength="1000"></textarea></label>
          <label class="opcion"><input type="checkbox" name="lesion"> Es una lesión deportiva</label>
          <label class="opcion"><input type="checkbox" name="ausencia"> Genera ausencia por salud</label>
          <label>Medicamentos o insumos entregados (uno por línea, por ejemplo: Paracetamol 500 mg x 2)
            <textarea name="entregas"></textarea></label>
          <button type="submit">Guardar consulta</button>
        </form>

        <h3>Historial de consultas</h3>
        ${e.consultas.map((c) => `<article class="tarjeta">
            <strong>${fecha(c.fecha)}</strong> — ${esc(c.motivo)}
            <p><strong>Médico responsable:</strong> ${esc(c.medico ?? "Personal médico")}</p>
            ${c.esLesionDeportiva ? insignia("Pendiente").replace("Pendiente", "Lesión deportiva") : ""}
            ${c.diagnostico ? `<p>${esc(c.diagnostico)}</p>` : ""}
            ${c.entregas.length ? `<ul>${c.entregas.map((x) => `<li>${esc(x.descripcion)} × ${x.cantidad}</li>`).join("")}</ul>` : ""}
          </article>`).join("") || '<p class="vacio">Sin consultas registradas.</p>'}`;

      $("#form-expediente").addEventListener("submit", async (ev) => {
        ev.preventDefault();
        const f = ev.target.elements;
        let listo = false;

        await intentar(async () => {
          await api.put(`/api/servicio-medico/expedientes/${alumno.id}`, {
            tipoSangre: f.sangre.value || null,
            antecedentesAlergicos: f.alergicos.value,
            antecedentesCronicos: f.cronicos.value,
            antecedentesPatologicos: f.patologicos.value,
          });

          listo = true;
        });

        if (listo) {
          aviso("Expediente guardado.");
          await cargar(alumno);
        }
      });

      $("#form-consulta").addEventListener("submit", async (ev) => {
        ev.preventDefault();
        const f = ev.target.elements;
        let listo = false;

        await intentar(async () => {
          await api.post(`/api/servicio-medico/expedientes/${alumno.id}/consultas`, {
            motivo: f.motivo.value,
            diagnostico: f.diagnostico.value,
            esLesionDeportiva: f.lesion.checked,
            generaAusencia: f.ausencia.checked,
            entregas: parsearEntregas(f.entregas.value),
          });

          listo = true;
        });

        if (listo) {
          aviso("Consulta registrada.");
          await cargar(alumno);
        }
      });
    });
  }
}

// ---------- Primeros auxilios ----------
async function primerosAuxilios() {
  const lista = await api.get("/api/servicio-medico/primeros-auxilios");

  mostrar(`<h2>Bitácora de primeros auxilios</h2>
    <form id="form-pa" class="tarjeta">
      <div id="buscador"></div>
      <p class="vacio">Elegir un alumno es opcional.</p>
      <div class="fila-formulario">
        <label>Lugar <input name="lugar" maxlength="100" required></label>
        <label>Motivo <input name="motivo" maxlength="200" required></label>
      </div>
      <label>Atención brindada <textarea name="atencion" maxlength="500" required></textarea></label>
      <button type="submit">Registrar</button>
    </form>
    <div class="tabla-envoltura"><table>
      <thead>
        <tr>
          <th>Fecha</th>
          <th>Lugar</th>
          <th>Motivo</th>
          <th>Atención</th>
          <th>Médico responsable</th>
        </tr>
      </thead>
      <tbody>
        ${lista.map((a) => `<tr>
          <td>${fecha(a.fecha)}</td>
          <td>${esc(a.lugar)}</td>
          <td>${esc(a.motivo)}</td>
          <td>${esc(a.atencionBrindada)}</td>
          <td>${esc(a.medico ?? "Personal médico")}</td>
        </tr>`).join("")}
      </tbody>
    </table></div>`);

  const buscador = selectorAlumno($("#buscador"));

  $("#form-pa").addEventListener("submit", async (e) => {
    e.preventDefault();
    const f = e.target.elements;
    let listo = false;

    await intentar(async () => {
      await api.post("/api/servicio-medico/primeros-auxilios", {
        lugar: f.lugar.value,
        motivo: f.motivo.value,
        atencionBrindada: f.atencion.value,
        alumnoId: buscador.obtener()?.id ?? null,
      });

      listo = true;
    });

    if (listo) {
      aviso("Atención registrada.");
      await primerosAuxilios();
    }
  });
}

// ---------- Urgencias ----------
async function urgencias() {
  const lista = await api.get("/api/servicio-medico/urgencias");

  mostrar(`<h2>Urgencias</h2>
    <form id="form-urgencia" class="tarjeta">
      <div id="buscador"></div>
      <p class="vacio">Elegir un alumno es opcional.</p>
      <div class="fila-formulario">
        <label>Nivel de triage
          <select name="triage">
            <option value="Verde">Verde (no urgente)</option>
            <option value="Amarillo">Amarillo (urgente)</option>
            <option value="Rojo">Rojo (emergencia)</option>
          </select>
        </label>
        <label>Derivación a hospital (si aplica)
          <input name="derivacion" maxlength="200">
        </label>
      </div>
      <label>Diagnóstico preliminar
        <textarea name="diagnostico" maxlength="500" required></textarea>
      </label>
      <button type="submit">Registrar urgencia</button>
    </form>
    <div class="tabla-envoltura"><table>
      <thead>
        <tr>
          <th>Fecha</th>
          <th>Triage</th>
          <th>Diagnóstico preliminar</th>
          <th>Derivación</th>
          <th>Médico responsable</th>
        </tr>
      </thead>
      <tbody>
        ${lista.map((u) => `<tr>
          <td>${fecha(u.fecha)}</td>
          <td>${esc(u.triage)}</td>
          <td>${esc(u.diagnosticoPreliminar)}</td>
          <td>${esc(u.derivacion ?? "—")}</td>
          <td>${esc(u.medico ?? "Personal médico")}</td>
        </tr>`).join("")}
      </tbody>
    </table></div>`);

  const buscador = selectorAlumno($("#buscador"));

  $("#form-urgencia").addEventListener("submit", async (e) => {
    e.preventDefault();
    const f = e.target.elements;
    let listo = false;

    await intentar(async () => {
      await api.post("/api/servicio-medico/urgencias", {
        triage: f.triage.value,
        diagnosticoPreliminar: f.diagnostico.value,
        derivacion: f.derivacion.value || null,
        alumnoId: buscador.obtener()?.id ?? null,
      });

      listo = true;
    });

    if (listo) {
      aviso("Urgencia registrada.");
      await urgencias();
    }
  });
}

// ---------- Afiliaciones médicas ----------
async function afiliacionesMedicas() {
  mostrar(`<h2>Afiliaciones médicas</h2>
    <p>Consulta los datos de afiliación y los documentos proporcionados por el alumno.</p>
    <div class="tarjeta" id="buscador-afiliacion"></div>
    <div id="detalle-afiliacion"></div>`);

  selectorAlumno($("#buscador-afiliacion"), {
    alElegir: cargarAfiliacion
  });

  async function cargarAfiliacion(alumno) {
    const detalle = $("#detalle-afiliacion");
    if (!detalle) return;

    detalle.innerHTML = '<p class="vacio">Consultando afiliación médica...</p>';

    await intentar(async () => {
      const [afiliacion, documentos] = await Promise.all([
        api.get(`/api/servicio-medico/afiliaciones/${alumno.id}`),
        api.get(`/api/documentos/afiliacion-medica/${alumno.id}`)
      ]);

      const historial = documentos.length
        ? documentos.map((d) => `
            <article class="tarjeta documento-afiliacion" data-id="${d.id}">
              <strong>${esc(d.tipoDocumento)}</strong>
              ${insignia(d.estado)}
              <p>${esc(d.nombreOriginal)}</p>
              <p><small>Fecha de carga: ${fecha(d.fechaCarga)}</small></p>
              ${d.fechaRevision
                ? `<p><small>Fecha de revisión: ${fecha(d.fechaRevision)}</small></p>`
                : ""}
              ${d.motivoRechazo
                ? `<p class="motivo">Observación: ${esc(d.motivoRechazo)}</p>`
                : ""}
              <button type="button" class="secundario" data-archivo="${d.id}">
                Abrir documento
              </button>
            </article>
          `).join("")
        : '<p class="vacio">El alumno todavía no ha cargado su constancia de afiliación.</p>';

      detalle.innerHTML = `
        <article class="tarjeta">
          <h3>Datos de afiliación</h3>
          <p><strong>Alumno:</strong> ${esc(alumno.nombre)}</p>
          <p><strong>Institución:</strong> ${esc(afiliacion.institucion || "Sin dato")}</p>
          <p><strong>Número de afiliación / NSS:</strong>
            ${esc(afiliacion.nss || "Sin dato")}
          </p>
          <p><strong>UMF:</strong> ${esc(afiliacion.umf || "Sin dato")}</p>
          <p><strong>Contacto de emergencia:</strong>
            ${esc(afiliacion.contactoEmergenciaNombre || "Sin dato")}
          </p>
          <p><strong>Parentesco:</strong>
            ${esc(afiliacion.contactoEmergenciaParentesco || "Sin dato")}
          </p>
          <p><strong>Teléfono:</strong>
            ${esc(afiliacion.contactoEmergenciaTelefono || "Sin dato")}
          </p>
          <p><small>Última actualización:
            ${afiliacion.fechaActualizacion
              ? fecha(afiliacion.fechaActualizacion)
              : "Sin registro"}
          </small></p>
          <p class="vacio">Consulta de solo lectura. Los datos de afiliación son administrados por el alumno.</p>
        </article>

        <h3>Historial de constancias</h3>
        ${historial}
      `;
    });
  }

  $("#detalle-afiliacion").addEventListener("click", async (e) => {
    const boton = e.target.closest("button[data-archivo]");
    if (!boton) return;

    const id = Number(boton.dataset.archivo);

    const archivo = await intentar(
      () => api.archivo(`/api/documentos/${id}/archivo`)
    );

    if (archivo) abrirArchivo(archivo);
  });
}

// ---------- Campañas ----------
async function campanas() {
  const hoy = new Date().toISOString().slice(0, 10);
  const lista = await api.get("/api/campanas");

  mostrar(`<h2>Campañas de salud</h2>
    <form id="form-campana" class="tarjeta">
      <label>Título <input name="titulo" maxlength="100" required></label>
      <label>Descripción <textarea name="descripcion" maxlength="1000" required></textarea></label>
      <div class="fila-formulario">
        <label>Inicio <input type="date" name="inicio" value="${hoy}" required></label>
        <label>Fin <input type="date" name="fin" value="${hoy}" required></label>
      </div>
      <button type="submit">Publicar campaña</button>
    </form>
    <h3>Campañas vigentes</h3>${campanasHtml(lista)}`);

  $("#form-campana").addEventListener("submit", async (e) => {
    e.preventDefault();
    const f = e.target.elements;
    let listo = false;

    await intentar(async () => {
      await api.post("/api/campanas", {
        titulo: f.titulo.value,
        descripcion: f.descripcion.value,
        fechaInicio: f.inicio.value,
        fechaFin: f.fin.value,
      });

      listo = true;
    });

    if (listo) {
      aviso("Campaña publicada.");
      await campanas();
    }
  });
}

export const secciones = [
  {
    id: "documentos",
    titulo: "Documentos de nuevo ingreso",
    mostrar: () => panelRevision("Documentos de nuevo ingreso")
  },
  {
    id: "afiliaciones-documentos",
    titulo: "Revisión de constancias",
    mostrar: () => panelRevision(
      "Revisión de constancias de afiliación",
      "AfiliacionMedica"
    )
  },
  {
    id: "afiliaciones",
    titulo: "Afiliaciones médicas",
    mostrar: afiliacionesMedicas
  },
  { id: "valoracion", titulo: "Valoración médica", mostrar: valoracion },
  { id: "expediente", titulo: "Expediente", mostrar: expediente },
  { id: "auxilios", titulo: "Primeros auxilios", mostrar: primerosAuxilios },
  { id: "urgencias", titulo: "Urgencias", mostrar: urgencias },
  { id: "campanas", titulo: "Campañas", mostrar: campanas },
  { id: "reportes", titulo: "Reportes", mostrar: panelReportes },
];