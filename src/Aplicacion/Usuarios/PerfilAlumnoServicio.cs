
using System.Text.RegularExpressions;
using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Dominio.Comun;
using ServiciosEstudiantiles.Dominio.Usuarios;

namespace ServiciosEstudiantiles.Aplicacion.Usuarios;

public record PerfilAlumnoDto(
    bool Completo,
    string NombreCompleto,
    string? Nombres,
    string? PrimerApellido,
    string? SegundoApellido,
    string? Boleta
);

public record CompletarPerfilAlumnoSolicitud(
    string? Nombres,
    string? PrimerApellido,
    string? SegundoApellido,
    string? Boleta
);

public class PerfilAlumnoServicio
{
    private readonly IUsuarioRepositorio _usuarios;

    public PerfilAlumnoServicio(IUsuarioRepositorio usuarios)
    {
        _usuarios = usuarios;
    }

    public async Task<PerfilAlumnoDto> ObtenerAsync(UsuarioActual actual)
    {
        var alumno = await ObtenerAlumnoActualAsync(actual);
        return Mapear(alumno);
    }

    public async Task<PerfilAlumnoDto> CompletarAsync(
        UsuarioActual actual,
        CompletarPerfilAlumnoSolicitud solicitud)
    {
        var alumno = await ObtenerAlumnoActualAsync(actual);

        var boletaActual = alumno.Boleta?.Trim() ?? "";

        if (TieneNombreCompleto(alumno) &&
            !string.IsNullOrWhiteSpace(boletaActual))
        {
            throw new ReglaNegocioException(
                "Tu perfil ya está completo.");
        }

        // Los datos existentes se conservan.
        // Solo se toman de la solicitud los campos que faltan.
        var nombres = ResolverCampoNombre(
            alumno.Nombres,
            solicitud.Nombres,
            "Los nombres");

        var primerApellido = ResolverCampoNombre(
            alumno.PrimerApellido,
            solicitud.PrimerApellido,
            "El primer apellido");

        var segundoApellido = ResolverCampoNombre(
            alumno.SegundoApellido,
            solicitud.SegundoApellido,
            "El segundo apellido");

        var nombreCompleto =
            $"{nombres} {primerApellido} {segundoApellido}";

        if (nombreCompleto.Length > 120)
        {
            throw new ReglaNegocioException(
                "El nombre completo no puede superar los 120 caracteres.");
        }

        alumno.Nombres = nombres;
        alumno.PrimerApellido = primerApellido;
        alumno.SegundoApellido = segundoApellido;
        alumno.NombreCompleto = nombreCompleto;

        // La boleta existente tampoco puede modificarse.
        if (string.IsNullOrWhiteSpace(boletaActual))
        {
            var boletaNueva = (solicitud.Boleta ?? "").Trim();

            if (!Regex.IsMatch(boletaNueva, @"^[0-9]{10}$"))
            {
                throw new ReglaNegocioException(
                    "La boleta debe contener exactamente 10 números.");
            }

            var usuarios = await _usuarios.ListarAsync();

            var duplicada = usuarios.Any(u =>
                u.Id != alumno.Id &&
                string.Equals(
                    u.Boleta?.Trim(),
                    boletaNueva,
                    StringComparison.Ordinal));

            if (duplicada)
            {
                throw new ReglaNegocioException(
                    "Esta boleta ya está registrada en otra cuenta.");
            }

            alumno.Boleta = boletaNueva;
        }

        await _usuarios.ActualizarAsync(alumno);

        return Mapear(alumno);
    }

    private async Task<Usuario> ObtenerAlumnoActualAsync(
        UsuarioActual actual)
    {
        if (actual.Rol != Rol.Alumno)
        {
            throw new AccesoDenegadoException(
                "Esta operación solo está disponible para alumnos.");
        }

        var alumno = await _usuarios.ObtenerAsync(actual.Id);

        if (alumno is null || alumno.Rol != Rol.Alumno)
        {
            throw new NoEncontradoException("Alumno no encontrado.");
        }

        if (!alumno.Activo)
        {
            throw new AccesoDenegadoException(
                "Tu cuenta está desactivada.");
        }

        return alumno;
    }

    private static string ResolverCampoNombre(
        string? valorActual,
        string? valorSolicitado,
        string campo)
    {
        var existente = valorActual?.Trim() ?? "";

        if (!string.IsNullOrWhiteSpace(existente))
        {
            return existente;
        }

        var nuevo = valorSolicitado?.Trim() ?? "";

        ValidarCampoNombre(nuevo, campo);

        return nuevo;
    }

    private static void ValidarCampoNombre(
        string valor,
        string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ReglaNegocioException(
                $"{campo} son obligatorios.");
        }

        if (valor.Length > 120)
        {
            throw new ReglaNegocioException(
                "Cada campo de nombre debe tener máximo 120 caracteres.");
        }
    }

    private static bool TieneNombreCompleto(Usuario alumno)
    {
        return
            !string.IsNullOrWhiteSpace(alumno.Nombres) &&
            !string.IsNullOrWhiteSpace(alumno.PrimerApellido) &&
            !string.IsNullOrWhiteSpace(alumno.SegundoApellido) &&
            !string.IsNullOrWhiteSpace(alumno.NombreCompleto);
    }

    private static PerfilAlumnoDto Mapear(Usuario alumno)
    {
        var nombre = alumno.NombreCompleto?.Trim() ?? "";
        var boleta = alumno.Boleta?.Trim();

        if (string.IsNullOrWhiteSpace(boleta))
        {
            boleta = null;
        }

        var nombres = alumno.Nombres?.Trim();
        var primerApellido = alumno.PrimerApellido?.Trim();
        var segundoApellido = alumno.SegundoApellido?.Trim();

        var completo =
            !string.IsNullOrWhiteSpace(nombres) &&
            !string.IsNullOrWhiteSpace(primerApellido) &&
            !string.IsNullOrWhiteSpace(segundoApellido) &&
            !string.IsNullOrWhiteSpace(nombre) &&
            !string.IsNullOrWhiteSpace(boleta);

        return new PerfilAlumnoDto(
            completo,
            nombre,
            nombres,
            primerApellido,
            segundoApellido,
            boleta);
    }
}
