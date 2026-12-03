using ServiciosEstudiantiles.Dominio.Comun;

namespace ServiciosEstudiantiles.Dominio.Actividades;

public enum TipoActividad { Deportiva = 1, Cultural = 2 }

public class Actividad : Entidad
{
    public string Nombre { get; set; } = string.Empty;
    public TipoActividad Tipo { get; set; }
    public string Horario { get; set; } = string.Empty;
    /// <summary>Cuenta del coach responsable. Es opcional: puede ligarse después de crear la actividad.</summary>
    public int? CoachId { get; set; }

    /// <summary>Nombre del instructor tal como aparece en el cartel de actividades.</summary>
    public string? InstructorNombre { get; set; }
    public int CupoMaximo { get; set; }
    public bool Activa { get; set; } = true;

    /// <summary>Ids de los tipos de documento que el alumno debe entregar para esta actividad.</summary>
    public List<int> TiposDocumentoRequeridos { get; set; } = new();
}
