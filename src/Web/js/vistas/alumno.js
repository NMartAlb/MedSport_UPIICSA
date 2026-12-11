
import { api } from "../api.js";
import { $, $$, esc, mostrar, aviso, fecha, intentar, insignia } from "../ui.js";
import { requisitosHtml, enlazarCargas, vistaCampanas, vistaNotificaciones } from "./comun.js";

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
      boton = '<span class="vacio">Limite de actividades alcanzado</span>';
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

    $("[data-cancelar]", articulo).addEventListener("click", async () => {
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

async function servicioMedico() {
  const [tramite, valoraciones, urgencias] = await Promise.all([
    api.get("/api/servicio-medico/nuevo-ingreso"),
    api.get("/api/servicio-medico/valoraciones/mias"),
    api.get("/api/servicio-medico/urgencias/mias"),
  ]);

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

  const bloqueValoraciones = valoraciones.length
    ? valoraciones.map(tarjetaValoracion).join("")
    : '<p class="vacio">Aún no tienes una valoración médica registrada.</p>';

  const bloqueUrgencias = urgencias.length
    ? urgencias.map(tarjetaUrgencia).join("")
    : '<p class="vacio">No tienes atenciones de urgencia registradas.</p>';

  mostrar(`<h2>Servicio médico</h2>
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
    ${bloqueUrgencias}`);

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


