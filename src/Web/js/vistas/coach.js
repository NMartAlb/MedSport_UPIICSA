
import { api } from "../api.js";
import { $, esc, mostrar, fecha, intentar, insignia, aviso } from "../ui.js";
import { panelRevision, descargarArchivo } from "./comun.js";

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

// ---------- Actividades del coach ----------

async function cargarMias() {
  // La API filtra las actividades por el coach autenticado.
  return api.get("/api/actividades");
}

const opcionesActividad = (lista) =>
  lista
    .map((a) => `<option value="${a.id}">${esc(a.nombre)}</option>`)
    .join("");

async function misActividades() {
  const mias = await intentar(() => cargarMias());

  if (!mias) return;

  const filas = mias.map((a) => `
    <tr>
      <td>${esc(a.nombre)}</td>
      <td>${esc(a.deporte)}</td>
      <td>${horariosHtml(a)}</td>
      <td>${a.cupoMaximo - a.cupoDisponible} / ${a.cupoMaximo}</td>
    </tr>
  `);

  mostrar(`
    <h2>Mis actividades deportivas</h2>

    ${filas.length
      ? `<div class="tabla-envoltura">
          <table>
            <thead>
              <tr>
                <th>Actividad</th>
                <th>Deporte</th>
                <th>Horario</th>
                <th>Inscritos</th>
              </tr>
            </thead>
            <tbody>${filas.join("")}</tbody>
          </table>
        </div>`
      : `<p class="vacio">
          Aún no tienes actividades asignadas.
          Si deberías tener alguna, solicita al administrador que
          asigne una actividad a tu cuenta.
        </p>`
    }
  `);
}

// ---------- Alumnos inscritos ----------

async function inscritos() {
  const mias = await intentar(() => cargarMias());

  if (!mias) return;

  mostrar(`
    <h2>Alumnos inscritos</h2>

    ${mias.length
      ? `<label>
          Actividad
          <select id="actividad">
            ${opcionesActividad(mias)}
          </select>
        </label>

        <div id="lista"></div>`
      : `<p class="vacio">Aún no tienes actividades asignadas.</p>`
    }
  `);

  if (!mias.length) return;

  async function cargar() {
    const actividadId = $("#actividad").value;

    const lista = await intentar(() =>
      api.get(`/api/actividades/${actividadId}/inscritos`)
    );

    if (!lista) return;

    $("#lista").innerHTML = lista.length
      ? `<div class="tabla-envoltura">
          <table>
            <thead>
              <tr>
                <th>Alumno</th>
                <th>Correo</th>
                <th>Inscrito</th>
                <th>Trámite</th>
              </tr>
            </thead>
            <tbody>
              ${lista.map((i) => `
                <tr>
                  <td>${esc(i.nombre)}</td>
                  <td>${esc(i.correo)}</td>
                  <td>${fecha(i.fecha)}</td>
                  <td>${insignia(i.estadoTramite)}</td>
                </tr>
              `).join("")}
            </tbody>
          </table>
        </div>`
      : `<p class="vacio">
          Nadie se ha inscrito todavía en esta actividad.
        </p>`;
  }

  $("#actividad").addEventListener("change", cargar);

  await cargar();
}

// ---------- Pase de lista ----------

async function paseLista() {
  const mias = await intentar(() => cargarMias());

  if (!mias) return;

  if (!mias.length) {
    mostrar(`
      <h2>Pase de lista</h2>
      <p class="vacio">Aún no tienes actividades asignadas.</p>
    `);
    return;
  }

  const hoy = new Date();
  const fechaHoy = [
    hoy.getFullYear(),
    String(hoy.getMonth() + 1).padStart(2, "0"),
    String(hoy.getDate()).padStart(2, "0"),
  ].join("-");

  mostrar(`
    <h2>Pase de lista</h2>

    <div class="tarjeta">
      <div class="fila-formulario">
        <label>
          Actividad
          <select id="actividad-asistencia">
            ${opcionesActividad(mias)}
          </select>
        </label>

        <label>
          Fecha
          <input
            type="date"
            id="fecha-asistencia"
            value="${fechaHoy}"
            max="${fechaHoy}"
            required
          >
        </label>
      </div>

      <div class="acciones">
        <button type="button" id="cargar-asistencia">
          Consultar alumnos
        </button>

        <button type="button" class="secundario" id="descargar-excel">
          Descargar historial Excel
        </button>
      </div>
    </div>

    <div id="lista-asistencia"></div>
  `);

  const selectorActividad = $("#actividad-asistencia");
  const selectorFecha = $("#fecha-asistencia");
  const contenedor = $("#lista-asistencia");

  async function cargarAsistencia() {
    const actividadId = selectorActividad.value;
    const fechaSeleccionada = selectorFecha.value;

    if (!fechaSeleccionada) {
      aviso("Selecciona una fecha.", "error");
      return;
    }

    const lista = await intentar(() =>
      api.get(
        `/api/actividades/${actividadId}/asistencia?fecha=${encodeURIComponent(fechaSeleccionada)}`
      )
    );

    if (!lista) return;

    if (!lista.length) {
      contenedor.innerHTML = `
        <p class="vacio">
          No hay alumnos inscritos actualmente en esta actividad.
        </p>
      `;
      return;
    }

    contenedor.innerHTML = `
      <h3>Alumnos de la actividad</h3>

      <p class="vacio">
        Selecciona el estado de asistencia de cada alumno.
        Debes completar todos los registros antes de guardar.
      </p>

      <div class="tabla-envoltura">
        <table>
          <thead>
            <tr>
              <th>Alumno</th>
              <th>Correo</th>
              <th>Asistencia</th>
            </tr>
          </thead>
          <tbody>
            ${lista.map((alumno) => `
              <tr data-alumno-id="${alumno.alumnoId}">
                <td>${esc(alumno.nombre)}</td>
                <td>${esc(alumno.correo)}</td>
                <td>
                  <select class="estado-asistencia">
                    <option value="">Seleccionar</option>
                    <option value="true" ${alumno.presente === true ? "selected" : ""}>
                      Presente
                    </option>
                    <option value="false" ${alumno.presente === false ? "selected" : ""}>
                      Ausente
                    </option>
                  </select>
                </td>
              </tr>
            `).join("")}
          </tbody>
        </table>
      </div>

      <div class="acciones">
        <button type="button" id="guardar-asistencia">
          Guardar pase de lista
        </button>
      </div>
    `;

    $("#guardar-asistencia").addEventListener("click", guardarAsistencia);
  }

  async function guardarAsistencia() {
    const filas = [...contenedor.querySelectorAll("tbody tr[data-alumno-id]")];

    const incompletos = filas.filter((fila) =>
      $(".estado-asistencia", fila).value === ""
    );

    if (incompletos.length) {
      aviso(
        `Falta seleccionar la asistencia de ${incompletos.length} alumno(s).`,
        "error"
      );
      return;
    }

    const asistencias = filas.map((fila) => ({
      alumnoId: Number(fila.dataset.alumnoId),
      presente: $(".estado-asistencia", fila).value === "true",
    }));

    let guardado = false;

    await intentar(async () => {
      await api.post(
        `/api/actividades/${selectorActividad.value}/asistencia`,
        {
          fecha: selectorFecha.value,
          asistencias,
        }
      );

      guardado = true;
    });

    if (guardado) {
      aviso("Pase de lista guardado correctamente.");
      await cargarAsistencia();
    }
  }

  $("#cargar-asistencia").addEventListener("click", cargarAsistencia);

  selectorActividad.addEventListener("change", cargarAsistencia);

  selectorFecha.addEventListener("change", cargarAsistencia);

  $("#descargar-excel").addEventListener("click", async () => {
    const actividadId = selectorActividad.value;

    const archivo = await intentar(() =>
      api.archivo(
        `/api/actividades/${actividadId}/asistencia/exportar`
      )
    );

    if (archivo) {
      const actividad = mias.find(
        (a) => String(a.id) === String(actividadId)
      );

      descargarArchivo(
        archivo,
        `historial-asistencia-${actividadId}.xlsx`
      );

      aviso(`Historial de ${actividad?.nombre ?? "la actividad"} descargado.`);
    }
  });

  await cargarAsistencia();
}

export const secciones = [
  {
    id: "actividades",
    titulo: "Mis actividades",
    mostrar: misActividades,
  },
  {
    id: "inscritos",
    titulo: "Inscritos",
    mostrar: inscritos,
  },
  {
    id: "revision",
    titulo: "Revisión de documentos",
    mostrar: () => panelRevision("Revisión de documentos"),
  },
  {
    id: "asistencia",
    titulo: "Pase de lista",
    mostrar: paseLista,
  },
];
