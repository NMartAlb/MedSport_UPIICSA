
namespace ServiciosEstudiantiles.Aplicacion.Actividades;

/// <summary>
/// Horario estructurado que se devuelve al consultar una actividad.
/// </summary>
public record ActividadHorarioDto(
    int Id,
    string Dia,
    string? Grupo,
    TimeOnly HoraInicio,
    TimeOnly HoraFin);

/// <summary>
/// Bloque de horario recibido al crear o editar una actividad.
/// </summary>
public record GuardarActividadHorarioSolicitud(
    string Dia,
    string? Grupo,
    TimeOnly HoraInicio,
    TimeOnly HoraFin);

/// <summary>
/// Información de una actividad deportiva.
/// </summary>
public record ActividadDto(
    int Id,
    string Nombre,
    int DeporteId,
    string Deporte,
    string Horario,
    int? CoachId,
    string Coach,
    string? Instructor,
    int CupoMaximo,
    int CupoDisponible,
    IReadOnlyList<int> TiposDocumentoRequeridos,
    IReadOnlyList<ActividadHorarioDto>? Horarios = null);

/// <summary>
/// Datos necesarios para crear o editar una actividad.
/// Horario conserva el texto original; Horarios contiene los bloques estructurados.
/// </summary>
public record GuardarActividadSolicitud(
    string Nombre,
    int DeporteId,
    string Horario,
    int CupoMaximo,
    List<int>? TiposDocumentoRequeridos,
    int? CoachId,
    string? DeporteNuevo = null,
    string? InstructorNombre = null,
    List<GuardarActividadHorarioSolicitud>? Horarios = null);
