import { obtenerSesion, cerrarSesion, guardarSesion } from "./sesion.js";
import { $, intentar, etiqueta, marcarActiva } from "./ui.js";
import { api } from "./api.js";

const sesion = obtenerSesion();

const VISTAS = {
  Alumno: "./vistas/alumno.js",
  Coach: "./vistas/coach.js",
  PersonalMedico: "./vistas/medico.js",
  Directivo: "./vistas/directivo.js",
  Administrador: "./vistas/admin.js"
};

const ICONOS = {
  dashboard: '<rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="14" y="14" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/>',
  usuarios: '<path d="M16 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="10" cy="7" r="4"/><path d="M20 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75"/>',
  alumno: '<circle cx="12" cy="8" r="4"/><path d="M5 21v-2a7 7 0 0 1 14 0v2"/>',
  actividades: '<rect x="3" y="4" width="18" height="17" rx="2"/><path d="M16 2v4M8 2v4M3 10h18"/>',
  deportes: '<path d="M12 3a9 9 0 1 0 9 9 9 9 0 0 0-9-9Z"/><path d="m8 4 4 5 5-2M21 12l-6 2-1 6M4 18l4-4-1-6"/>',
  medico: '<path d="M12 22s8-4 8-11V5l-8-3-8 3v6c0 7 8 11 8 11Z"/><path d="M12 8v8M8 12h8"/>',
  expediente: '<path d="M4 4h16v16H4z"/><path d="M8 8h8M8 12h8M8 16h5"/>',
  urgencias: '<path d="M12 22s8-4 8-11V5l-8-3-8 3v6c0 7 8 11 8 11Z"/><path d="M12 8v5M12 16h.01"/>',
  primeros: '<path d="M10 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V5a2 2 0 0 0-2-2h-4"/><path d="M10 3a2 2 0 0 1 4 0v2h-4zM12 9v8M8 13h8"/>',
  campanas: '<path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M10 21h4"/>',
  reportes: '<path d="M3 3v18h18"/><path d="m19 9-5 5-4-4-5 5"/><path d="M15 9h4v4"/>',
  documentos: '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><path d="M14 2v6h6M8 13h8M8 17h8"/>',
  notificaciones: '<path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M10 21h4"/>',
  perfil: '<circle cx="12" cy="8" r="4"/><path d="M5 21v-2a7 7 0 0 1 14 0v2"/>',
  instalaciones: '<path d="M3 21h18M5 21V7l7-4 7 4v14M9 21v-6h6v6M9 9h.01M15 9h.01"/>',
  configuracion: '<circle cx="12" cy="12" r="3"/><path d="m19.4 15 .1.1 1.4 1.1-1.4 2.4-1.7-.6a8 8 0 0 1-1.7 1l-.3 1.8h-2.8l-.3-1.8a8 8 0 0 1-1.7-1l-1.7.6-1.4-2.4L5.3 15a8 8 0 0 1 0-2l-1.4-1.1 1.4-2.4 1.7.6a8 8 0 0 1 1.7-1L9 7.3h2.8l.3 1.8a8 8 0 0 1 1.7 1l1.7-.6 1.4 2.4-1.4 1.1a8 8 0 0 1-.1 2Z"/>',
  default: '<circle cx="12" cy="12" r="9"/><path d="M12 8v8M8 12h8"/>'
};

function icono(nombre) {
  return `<svg class="icono-menu" viewBox="0 0 24 24"
    fill="none" stroke="currentColor" stroke-width="1.7"
    stroke-linecap="round" stroke-linejoin="round"
    aria-hidden="true">${nombre}</svg>`;
}

function iconoSeccion(titulo, id) {
  const texto = `${id ?? ""} ${titulo ?? ""}`.toLowerCase();

  if (/dashboard|inicio|principal/.test(texto)) return icono(ICONOS.dashboard);
  if (/usuario|rol/.test(texto)) return icono(ICONOS.usuarios);
  if (/alumno|inscrito/.test(texto)) return icono(ICONOS.alumno);
  if (/actividad|horario|asistencia/.test(texto)) return icono(ICONOS.actividades);
  if (/deporte|coach/.test(texto)) return icono(ICONOS.deportes);
  if (/valoraci|servicio.m[eé]dico/.test(texto)) return icono(ICONOS.medico);
  if (/expediente|consulta/.test(texto)) return icono(ICONOS.expediente);
  if (/urgencia/.test(texto)) return icono(ICONOS.urgencias);
  if (/primeros.auxilios/.test(texto)) return icono(ICONOS.primeros);
  if (/campa[ñ]a/.test(texto)) return icono(ICONOS.campanas);
  if (/reporte|estad[ií]stica/.test(texto)) return icono(ICONOS.reportes);
  if (/documento|revisi[oó]n/.test(texto)) return icono(ICONOS.documentos);
  if (/notificaci[oó]n/.test(texto)) return icono(ICONOS.notificaciones);
  if (/perfil|cuenta/.test(texto)) return icono(ICONOS.perfil);
  if (/instalaci[oó]n/.test(texto)) return icono(ICONOS.instalaciones);
  if (/configuraci[oó]n/.test(texto)) return icono(ICONOS.configuracion);

  return icono(ICONOS.default);
}

function iniciales(nombre) {
  return (nombre || "Usuario")
    .trim()
    .split(/\s+/)
    .slice(0, 2)
    .map(p => p.charAt(0).toUpperCase())
    .join("");
}

function configurarSidebar() {
  const sidebar = $("#sidebar");
  const fondo = $("#sidebar-fondo");
  const botonColapsar = $("#sidebar-colapsar");
  const botonMovil = $("#menu-movil");

  botonColapsar.addEventListener("click", () => {
    document.body.classList.toggle("sidebar-colapsado");

    const colapsado = document.body.classList.contains("sidebar-colapsado");
    botonColapsar.setAttribute(
      "aria-label",
      colapsado ? "Expandir menú" : "Contraer menú"
    );
    botonColapsar.title = colapsado ? "Expandir menú" : "Contraer menú";
  });

  function cerrarMovil() {
    sidebar.classList.remove("sidebar-abierto");
    fondo.classList.remove("visible");
    botonMovil.setAttribute("aria-expanded", "false");
  }

  botonMovil.addEventListener("click", () => {
    const abierto = sidebar.classList.toggle("sidebar-abierto");
    fondo.classList.toggle("visible", abierto);
    botonMovil.setAttribute("aria-expanded", String(abierto));
  });

  fondo.addEventListener("click", cerrarMovil);

  window.addEventListener("resize", () => {
    if (window.innerWidth > 800) cerrarMovil();
  });

  return cerrarMovil;
}

function escaparHtml(valor) {
  return String(valor ?? "").replace(/[&<>"']/g, caracter => ({
    "&": "&amp;",
    "<": "&lt;",
    ">": "&gt;",
    '"': "&quot;",
    "'": "&#39;"
  })[caracter]);
}

async function mostrarFormularioPerfil(perfil) {
  const contenido = $("#contenido");
  const menu = $("#menu");

  menu.innerHTML = "";
  $("#titulo-seccion").textContent = "Completa tu perfil";

  const nombresExistentes = perfil.nombres || "";
  const primerApellidoExistente = perfil.primerApellido || "";
  const segundoApellidoExistente = perfil.segundoApellido || "";
  const boletaExistente = perfil.boleta || "";

  const nombresBloqueados = Boolean(nombresExistentes.trim());
  const primerApellidoBloqueado = Boolean(primerApellidoExistente.trim());
  const segundoApellidoBloqueado = Boolean(segundoApellidoExistente.trim());
  const boletaBloqueada = Boolean(boletaExistente.trim());

  contenido.innerHTML = `
    <section class="tarjeta" style="
      max-width: 650px;
      margin: 24px auto;
      padding: 28px;
    ">
      <h2 style="margin-bottom: 10px;">Completa tus datos personales</h2>

      <p style="margin-bottom: 24px;">
        Antes de ingresar al sistema necesitamos completar la información
        de tu cuenta de alumno.
      </p>

      <form id="form-perfil-alumno">

        <div style="margin-bottom: 20px;">
          <label for="perfil-nombres" style="display:block;margin-bottom:8px;">
            Nombre(s)
          </label>
          <input
            id="perfil-nombres"
            name="nombres"
            type="text"
            maxlength="120"
            value="${escaparHtml(nombresExistentes)}"
            ${nombresBloqueados ? "readonly" : "required"}
            placeholder="Escribe tus nombres"
            style="width:100%;padding:12px;"
          />
        </div>

        <div style="margin-bottom: 20px;">
          <label for="perfil-primer-apellido" style="display:block;margin-bottom:8px;">
            Primer apellido
          </label>
          <input
            id="perfil-primer-apellido"
            name="primerApellido"
            type="text"
            maxlength="120"
            value="${escaparHtml(primerApellidoExistente)}"
            ${primerApellidoBloqueado ? "readonly" : "required"}
            placeholder="Escribe tu primer apellido"
            style="width:100%;padding:12px;"
          />
        </div>

        <div style="margin-bottom: 20px;">
          <label for="perfil-segundo-apellido" style="display:block;margin-bottom:8px;">
            Segundo apellido
          </label>
          <input
            id="perfil-segundo-apellido"
            name="segundoApellido"
            type="text"
            maxlength="120"
            value="${escaparHtml(segundoApellidoExistente)}"
            ${segundoApellidoBloqueado ? "readonly" : "required"}
            placeholder="Escribe tu segundo apellido"
            style="width:100%;padding:12px;"
          />
        </div>

        <div style="margin-bottom: 20px;">
          <label for="perfil-boleta" style="display:block;margin-bottom:8px;">
            Boleta
          </label>
          <input
            id="perfil-boleta"
            name="boleta"
            type="text"
            inputmode="numeric"
            pattern="[0-9]{10}"
            maxlength="10"
            minlength="10"
            value="${escaparHtml(boletaExistente)}"
            ${boletaBloqueada ? "readonly" : "required"}
            placeholder="Ingresa tus 10 dígitos"
            style="width:100%;padding:12px;"
          />
          ${boletaBloqueada
            ? '<small>Esta boleta ya está registrada y no puede modificarse aquí.</small>'
            : '<small>Debe contener exactamente 10 números.</small>'}
        </div>

        <p id="error-perfil" class="texto-error" role="alert"></p>

        <button
          id="guardar-perfil"
          type="submit"
          class="boton boton-primario"
          style="width:100%;padding:12px;"
        >
          Guardar mis datos
        </button>
      </form>
    </section>
  `;

  const formulario = $("#form-perfil-alumno");
  const error = $("#error-perfil");
  const boton = $("#guardar-perfil");

  formulario.addEventListener("submit", async evento => {
    evento.preventDefault();

    error.textContent = "";
    boton.disabled = true;
    boton.textContent = "Guardando...";

    try {
      const datos = new FormData(formulario);

      const respuesta = await api.put("/api/alumnos/mi-perfil", {
        nombres: datos.get("nombres"),
        primerApellido: datos.get("primerApellido"),
        segundoApellido: datos.get("segundoApellido"),
        boleta: datos.get("boleta")
      });

      if (!respuesta?.completo) {
        throw new Error("No se pudieron completar todos tus datos.");
      }

      sesion.nombreCompleto = respuesta.nombreCompleto;
      guardarSesion(sesion);

      window.location.reload();
    } catch (ex) {
      error.textContent = ex.message || "No se pudieron guardar tus datos.";
      boton.disabled = false;
      boton.textContent = "Guardar mis datos";
    }
  });
}

async function iniciar() {
  if (!sesion) {
    window.location.replace("index.html");
    return;
  }

  const archivo = VISTAS[sesion.rol];

  if (!archivo) {
    $("#contenido").textContent = "Tu rol no tiene vistas disponibles.";
    return;
  }

  const nombre = sesion.nombreCompleto || "Usuario";
  const rol = etiqueta(sesion.rol);

  $("#usuario").textContent = `${nombre} · ${rol}`;
  $("#sidebar-nombre").textContent = nombre;
  $("#sidebar-rol").textContent = rol;
  $("#avatar-usuario").textContent = iniciales(nombre);
  $("#avatar-topbar").textContent = iniciales(nombre);

  $("#salir").addEventListener("click", cerrarSesion);

  const cerrarMovil = configurarSidebar();

  try {
    // Los alumnos deben completar sus datos antes de acceder al panel.
    if (sesion.rol === "Alumno") {
      const perfil = await api.get("/api/alumnos/mi-perfil");

      if (!perfil.completo) {
        await mostrarFormularioPerfil(perfil);
        return;
      }

      if (perfil.nombreCompleto) {
        sesion.nombreCompleto = perfil.nombreCompleto;
        guardarSesion(sesion);
      }
    }

    const { secciones } = await import(archivo);
    const menu = $("#menu");

    if (!Array.isArray(secciones) || secciones.length === 0) {
      $("#contenido").textContent = "No hay secciones disponibles para este perfil.";
      return;
    }

    menu.innerHTML = secciones.map(s => `
      <button type="button"
        class="menu-item"
        data-id="${escaparHtml(s.id)}"
        title="${escaparHtml(s.titulo)}">
        ${iconoSeccion(s.titulo, s.id)}
        <span class="menu-item-texto">${escaparHtml(s.titulo)}</span>
      </button>
    `).join("");

    async function abrir(id) {
      const seccion = secciones.find(s => s.id === id);
      if (!seccion) return;

      marcarActiva(menu, id);

      menu.querySelectorAll(".menu-item").forEach(b => {
        if (b.dataset.id === id) {
          b.classList.add("activo");
          b.setAttribute("aria-current", "page");
        } else {
          b.classList.remove("activo");
          b.removeAttribute("aria-current");
        }
      });

      $("#titulo-seccion").textContent = seccion.titulo;
      cerrarMovil();

      $("#contenido").innerHTML = `
        <div class="cargando-panel">
          <span class="cargando-spinner"></span>
          Cargando ${seccion.titulo.toLowerCase()}...
        </div>
      `;

      await intentar(() => seccion.mostrar(sesion));
    }

    menu.addEventListener("click", e => {
      const boton = e.target.closest("button[data-id]");
      if (boton) abrir(boton.dataset.id);
    });

    await abrir(secciones[0].id);
  } catch (error) {
    console.error("Error al cargar el panel:", error);
    $("#contenido").innerHTML = `
      <section class="tarjeta">
        <h2>No se pudo cargar el panel</h2>
        <p>Ocurrió un error al cargar las secciones de tu perfil.</p>
        <p class="texto-error">${escaparHtml(error.message || "Error desconocido")}</p>
      </section>
    `;
  }
}

iniciar();
