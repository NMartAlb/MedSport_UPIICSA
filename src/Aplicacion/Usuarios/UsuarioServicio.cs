
using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Dominio.Comun;
using ServiciosEstudiantiles.Dominio.Usuarios;

namespace ServiciosEstudiantiles.Aplicacion.Usuarios;

public record UsuarioDto(
    int Id,
    string Correo,
    string NombreCompleto,
    string? Nombres,
    string? PrimerApellido,
    string? SegundoApellido,
    string Rol,
    bool Activo
);

public record AlumnoDto(int Id, string Correo, string NombreCompleto);

public record CrearUsuarioSolicitud(
    string Correo,
    string Nombres,
    string PrimerApellido,
    string SegundoApellido,
    Rol Rol
);

public record ActualizarNombreUsuarioSolicitud(
    string Nombres,
    string PrimerApellido,
    string SegundoApellido
);

public record CambiarRolSolicitud(Rol Rol);

public record CambiarActivoSolicitud(bool Activo);

public static class UsuarioRepositorioExtensiones
{
    /// <summary>Devuelve al alumno o falla si no existe o no es alumno.</summary>
    public static async Task<Usuario> ObtenerAlumnoAsync(
        this IUsuarioRepositorio repo,
        int alumnoId)
    {
        var usuario = await repo.ObtenerAsync(alumnoId);

        if (usuario is null || usuario.Rol != Rol.Alumno)
            throw new NoEncontradoException("Alumno no encontrado.");

        return usuario;
    }
}

/// <summary>Administración de usuarios y roles (solo el Administrador).</summary>
public class UsuarioServicio
{
    private readonly IUsuarioRepositorio _usuarios;

    public UsuarioServicio(IUsuarioRepositorio usuarios)
    {
        _usuarios = usuarios;
    }

    public async Task<IReadOnlyList<UsuarioDto>> ListarAsync() =>
        (await _usuarios.ListarAsync())
            .OrderBy(u => u.Correo)
            .Select(Mapear)
            .ToList();

    public async Task<UsuarioDto> CrearAsync(CrearUsuarioSolicitud solicitud)
    {
        if (!ValidadorCorreoInstitucional.EsValido(
            solicitud.Correo, out var correo))
        {
            throw new ReglaNegocioException(
                "Solo se permiten correos institucionales del dominio ipn.mx.");
        }

        var (nombres, primerApellido, segundoApellido, nombreCompleto) =
            ValidarYConstruirNombre(
                solicitud.Nombres,
                solicitud.PrimerApellido,
                solicitud.SegundoApellido);

        if (!Enum.IsDefined(solicitud.Rol))
            throw new ReglaNegocioException("Rol no válido.");

        if ((await _usuarios.BuscarAsync(u => u.Correo == correo)).Count > 0)
            throw new ReglaNegocioException(
                "Ya existe un usuario con ese correo.");

        // Se crea sin contraseña: la persona la crea después
        // con el código que llega a su correo.
        var nuevo = await _usuarios.AgregarAsync(new Usuario
        {
            Correo = correo,
            Nombres = nombres,
            PrimerApellido = primerApellido,
            SegundoApellido = segundoApellido,
            NombreCompleto = nombreCompleto,
            Rol = solicitud.Rol
        });

        return Mapear(nuevo);
    }

    public async Task<UsuarioDto> ActualizarNombreAsync(
        int id,
        ActualizarNombreUsuarioSolicitud solicitud)
    {
        var usuario = await _usuarios.ObtenerAsync(id)
            ?? throw new NoEncontradoException("Usuario no encontrado.");

        var (nombres, primerApellido, segundoApellido, nombreCompleto) =
            ValidarYConstruirNombre(
                solicitud.Nombres,
                solicitud.PrimerApellido,
                solicitud.SegundoApellido);

        usuario.Nombres = nombres;
        usuario.PrimerApellido = primerApellido;
        usuario.SegundoApellido = segundoApellido;
        usuario.NombreCompleto = nombreCompleto;

        await _usuarios.ActualizarAsync(usuario);

        return Mapear(usuario);
    }

    public async Task<UsuarioDto> CambiarRolAsync(
        UsuarioActual quien,
        int id,
        Rol rol)
    {
        if (!Enum.IsDefined(rol))
            throw new ReglaNegocioException("Rol no válido.");

        if (quien.Id == id)
            throw new ReglaNegocioException(
                "No puedes cambiar tu propio rol.");

        var usuario = await _usuarios.ObtenerAsync(id)
            ?? throw new NoEncontradoException("Usuario no encontrado.");

        usuario.Rol = rol;

        await _usuarios.ActualizarAsync(usuario);

        return Mapear(usuario);
    }

    public async Task<UsuarioDto> CambiarActivoAsync(
        UsuarioActual quien,
        int id,
        bool activo)
    {
        if (quien.Id == id && !activo)
            throw new ReglaNegocioException(
                "No puedes desactivar tu propia cuenta.");

        var usuario = await _usuarios.ObtenerAsync(id)
            ?? throw new NoEncontradoException("Usuario no encontrado.");

        usuario.Activo = activo;

        await _usuarios.ActualizarAsync(usuario);

        return Mapear(usuario);
    }

    /// <summary>
    /// Búsqueda de alumnos por nombre o correo
    /// para coaches y personal médico.
    /// </summary>
    public async Task<IReadOnlyList<AlumnoDto>> BuscarAlumnosAsync(
        string? texto)
    {
        var t = (texto ?? string.Empty).Trim().ToLowerInvariant();

        if (t.Length < 3)
            throw new ReglaNegocioException(
                "Escribe al menos 3 caracteres para buscar.");

        var alumnos = await _usuarios.BuscarAsync(
            u => u.Rol == Rol.Alumno && u.Activo);

        return alumnos
            .Where(u =>
                u.Correo.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                u.NombreCompleto.Contains(t, StringComparison.OrdinalIgnoreCase))
            .Take(20)
            .Select(u => new AlumnoDto(
                u.Id,
                u.Correo,
                u.NombreCompleto))
            .ToList();
    }

    private static (
        string Nombres,
        string PrimerApellido,
        string SegundoApellido,
        string NombreCompleto
    ) ValidarYConstruirNombre(
        string? nombresOriginales,
        string? primerApellidoOriginal,
        string? segundoApellidoOriginal)
    {
        var nombres = (nombresOriginales ?? string.Empty).Trim();
        var primerApellido = (primerApellidoOriginal ?? string.Empty).Trim();
        var segundoApellido = (segundoApellidoOriginal ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(nombres))
            throw new ReglaNegocioException("Los nombres son obligatorios.");

        if (string.IsNullOrWhiteSpace(primerApellido))
            throw new ReglaNegocioException("El primer apellido es obligatorio.");

        if (string.IsNullOrWhiteSpace(segundoApellido))
            throw new ReglaNegocioException("El segundo apellido es obligatorio.");

        if (nombres.Length > 120 ||
            primerApellido.Length > 120 ||
            segundoApellido.Length > 120)
        {
            throw new ReglaNegocioException(
                "Cada campo de nombre debe tener máximo 120 caracteres.");
        }

        var nombreCompleto =
            $"{nombres} {primerApellido} {segundoApellido}";

        if (nombreCompleto.Length > 120)
            throw new ReglaNegocioException(
                "El nombre completo no puede superar 120 caracteres.");

        return (
            nombres,
            primerApellido,
            segundoApellido,
            nombreCompleto
        );
    }

    private static UsuarioDto Mapear(Usuario u) =>
        new(
            u.Id,
            u.Correo,
            u.NombreCompleto,
            u.Nombres,
            u.PrimerApellido,
            u.SegundoApellido,
            u.Rol.ToString(),
            u.Activo
        );
}
