
using ServiciosEstudiantiles.Dominio.Comun;

namespace ServiciosEstudiantiles.Dominio.Usuarios;

public class Usuario : Entidad
{
    public string? Boleta { get; set; }

    public string Correo { get; set; } = string.Empty;

    // Nombre completo que seguirá utilizando el resto del sistema.
    public string NombreCompleto { get; set; } = string.Empty;

    // Datos individuales de identidad.
    // Son nullable para conservar las cuentas existentes
    // mientras el administrador completa sus datos.
    public string? Nombres { get; set; }

    public string? PrimerApellido { get; set; }

    public string? SegundoApellido { get; set; }

    public Rol Rol { get; set; }

    public string? HashContrasena { get; set; }

    public bool Activo { get; set; } = true;

    public int IntentosFallidos { get; set; }

    public DateTimeOffset? BloqueadoHasta { get; set; }

    public bool TieneContrasena => !string.IsNullOrEmpty(HashContrasena);
}
