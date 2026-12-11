using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Aplicacion.Deportes;
using ServiciosEstudiantiles.Aplicacion.Documentos;
using ServiciosEstudiantiles.Aplicacion.Inscripciones;
using ServiciosEstudiantiles.Dominio.Actividades;
using ServiciosEstudiantiles.Dominio.Comun;
using ServiciosEstudiantiles.Dominio.Deportes;
using ServiciosEstudiantiles.Dominio.Documentos;

namespace ServiciosEstudiantiles.Aplicacion.Actividades;

public class ActividadServicio
{
    private readonly IActividadRepositorio _actividades;
    private readonly IInscripcionRepositorio _inscripciones;
    private readonly IUsuarioRepositorio _usuarios;
    private readonly ITipoDocumentoRepositorio _tipos;
    private readonly IDeporteRepositorio _deportes;
    private readonly ITransaccionAplicacion _transaccion;

    private static readonly string[] DiasValidos =
    {
        "Lunes",
        "Martes",
        "Miércoles",
        "Jueves",
        "Viernes",
        "Sábado",
        "Domingo"
    };

    public ActividadServicio(
        IActividadRepositorio actividades,
        IInscripcionRepositorio inscripciones,
        IUsuarioRepositorio usuarios,
        ITipoDocumentoRepositorio tipos,
        IDeporteRepositorio deportes,
        ITransaccionAplicacion transaccion)
    {
        _actividades = actividades;
        _inscripciones = inscripciones;
        _usuarios = usuarios;
        _tipos = tipos;
        _deportes = deportes;
        _transaccion = transaccion;
    }

    public async Task<IReadOnlyList<ActividadDto>> ListarAsync(
        UsuarioActual quien)
    {
        var actividades = await _actividades.BuscarAsync(a =>
            a.Activa &&
            (quien.Rol != Rol.Coach || a.CoachId == quien.Id));

        var inscripciones = await _inscripciones.BuscarAsync(
            i => !i.Cancelada);

        var coaches = await NombresDeCoachesAsync();
        var deportes = await NombresDeDeportesAsync();

        return actividades
            .OrderBy(a => a.Nombre)
            .Select(a => Mapear(
                a,
                inscripciones.Count(i => i.ActividadId == a.Id),
                coaches,
                deportes))
            .ToList();
    }

    public async Task<ActividadDto> CrearAsync(
        UsuarioActual quien,
        GuardarActividadSolicitud solicitud)
    {
        ValidarRolAdministrador(quien);

        await ValidarSolicitudAsync(
            solicitud,
            permitirDeporteNuevo: true);

        return await _transaccion.EjecutarAsync(async () =>
        {
            int deporteId;

            if (!string.IsNullOrWhiteSpace(solicitud.DeporteNuevo))
            {
                var nombreDeporte = solicitud.DeporteNuevo.Trim();

                await ValidarNombreDeporteNuevoAsync(nombreDeporte);

                var deporte = await _deportes.AgregarAsync(new Deporte
                {
                    Nombre = nombreDeporte,
                    Activo = true
                });

                deporteId = deporte.Id;
            }
            else
            {
                deporteId = solicitud.DeporteId;
            }

            var coachId = await ResolverCoachAsync(solicitud.CoachId);

            var horarios = NormalizarHorarios(solicitud.Horarios);

            await ValidarDisponibilidadCoachAsync(
                coachId,
                horarios);

            var nueva = await _actividades.AgregarAsync(new Actividad
            {
                Nombre = solicitud.Nombre.Trim(),
                DeporteId = deporteId,
                Horario = solicitud.Horario.Trim(),
                CupoMaximo = solicitud.CupoMaximo,
                CoachId = coachId,
                InstructorNombre = NormalizarInstructor(
                    solicitud.InstructorNombre),
                TiposDocumentoRequeridos =
                    (solicitud.TiposDocumentoRequeridos ?? new List<int>())
                    .Distinct()
                    .ToList(),
                Horarios = horarios
            });

            return await MapearAsync(nueva);
        });
    }

    public async Task<ActividadDto> EditarAsync(
        UsuarioActual quien,
        int id,
        GuardarActividadSolicitud solicitud)
    {
        ValidarRolAdministrador(quien);

        var actividad = await ObtenerActivaAsync(id);

        if (!string.IsNullOrWhiteSpace(solicitud.DeporteNuevo))
        {
            throw new ReglaNegocioException(
                "No se puede registrar un deporte nuevo al editar una actividad. " +
                "Selecciona un deporte del catálogo.");
        }

        await ValidarSolicitudAsync(solicitud);

        var inscritos = (await _inscripciones.BuscarAsync(
            i => i.ActividadId == id && !i.Cancelada)).Count;

        if (solicitud.CupoMaximo < inscritos)
        {
            throw new ReglaNegocioException(
                $"El cupo no puede ser menor a los {inscritos} alumnos ya inscritos.");
        }

        var coachId = await ResolverCoachAsync(solicitud.CoachId);

        var horarios = NormalizarHorarios(solicitud.Horarios);

        await ValidarDisponibilidadCoachAsync(
            coachId,
            horarios,
            actividad.Id);

        actividad.Nombre = solicitud.Nombre.Trim();
        actividad.DeporteId = solicitud.DeporteId;
        actividad.Horario = solicitud.Horario.Trim();
        actividad.CupoMaximo = solicitud.CupoMaximo;
        actividad.CoachId = coachId;
        actividad.InstructorNombre = NormalizarInstructor(
            solicitud.InstructorNombre);

        actividad.TiposDocumentoRequeridos =
            (solicitud.TiposDocumentoRequeridos ?? new List<int>())
            .Distinct()
            .ToList();

        // Sustituye los bloques anteriores por los recibidos.
        actividad.Horarios.Clear();

        foreach (var horario in horarios)
        {
            actividad.Horarios.Add(horario);
        }

        await _actividades.ActualizarAsync(actividad);

        return await MapearAsync(actividad);
    }

    public async Task EliminarAsync(
        UsuarioActual quien,
        int id)
    {
        ValidarRolAdministrador(quien);

        var actividad = await ObtenerActivaAsync(id);

        // Baja lógica: conserva inscripciones e historial.
        actividad.Activa = false;

        await _actividades.ActualizarAsync(actividad);
    }

    private static void ValidarRolAdministrador(UsuarioActual quien)
    {
        if (quien.Rol != Rol.Administrador)
        {
            throw new AccesoDenegadoException(
                "Solo el administrador puede crear, editar o eliminar actividades.");
        }
    }

    private async Task<Actividad> ObtenerActivaAsync(int id)
    {
        var actividad = await _actividades.ObtenerAsync(id);

        if (actividad is null || !actividad.Activa)
        {
            throw new NoEncontradoException(
                "La actividad no existe.");
        }

        return actividad;
    }

    /// <summary>
    /// Valida que la cuenta asignada exista, esté activa
    /// y tenga el rol de coach.
    /// </summary>
    private async Task<int?> ResolverCoachAsync(int? coachId)
    {
        if (coachId is null)
            return null;

        var coach = await _usuarios.ObtenerAsync(coachId.Value);

        if (coach is null ||
            coach.Rol != Rol.Coach ||
            !coach.Activo)
        {
            throw new ReglaNegocioException(
                "El coach indicado no existe o está inactivo.");
        }

        return coach.Id;
    }

    private static string? NormalizarInstructor(string? instructor)
    {
        return string.IsNullOrWhiteSpace(instructor)
            ? null
            : instructor.Trim();
    }

    private async Task ValidarDeporteAsync(int deporteId)
    {
        if (deporteId <= 0)
        {
            throw new ReglaNegocioException(
                "Selecciona un deporte del catálogo.");
        }

        var deporte = await _deportes.ObtenerAsync(deporteId);

        if (deporte is null || !deporte.Activo)
        {
            throw new ReglaNegocioException(
                "El deporte seleccionado no existe o está inactivo.");
        }
    }

    private async Task ValidarNombreDeporteNuevoAsync(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre) ||
            nombre.Length is < 3 or > 100)
        {
            throw new ReglaNegocioException(
                "El nombre del deporte debe tener entre 3 y 100 caracteres.");
        }

        var deportes = await _deportes.ListarAsync();

        var duplicado = deportes.Any(d =>
            string.Equals(
                d.Nombre.Trim(),
                nombre,
                StringComparison.OrdinalIgnoreCase));

        if (duplicado)
        {
            throw new ReglaNegocioException(
                "Ese deporte ya está registrado en el catálogo. " +
                "Selecciona el deporte existente.");
        }
    }

    private async Task ValidarSolicitudAsync(
        GuardarActividadSolicitud s,
        bool permitirDeporteNuevo = false)
    {
        if (string.IsNullOrWhiteSpace(s.Nombre) ||
            s.Nombre.Trim().Length is < 3 or > 80)
        {
            throw new ReglaNegocioException(
                "El nombre debe tener entre 3 y 80 caracteres.");
        }

        if (string.IsNullOrWhiteSpace(s.Horario) ||
            s.Horario.Length > 300)
        {
            throw new ReglaNegocioException(
                "El horario es obligatorio (máximo 300 caracteres).");
        }

        if (s.InstructorNombre?.Trim().Length > 120)
        {
            throw new ReglaNegocioException(
                "El nombre del instructor no puede superar 120 caracteres.");
        }

        if (s.CupoMaximo is < 1 or > 500)
        {
            throw new ReglaNegocioException(
                "El cupo debe estar entre 1 y 500.");
        }

        var registraDeporteNuevo =
            !string.IsNullOrWhiteSpace(s.DeporteNuevo);

        if (registraDeporteNuevo)
        {
            if (!permitirDeporteNuevo)
            {
                throw new ReglaNegocioException(
                    "No se permite registrar un deporte nuevo en esta operación.");
            }

            if (s.DeporteId > 0)
            {
                throw new ReglaNegocioException(
                    "Selecciona un deporte existente o registra uno nuevo, no ambos.");
            }

            var nombre = s.DeporteNuevo!.Trim();

            if (nombre.Length is < 3 or > 100)
            {
                throw new ReglaNegocioException(
                    "El nombre del deporte debe tener entre 3 y 100 caracteres.");
            }
        }
        else
        {
            await ValidarDeporteAsync(s.DeporteId);
        }

        ValidarHorarios(s.Horarios);

        var ids = (s.TiposDocumentoRequeridos ?? new List<int>())
            .Distinct()
            .ToList();

        if (ids.Count > 0)
        {
            var validos = await _tipos.BuscarAsync(t =>
                ids.Contains(t.Id) &&
                t.Contexto == ContextoTramite.Actividad);

            if (validos.Count != ids.Count)
            {
                throw new ReglaNegocioException(
                    "Alguno de los documentos requeridos no existe.");
            }
        }
    }

    /// <summary>
    /// Valida la estructura de los horarios recibidos.
    /// No exige horarios cuando la actividad todavía no tiene coach.
    /// </summary>
    private static void ValidarHorarios(
        List<GuardarActividadHorarioSolicitud>? horarios)
    {
        if (horarios is null)
            return;

        foreach (var horario in horarios)
        {
            if (horario is null)
            {
                throw new ReglaNegocioException(
                    "Se recibió un bloque de horario inválido.");
            }

            if (string.IsNullOrWhiteSpace(horario.Dia) ||
                !DiasValidos.Contains(
                    horario.Dia.Trim(),
                    StringComparer.OrdinalIgnoreCase))
            {
                throw new ReglaNegocioException(
                    "Cada horario debe tener un día válido de la semana.");
            }

            if (horario.HoraInicio >= horario.HoraFin)
            {
                throw new ReglaNegocioException(
                    $"La hora de inicio debe ser anterior a la hora de fin ({horario.Dia}).");
            }

            if (horario.Grupo?.Trim().Length > 80)
            {
                throw new ReglaNegocioException(
                    "El nombre del grupo no puede superar 80 caracteres.");
            }
        }
    }

    private static List<ActividadHorario> NormalizarHorarios(
        List<GuardarActividadHorarioSolicitud>? horarios)
    {
        if (horarios is null)
            return new List<ActividadHorario>();

        return horarios.Select(h => new ActividadHorario
        {
            Dia = DiasValidos.First(d =>
                string.Equals(
                    d,
                    h.Dia.Trim(),
                    StringComparison.OrdinalIgnoreCase)),
            Grupo = NormalizarGrupo(h.Grupo),
            HoraInicio = h.HoraInicio,
            HoraFin = h.HoraFin
        }).ToList();
    }

    private static string? NormalizarGrupo(string? grupo)
    {
        return string.IsNullOrWhiteSpace(grupo)
            ? null
            : grupo.Trim();
    }

    /// <summary>
    /// Comprueba que el coach tenga horarios estructurados y que
    /// no existan cruces con sus otras actividades activas.
    /// </summary>
    private async Task ValidarDisponibilidadCoachAsync(
        int? coachId,
        List<ActividadHorario> horarios,
        int? actividadIdActual = null)
    {
        if (coachId is null)
            return;

        if (horarios.Count == 0)
        {
            throw new ReglaNegocioException(
                "No se puede asignar un coach sin registrar primero " +
                "al menos un horario estructurado.");
        }

        var actividadesDelCoach = await _actividades.BuscarAsync(a =>
            a.Activa &&
            a.CoachId == coachId.Value &&
            (!actividadIdActual.HasValue ||
             a.Id != actividadIdActual.Value));

        foreach (var actividadExistente in actividadesDelCoach)
        {
            if (actividadExistente.Horarios is null ||
                actividadExistente.Horarios.Count == 0)
            {
                throw new ReglaNegocioException(
                    $"No se puede validar la disponibilidad del coach porque " +
                    $"la actividad '{actividadExistente.Nombre}' todavía no tiene " +
                    "horarios estructurados. Registra sus horarios antes de " +
                    "asignar nuevas actividades a este coach.");
            }

            foreach (var nuevo in horarios)
            {
                foreach (var existente in actividadExistente.Horarios)
                {
                    var mismoDia = string.Equals(
                        nuevo.Dia,
                        existente.Dia,
                        StringComparison.OrdinalIgnoreCase);

                    if (!mismoDia)
                        continue;

                    var seCruzan =
                        nuevo.HoraInicio < existente.HoraFin &&
                        existente.HoraInicio < nuevo.HoraFin;

                    if (seCruzan)
                    {
                        throw new ReglaNegocioException(
                            $"El coach ya tiene un horario ocupado en la actividad " +
                            $"'{actividadExistente.Nombre}': {existente.Dia} " +
                            $"{existente.HoraInicio:HH\\:mm}-{existente.HoraFin:HH\\:mm}. " +
                            $"El nuevo horario {nuevo.HoraInicio:HH\\:mm}-" +
                            $"{nuevo.HoraFin:HH\\:mm} se cruza con ese bloque.");
                    }
                }
            }
        }
    }

    private async Task<ActividadDto> MapearAsync(
        Actividad actividad)
    {
        var inscritos = (await _inscripciones.BuscarAsync(
            i => i.ActividadId == actividad.Id && !i.Cancelada)).Count;

        var coaches = await NombresDeCoachesAsync();
        var deportes = await NombresDeDeportesAsync();

        return Mapear(
            actividad,
            inscritos,
            coaches,
            deportes);
    }

    private async Task<Dictionary<int, string>> NombresDeCoachesAsync()
    {
        var coaches = await _usuarios.BuscarAsync(
            u => u.Rol == Rol.Coach && u.Activo);

        return coaches.ToDictionary(
            c => c.Id,
            c => c.NombreCompleto);
    }

    private async Task<Dictionary<int, string>> NombresDeDeportesAsync()
    {
        var deportes = await _deportes.BuscarAsync(
            d => d.Activo);

        return deportes.ToDictionary(
            d => d.Id,
            d => d.Nombre);
    }

    private static ActividadDto Mapear(
        Actividad actividad,
        int inscritos,
        Dictionary<int, string> coaches,
        Dictionary<int, string> deportes)
    {
        var nombreDeporte = deportes.TryGetValue(
            actividad.DeporteId,
            out var deporte)
                ? deporte
                : "Deporte no disponible";

        var horarios = (actividad.Horarios ??
            new List<ActividadHorario>())
            .Select(h => new ActividadHorarioDto(
                h.Id,
                h.Dia,
                h.Grupo,
                h.HoraInicio,
                h.HoraFin))
            .ToList();

        return new ActividadDto(
            actividad.Id,
            actividad.Nombre,
            actividad.DeporteId,
            nombreDeporte,
            actividad.Horario,
            actividad.CoachId,
            NombreParaMostrar(actividad, coaches),
            actividad.InstructorNombre,
            actividad.CupoMaximo,
            Math.Max(0, actividad.CupoMaximo - inscritos),
            actividad.TiposDocumentoRequeridos,
            horarios);
    }

    private static string NombreParaMostrar(
        Actividad actividad,
        Dictionary<int, string> coaches)
    {
        if (actividad.CoachId.HasValue &&
            coaches.TryGetValue(
                actividad.CoachId.Value,
                out var nombre))
        {
            return nombre;
        }

        return "Sin asignar";
    }
}

