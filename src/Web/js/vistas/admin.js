
import { api } from "../api.js";
import {
  $,
  esc,
  mostrar,
  aviso,
  fecha,
  intentar,
  insignia,
  etiqueta
} from "../ui.js";

const ROLES = [
  "Alumno",
  "Coach",
  "PersonalMedico",
  "Directivo",
  "Administrador"
];

const DIAS = [
  "Lunes",
  "Martes",
  "Miércoles",
  "Jueves",
  "Viernes",
  "Sábado",
  "Domingo"
];

const opcionesRol = (seleccionado) =>
  ROLES.map((r) =>
    `<option value="${r}" ${r === seleccionado ? "selected" : ""}>
      ${esc(etiqueta(r))}
    </option>`
  ).join("");


// ============================================================
// USUARIOS Y ROLES
// ============================================================

async function usuarios(sesion) {
  const lista = await api.get("/api/usuarios");

  const activos = lista.filter(u => u.activo);
  const inactivos = lista.filter(u => !u.activo);

  const categoriaUsuario = (rol) => {
    switch (rol) {
      case "Alumno":
        return "alumnos";
      case "Coach":
        return "coaches";
      case "PersonalMedico":
        return "medicos";
      default:
        return "otros";
    }
  };

  const tieneNombreSeparado = (u) =>
    Boolean(
      u.nombres?.trim() &&
      u.primerApellido?.trim() &&
      u.segundoApellido?.trim()
    );

  const estadoNombre = (u) =>
    tieneNombreSeparado(u)
      ? ""
      : '<small class="vacio">Pendiente de captura</small>';

  const categorias = [
    { id: "todos", nombre: "Todos" },
    { id: "alumnos", nombre: "Alumnos" },
    { id: "coaches", nombre: "Coaches" },
    { id: "medicos", nombre: "Servicio médico" },
    { id: "otros", nombre: "Otros" }
  ];

  const conteo = {
    todos: activos.length,
    alumnos: activos.filter(u => u.rol === "Alumno").length,
    coaches: activos.filter(u => u.rol === "Coach").length,
    medicos: activos.filter(u => u.rol === "PersonalMedico").length,
    otros: activos.filter(
      u => !["Alumno", "Coach", "PersonalMedico"].includes(u.rol)
    ).length
  };

  const filaUsuario = (u, inactivo = false) => `
    <tr
      data-id="${u.id}"
      ${!inactivo ? `data-categoria="${categoriaUsuario(u.rol)}"` : ""}
    >
      <td>${esc(u.correo)}</td>

      <td>
        ${esc(u.nombreCompleto)}
        ${estadoNombre(u)}
      </td>

      <td>
        ${inactivo
          ? esc(etiqueta(u.rol))
          : `
            <select
              class="cambiar-rol"
              ${u.id === sesion.usuarioId ? "disabled" : ""}
            >
              ${opcionesRol(u.rol)}
            </select>
          `
        }
      </td>

      <td>
        ${inactivo
          ? insignia("Rechazado").replace("Rechazado", "Inactivo")
          : insignia("Aprobado").replace("Aprobado", "Activo")
        }
      </td>

      <td>
        <button
          type="button"
          class="secundario"
          data-editar-nombre
        >
          Editar nombre
        </button>

        ${
          u.id === sesion.usuarioId
            ? '<span class="vacio">Cuenta actual</span>'
            : `
              <button
                type="button"
                class="secundario"
                data-activo="${inactivo ? "1" : "0"}"
              >
                ${inactivo ? "Reactivar" : "Desactivar"}
              </button>
            `
        }
      </td>
    </tr>
  `;

  mostrar(`
    <h2>Usuarios y roles</h2>

    <form id="form-usuario" class="tarjeta">
      <h3>Dar de alta a un usuario</h3>

      <p class="vacio">
        Los alumnos se registran solos con su correo @ipn.mx.
        Aquí se da de alta al personal (coaches, médicos y directivos).
        Después cada persona crea su contraseña con el código que
        llega a su correo.
      </p>

      <div class="fila-formulario">
        <label>
          Correo institucional
          <input type="email" name="correo" required>
        </label>

        <label>
          Nombres
          <input
            type="text"
            name="nombres"
            maxlength="120"
            required
          >
        </label>

        <label>
          Primer apellido
          <input
            type="text"
            name="primerApellido"
            maxlength="120"
            required
          >
        </label>

        <label>
          Segundo apellido
          <input
            type="text"
            name="segundoApellido"
            maxlength="120"
            required
          >
        </label>

        <label>
          Rol
          <select name="rol">
            ${opcionesRol("Coach")}
          </select>
        </label>
      </div>

      <button type="submit">Dar de alta</button>
    </form>

    <section class="tarjeta">
      <h3>Administración de cuentas</h3>

      <div class="fila-formulario">
        <button
          type="button"
          class="secundario vista-usuarios"
          data-vista="activos"
          aria-pressed="true"
        >
          Cuentas activas (${activos.length})
        </button>

        <button
          type="button"
          class="secundario vista-usuarios"
          data-vista="inactivos"
          aria-pressed="false"
        >
          Cuentas inactivas (${inactivos.length})
        </button>
      </div>

      <div id="vista-activos">
        <h3>Usuarios activos</h3>

        <p class="vacio">
          Estas cuentas pueden iniciar sesión en el sistema.
        </p>

        <div id="filtros-usuarios" class="fila-formulario">
          ${categorias.map(c => `
            <button
              type="button"
              class="secundario filtro-usuarios"
              data-filtro="${c.id}"
              aria-pressed="${c.id === "todos" ? "true" : "false"}"
            >
              ${c.nombre} (${conteo[c.id]})
            </button>
          `).join("")}
        </div>

        <div class="tabla-envoltura">
          <table>
            <thead>
              <tr>
                <th>Correo</th>
                <th>Nombre completo</th>
                <th>Rol</th>
                <th>Estado</th>
                <th>Acciones</th>
              </tr>
            </thead>

            <tbody id="tabla-usuarios">
              ${activos.map(u => filaUsuario(u)).join("")}
            </tbody>
          </table>
        </div>

        <p id="usuarios-vacio-filtro" class="vacio" hidden>
          No hay usuarios registrados en esta categoría.
        </p>
      </div>

      <div id="vista-inactivos" hidden>
        <h3>Cuentas inactivas</h3>

        <p class="vacio">
          Estas cuentas no pueden iniciar sesión. Puedes reactivarlas
          para devolverles el acceso sin crear una cuenta nueva.
        </p>

        <div class="tabla-envoltura">
          <table>
            <thead>
              <tr>
                <th>Correo</th>
                <th>Nombre completo</th>
                <th>Rol</th>
                <th>Estado</th>
                <th>Acciones</th>
              </tr>
            </thead>

            <tbody id="tabla-usuarios-inactivos">
              ${inactivos.map(u => filaUsuario(u, true)).join("")}
            </tbody>
          </table>
        </div>

        ${inactivos.length === 0 ? `
          <p class="vacio">No hay cuentas inactivas.</p>
        ` : ""}
      </div>
    </section>
  `);

  // ----------------------------------------------------------
  // CAMBIAR ENTRE CUENTAS ACTIVAS E INACTIVAS
  // ----------------------------------------------------------

  document.querySelectorAll(".vista-usuarios").forEach(boton => {
    boton.addEventListener("click", () => {
      const vista = boton.dataset.vista;

      $("#vista-activos").hidden = vista !== "activos";
      $("#vista-inactivos").hidden = vista !== "inactivos";

      document.querySelectorAll(".vista-usuarios").forEach(b => {
        b.setAttribute(
          "aria-pressed",
          b.dataset.vista === vista ? "true" : "false"
        );
      });
    });
  });

  // ----------------------------------------------------------
  // FILTRAR USUARIOS ACTIVOS POR CATEGORÍA
  // ----------------------------------------------------------

  const aplicarFiltro = (categoria) => {
    const filas = document.querySelectorAll("#tabla-usuarios tr");
    let visibles = 0;

    filas.forEach(fila => {
      const coincide =
        categoria === "todos" ||
        fila.dataset.categoria === categoria;

      fila.hidden = !coincide;

      if (coincide) visibles++;
    });

    $("#usuarios-vacio-filtro").hidden = visibles > 0;

    document.querySelectorAll(".filtro-usuarios").forEach(boton => {
      boton.setAttribute(
        "aria-pressed",
        boton.dataset.filtro === categoria ? "true" : "false"
      );
    });
  };

  $("#filtros-usuarios").addEventListener("click", e => {
    const boton = e.target.closest(".filtro-usuarios");
    if (!boton) return;

    aplicarFiltro(boton.dataset.filtro);
  });

  // ----------------------------------------------------------
  // CREAR USUARIO
  // ----------------------------------------------------------

  $("#form-usuario").addEventListener("submit", async (e) => {
    e.preventDefault();

    const f = e.target.elements;

    const solicitud = {
      correo: f.correo.value.trim(),
      nombres: f.nombres.value.trim(),
      primerApellido: f.primerApellido.value.trim(),
      segundoApellido: f.segundoApellido.value.trim(),
      rol: f.rol.value
    };

    if (
      !solicitud.nombres ||
      !solicitud.primerApellido ||
      !solicitud.segundoApellido
    ) {
      aviso("Captura los nombres y ambos apellidos.", "error");
      return;
    }

    let listo = false;

    await intentar(async () => {
      await api.post("/api/usuarios", solicitud);
      listo = true;
    });

    if (listo) {
      aviso("Usuario dado de alta.");
      await usuarios(sesion);
    }
  });

  // ----------------------------------------------------------
  // EDITAR NOMBRES Y APELLIDOS
  // ----------------------------------------------------------

  const editarNombre = async (e) => {
    const boton = e.target.closest("[data-editar-nombre]");
    if (!boton) return;

    const fila = boton.closest("tr");
    const id = Number(fila.dataset.id);
    const usuario = lista.find(u => u.id === id);

    if (!usuario) return;

    const nombres = window.prompt(
      "Escribe los nombres:",
      usuario.nombres ?? ""
    );

    if (nombres === null) return;

    const primerApellido = window.prompt(
      "Escribe el primer apellido:",
      usuario.primerApellido ?? ""
    );

    if (primerApellido === null) return;

    const segundoApellido = window.prompt(
      "Escribe el segundo apellido:",
      usuario.segundoApellido ?? ""
    );

    if (segundoApellido === null) return;

    const solicitud = {
      nombres: nombres.trim(),
      primerApellido: primerApellido.trim(),
      segundoApellido: segundoApellido.trim()
    };

    if (
      !solicitud.nombres ||
      !solicitud.primerApellido ||
      !solicitud.segundoApellido
    ) {
      aviso("Los tres campos son obligatorios.", "error");
      return;
    }

    let listo = false;

    await intentar(async () => {
      await api.put(
        `/api/usuarios/${id}/nombre`,
        solicitud
      );

      listo = true;
    });

    if (listo) {
      aviso("Nombre actualizado correctamente.");
      await usuarios(sesion);
    }
  };

  $("#tabla-usuarios").addEventListener("click", editarNombre);
  $("#tabla-usuarios-inactivos").addEventListener("click", editarNombre);

  // ----------------------------------------------------------
  // CAMBIAR ROL DE UNA CUENTA ACTIVA
  // ----------------------------------------------------------

  $("#tabla-usuarios").addEventListener("change", async (e) => {
    if (!e.target.classList.contains("cambiar-rol")) return;

    const id = Number(e.target.closest("tr").dataset.id);
    let listo = false;

    await intentar(async () => {
      await api.put(`/api/usuarios/${id}/rol`, {
        rol: e.target.value
      });

      listo = true;
    });

    aviso(
      listo ? "Rol actualizado." : "No se pudo cambiar el rol.",
      listo ? "ok" : "error"
    );

    if (!listo) await usuarios(sesion);
  });

  // ----------------------------------------------------------
  // DESACTIVAR O REACTIVAR CUENTAS
  // ----------------------------------------------------------

  const cambiarEstado = async (e) => {
    const boton = e.target.closest("button[data-activo]");
    if (!boton) return;

    const fila = boton.closest("tr");
    const id = Number(fila.dataset.id);
    const activo = boton.dataset.activo === "1";

    const confirmacion = activo
      ? "¿Deseas reactivar esta cuenta? El usuario podrá iniciar sesión nuevamente."
      : "¿Deseas desactivar esta cuenta? Desaparecerá de la lista de usuarios activos.";

    if (!window.confirm(confirmacion)) return;

    let listo = false;

    await intentar(async () => {
      await api.put(`/api/usuarios/${id}/activo`, {
        activo
      });

      listo = true;
    });

    if (listo) {
      aviso(
        activo
          ? "Cuenta reactivada correctamente."
          : "Cuenta desactivada correctamente."
      );

      await usuarios(sesion);
    }
  };

  $("#tabla-usuarios").addEventListener("click", cambiarEstado);
  $("#tabla-usuarios-inactivos").addEventListener("click", cambiarEstado);
}


// ============================================================
// BITÁCORA
// ============================================================

async function bitacora() {
  const lista = await api.get("/api/auditoria");

  mostrar(`
    <h2>Bitácora de accesos</h2>

    <p class="vacio">
      Quién consultó o modificó información médica, y cuándo.
    </p>

    ${
      lista.length
        ? `
          <div class="tabla-envoltura">
            <table>
              <thead>
                <tr>
                  <th>Fecha</th>
                  <th>Usuario</th>
                  <th>Acción</th>
                  <th>Recurso</th>
                </tr>
              </thead>

              <tbody>
                ${lista.map((r) => `
                  <tr>
                    <td>${fecha(r.fecha)}</td>
                    <td>${esc(r.usuario)}</td>
                    <td>${esc(r.accion)}</td>
                    <td>${esc(r.recurso)}</td>
                  </tr>
                `).join("")}
              </tbody>
            </table>
          </div>
        `
        : '<p class="vacio">Aún no hay registros.</p>'
    }
  `);
}


// ============================================================
// FUNCIONES AUXILIARES DE HORARIOS
// ============================================================

function opcionesDia(seleccionado = "") {
  return `
    <option value="">Seleccionar día</option>

    ${DIAS.map((dia) => `
      <option
        value="${dia}"
        ${dia === seleccionado ? "selected" : ""}
      >
        ${dia}
      </option>
    `).join("")}
  `;
}

function normalizarHora(hora) {
  if (!hora) return "";

  // La API puede devolver TimeOnly como HH:mm:ss.
  return String(hora).substring(0, 5);
}

function crearFilaHorario(horario = {}) {
  return `
    <div class="fila-horario" style="
      display: flex;
      flex-wrap: wrap;
      gap: 10px;
      align-items: end;
      margin: 10px 0;
      padding: 10px;
      border: 1px solid var(--borde, #ccc);
      border-radius: 8px;
    ">
      <label>
        Día
        <select class="horario-dia">
          ${opcionesDia(horario.dia ?? "")}
        </select>
      </label>

      <label>
        Grupo (opcional)
        <input
          type="text"
          class="horario-grupo"
          maxlength="80"
          value="${esc(horario.grupo ?? "")}"
          placeholder="Ej. Principiantes"
        >
      </label>

      <label>
        Hora de inicio
        <input
          type="time"
          class="horario-inicio"
          value="${esc(normalizarHora(horario.horaInicio))}"
        >
      </label>

      <label>
        Hora de fin
        <input
          type="time"
          class="horario-fin"
          value="${esc(normalizarHora(horario.horaFin))}"
        >
      </label>

      <button
        type="button"
        class="secundario"
        data-quitar-horario
      >
        Quitar
      </button>
    </div>
  `;
}

function crearEditorHorarios(horarios = []) {
  return `
    <div class="horarios-editor">
      <div class="horarios-lista">
        ${horarios.map((h) => crearFilaHorario(h)).join("")}
      </div>

      <button
        type="button"
        class="secundario"
        data-agregar-horario
      >
        + Agregar horario
      </button>
    </div>
  `;
}

/**
 * Lee los bloques de horario del editor.
 * Ignora filas completamente vacías y rechaza filas incompletas.
 */
function leerHorarios(editor) {
  const filas = [
    ...editor.querySelectorAll(".fila-horario")
  ];

  const horarios = [];

  for (let i = 0; i < filas.length; i++) {
    const fila = filas[i];

    const dia = $(".horario-dia", fila).value;
    const grupo = $(".horario-grupo", fila).value.trim();
    const horaInicio = $(".horario-inicio", fila).value;
    const horaFin = $(".horario-fin", fila).value;

    const filaVacia =
      !dia &&
      !grupo &&
      !horaInicio &&
      !horaFin;

    if (filaVacia) continue;

    if (!dia || !horaInicio || !horaFin) {
      throw new Error(
        `Completa el día, la hora de inicio y la hora de fin del bloque ${i + 1}.`
      );
    }

    if (horaInicio >= horaFin) {
      throw new Error(
        `La hora de inicio debe ser anterior a la hora de fin en el bloque ${i + 1}.`
      );
    }

    if (grupo.length > 80) {
      throw new Error(
        `El grupo del bloque ${i + 1} no puede superar 80 caracteres.`
      );
    }

    horarios.push({
      dia,
      grupo: grupo || null,
      horaInicio,
      horaFin
    });
  }

  return horarios;
}

function conectarEditorHorarios(contenedor) {
  contenedor.addEventListener("click", (e) => {
    const agregar = e.target.closest("[data-agregar-horario]");

    if (agregar) {
      const editor = agregar.closest(".horarios-editor");
      const lista = $(".horarios-lista", editor);

      lista.insertAdjacentHTML(
        "beforeend",
        crearFilaHorario()
      );

      return;
    }

    const quitar = e.target.closest("[data-quitar-horario]");

    if (quitar) {
      const fila = quitar.closest(".fila-horario");
      fila.remove();
    }
  });
}


// ============================================================
// ACTIVIDADES
// ============================================================

async function actividades() {
  const [lista, usuarios, deportes] = await Promise.all([
    api.get("/api/actividades"),
    api.get("/api/usuarios"),
    api.get("/api/deportes")
  ]);

  // Solo se ofrecen cuentas activas cuyo rol sea Coach.
  const coachesActivos = usuarios.filter(
    (u) => u.rol === "Coach" && u.activo
  );

  function opcionesCoach(actividad = null) {
    return `
      <option value="">Sin asignar</option>

      ${coachesActivos.map((c) => `
        <option
          value="${c.id}"
          ${actividad?.coachId === c.id ? "selected" : ""}
        >
          ${esc(c.nombreCompleto)}
        </option>
      `).join("")}
    `;
  }

  function opcionesDeporte() {
    return deportes.map((d) => `
      <option value="${d.id}">
        ${esc(d.nombre)}
      </option>
    `).join("");
  }

  mostrar(`
    <h2>Actividades deportivas</h2>

    <section class="tarjeta">
      <h3>Registrar nueva actividad</h3>

      <p class="vacio">
        Puedes utilizar un deporte del catálogo o registrar uno nuevo.
        El coach que administra la actividad y el instructor que la imparte
        son datos independientes.
      </p>

      <form id="form-actividad">
        <div class="fila-formulario">
          <label>
            Nombre de la actividad
            <input
              name="nombre"
              maxlength="80"
              minlength="3"
              required
              placeholder="Ej. Entrenamiento de escalada"
            >
          </label>

          <label>
            Deporte
            <select name="modoDeporte" id="modo-deporte">
              <option value="existente">Seleccionar del catálogo</option>
              <option value="nuevo">Registrar deporte nuevo</option>
            </select>
          </label>
        </div>

        <div id="deporte-existente">
          <label>
            Deporte del catálogo
            <select name="deporteId" id="deporte-id">
              ${opcionesDeporte()}
            </select>
          </label>
        </div>

        <div id="deporte-nuevo" hidden>
          <label>
            Nombre del nuevo deporte
            <input
              name="deporteNuevo"
              id="nombre-deporte-nuevo"
              maxlength="100"
              minlength="3"
              placeholder="Ej. Escalada deportiva"
              disabled
            >
          </label>
        </div>

        <div class="fila-formulario">
          <label>
            Instructor
            <input
              name="instructorNombre"
              maxlength="120"
              placeholder="Nombre de quien imparte la actividad"
            >
          </label>

          <label>
            Horario (texto original)
            <input
              name="horario"
              maxlength="300"
              required
              placeholder="Ej. Lunes y miércoles 10:00-12:00"
            >
          </label>

          <label>
            Cupo máximo
            <input
              name="cupoMaximo"
              type="number"
              min="1"
              max="500"
              value="20"
              required
            >
          </label>

          <label>
            Coach que administra
            <select name="coachId" id="coach-nuevo">
              ${opcionesCoach()}
            </select>
          </label>
        </div>

        <h4>Horarios estructurados</h4>

        <p class="vacio">
          Registra cada día y bloque de horario por separado.
          Puedes indicar el grupo cuando existan diferentes niveles
          o categorías.
        </p>

        ${crearEditorHorarios()}

        <button type="submit">
          Registrar actividad
        </button>
      </form>
    </section>

    <h3>Actividades registradas</h3>

    <p class="vacio">
      Puedes modificar los horarios, el instructor, el coach responsable
      y el cupo. Los horarios estructurados se utilizan para detectar
      cruces entre actividades del mismo coach.
    </p>

    <div class="tabla-envoltura">
      <table>
        <thead>
          <tr>
            <th>Actividad</th>
            <th>Deporte</th>
            <th>Instructor</th>
            <th>Coach que administra</th>
            <th>Horarios estructurados</th>
            <th>Cupo</th>
            <th></th>
          </tr>
        </thead>

        <tbody>
          ${lista.map((a) => `
            <tr data-id="${a.id}">
              <td>
                <strong>${esc(a.nombre)}</strong>
                <br>
                <small>
                  ${esc(a.horario)}
                </small>
              </td>

              <td>${esc(a.deporte)}</td>

              <td>
                <input
                  type="text"
                  class="instructor"
                  maxlength="120"
                  value="${esc(a.instructor ?? "")}"
                  placeholder="Sin instructor registrado"
                >
              </td>

              <td>
                <select class="coach">
                  ${opcionesCoach(a)}
                </select>
              </td>

              <td>
                ${crearEditorHorarios(a.horarios ?? [])}
              </td>

              <td>
                <input
                  type="number"
                  class="cupo"
                  min="1"
                  max="500"
                  value="${a.cupoMaximo}"
                >
              </td>

              <td>
                <button type="button" data-guardar>
                  Guardar
                </button>
              </td>
            </tr>
          `).join("")}
        </tbody>
      </table>
    </div>
  `);

  // ----------------------------------------------------------
  // CONECTAR EDITORES DE HORARIOS
  // ----------------------------------------------------------

  const formulario = $("#form-actividad");

  conectarEditorHorarios(formulario);

  const tabla = $("#contenido tbody");

  conectarEditorHorarios(tabla);

  // ----------------------------------------------------------
  // FORMULARIO DE ALTA
  // ----------------------------------------------------------

  const modoDeporte = $("#modo-deporte");
  const contenedorExistente = $("#deporte-existente");
  const contenedorNuevo = $("#deporte-nuevo");
  const inputDeporteNuevo = $("#nombre-deporte-nuevo");
  const selectorDeporte = $("#deporte-id");

  function actualizarModoDeporte() {
    const esNuevo = modoDeporte.value === "nuevo";

    contenedorExistente.hidden = esNuevo;
    contenedorNuevo.hidden = !esNuevo;

    selectorDeporte.disabled = esNuevo;
    inputDeporteNuevo.disabled = !esNuevo;

    inputDeporteNuevo.required = esNuevo;
    selectorDeporte.required = !esNuevo;
  }

  modoDeporte.addEventListener("change", actualizarModoDeporte);
  actualizarModoDeporte();

  formulario.addEventListener("submit", async (e) => {
    e.preventDefault();

    const f = formulario.elements;

    const nombre = f.nombre.value.trim();
    const horario = f.horario.value.trim();
    const instructorNombre = f.instructorNombre.value.trim();
    const cupo = Number(f.cupoMaximo.value);
    const esNuevo = modoDeporte.value === "nuevo";

    if (nombre.length < 3 || nombre.length > 80) {
      aviso("El nombre debe tener entre 3 y 80 caracteres.", "error");
      return;
    }

    if (!horario || horario.length > 300) {
      aviso("Escribe un horario válido.", "error");
      return;
    }

    if (instructorNombre.length > 120) {
      aviso(
        "El nombre del instructor no puede superar 120 caracteres.",
        "error"
      );
      return;
    }

    if (!Number.isInteger(cupo) || cupo < 1 || cupo > 500) {
      aviso("El cupo debe ser un número entero entre 1 y 500.", "error");
      return;
    }

    let horarios;

    try {
      horarios = leerHorarios(
        $(".horarios-editor", formulario)
      );
    } catch (error) {
      aviso(error.message, "error");
      return;
    }

    const solicitud = {
      nombre,
      deporteId: esNuevo ? 0 : Number(f.deporteId.value),
      horario,
      cupoMaximo: cupo,
      tiposDocumentoRequeridos: [],
      coachId: f.coachId.value ? Number(f.coachId.value) : null,
      instructorNombre: instructorNombre || null,
      horarios
    };

    if (esNuevo) {
      const deporteNuevo = f.deporteNuevo.value.trim();

      if (deporteNuevo.length < 3 || deporteNuevo.length > 100) {
        aviso(
          "El nombre del deporte debe tener entre 3 y 100 caracteres.",
          "error"
        );
        return;
      }

      solicitud.deporteNuevo = deporteNuevo;
    }

    let listo = false;

    await intentar(async () => {
      await api.post("/api/actividades", solicitud);
      listo = true;
    });

    if (listo) {
      aviso("Actividad registrada correctamente.");
      await actividades();
    }
  });

  // ----------------------------------------------------------
  // EDICIÓN DE ACTIVIDADES EXISTENTES
  // ----------------------------------------------------------

  tabla.addEventListener("click", async (e) => {
    const boton = e.target.closest("button[data-guardar]");
    if (!boton) return;

    const fila = boton.closest("tr");

    const actividad = lista.find(
      (a) => a.id === Number(fila.dataset.id)
    );

    if (!actividad) return;

    const coach = $(".coach", fila).value;
    const cupo = Number($(".cupo", fila).value);
    const instructorNombre = $(".instructor", fila).value.trim();

    if (!Number.isInteger(cupo) || cupo < 1 || cupo > 500) {
      aviso("El cupo debe ser un número entero entre 1 y 500.", "error");
      return;
    }

    if (instructorNombre.length > 120) {
      aviso(
        "El nombre del instructor no puede superar 120 caracteres.",
        "error"
      );
      return;
    }

    let horarios;

    try {
      horarios = leerHorarios(
        $(".horarios-editor", fila)
      );
    } catch (error) {
      aviso(error.message, "error");
      return;
    }

    let listo = false;

    await intentar(async () => {
      await api.put(`/api/actividades/${actividad.id}`, {
        nombre: actividad.nombre,
        deporteId: actividad.deporteId,
        horario: actividad.horario,
        cupoMaximo: cupo,
        tiposDocumentoRequeridos:
          actividad.tiposDocumentoRequeridos ?? [],
        coachId: coach ? Number(coach) : null,
        instructorNombre: instructorNombre || null,
        horarios
      });

      listo = true;
    });

    if (listo) {
      aviso("Actividad actualizada correctamente.");
      await actividades();
    }
  });
}


// ============================================================
// SECCIONES DEL ADMINISTRADOR
// ============================================================

export const secciones = [
  {
    id: "usuarios",
    titulo: "Usuarios y roles",
    mostrar: usuarios
  },
  {
    id: "actividades",
    titulo: "Actividades",
    mostrar: actividades
  },
  {
    id: "bitacora",
    titulo: "Bitácora de accesos",
    mostrar: bitacora
  }
];
