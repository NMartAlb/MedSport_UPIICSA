
using ServiciosEstudiantiles.Dominio.Comun;

namespace ServiciosEstudiantiles.Dominio.Actividades;

public class Actividad : Entidad
{
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Deporte al que pertenece esta actividad.</summary>
    public int DeporteId { get; set; }

    public string Horario { get; set; } = string.Empty;

    /// <summary>Cuenta del coach responsable. Es opcional.</summary>
    public int? CoachId { get; set; }

    /// <summary>Nombre del instructor tal como aparece en el cartel.</summary>
    public string? InstructorNombre { get; set; }

    public int CupoMaximo { get; set; }

    public bool Activa { get; set; } = true;

    /// <summary>Tipos de documento que el alumno debe entregar.</summary>
    public List<int> TiposDocumentoRequeridos { get; set; } = new();
    public List<ActividadHorario> Horarios { get; set; } = new();
}

