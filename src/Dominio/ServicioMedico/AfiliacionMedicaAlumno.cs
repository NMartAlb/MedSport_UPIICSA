using ServiciosEstudiantiles.Dominio.Comun;

namespace ServiciosEstudiantiles.Dominio.ServicioMedico;

/// <summary>
/// Datos de afiliación y contacto de emergencia proporcionados
/// por el alumno. El NSS se almacena cifrado, nunca en texto plano.
/// </summary>
public class AfiliacionMedicaAlumno : Entidad
{
    public int AlumnoId { get; set; }

    public string Institucion { get; set; } = string.Empty;

    // Contenido cifrado mediante AES-GCM.
    public string? NssCifrado { get; set; }

    public string? Umf { get; set; }

    public string? ContactoEmergenciaNombre { get; set; }

    public string? ContactoEmergenciaParentesco { get; set; }

    public string? ContactoEmergenciaTelefono { get; set; }

    public DateTimeOffset FechaActualizacion { get; set; }
}
