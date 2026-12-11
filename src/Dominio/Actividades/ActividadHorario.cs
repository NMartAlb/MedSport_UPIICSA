using ServiciosEstudiantiles.Dominio.Comun;

namespace ServiciosEstudiantiles.Dominio.Actividades;

/// <summary>
/// Representa un bloque de horario de una actividad.
/// Cada registro corresponde a un solo día de la semana.
/// </summary>
public class ActividadHorario : Entidad
{
    public int ActividadId { get; set; }

    /// <summary>
    /// Día de la semana: Lunes, Martes, Miércoles,
    /// Jueves, Viernes, Sábado o Domingo.
    /// </summary>
    public string Dia { get; set; } = string.Empty;

    /// <summary>
    /// Grupo al que corresponde el horario.
    /// Ejemplo: Principiantes, Selectivo femenil.
    /// </summary>
    public string? Grupo { get; set; }

    public TimeOnly HoraInicio { get; set; }

    public TimeOnly HoraFin { get; set; }
}