
using System.Text.RegularExpressions;
using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Dominio.Auditoria;
using ServiciosEstudiantiles.Dominio.Comun;

namespace ServiciosEstudiantiles.Aplicacion.Auditoria;

public interface IRegistroAccesoRepositorio : IRepositorio<RegistroAcceso> { }

public record RegistroAccesoDto(
    int Id,
    DateTimeOffset Fecha,
    string Usuario,
    string Accion,
    string Recurso
);

/// <summary>
/// Bitácora de accesos y modificaciones a información sensible (RNF8).
/// </summary>
public class AuditoriaServicio
{
    private readonly IRegistroAccesoRepositorio _registros;
    private readonly IUsuarioRepositorio _usuarios;
    private readonly TimeProvider _reloj;

    public AuditoriaServicio(
        IRegistroAccesoRepositorio registros,
        IUsuarioRepositorio usuarios,
        TimeProvider reloj)
    {
        _registros = registros;
        _usuarios = usuarios;
        _reloj = reloj;
    }

    public async Task RegistrarAsync(
        int usuarioId,
        string accion,
        string recurso)
    {
        await _registros.AgregarAsync(new RegistroAcceso
        {
            UsuarioId = usuarioId,
            Accion = accion,
            Recurso = recurso,
            Fecha = _reloj.GetUtcNow()
        });
    }

    public async Task<IReadOnlyList<RegistroAccesoDto>> ListarAsync(
        int maximo = 200)
    {
        var registros = (await _registros.ListarAsync())
            .OrderByDescending(r => r.Fecha)
            .Take(maximo)
            .ToList();

        var usuarios = (await _usuarios.ListarAsync())
            .ToDictionary(u => u.Id);

        return registros
            .Select(r =>
            {
                var usuario = usuarios.TryGetValue(
                    r.UsuarioId,
                    out var encontrado)
                    ? encontrado.Correo
                    : $"Usuario {r.UsuarioId}";

                var recurso = MostrarBoletaEnRecurso(
                    r.Recurso,
                    usuarios
                );

                return new RegistroAccesoDto(
                    r.Id,
                    r.Fecha,
                    usuario,
                    r.Accion,
                    recurso
                );
            })
            .ToList();
    }

    private static string MostrarBoletaEnRecurso(
        string recurso,
        IReadOnlyDictionary<int, ServiciosEstudiantiles.Dominio.Usuarios.Usuario> usuarios)
    {
        if (string.IsNullOrWhiteSpace(recurso))
            return recurso;

        return Regex.Replace(
            recurso,
            @"\bAlumno\s+(\d+)\b",
            coincidencia =>
            {
                if (!int.TryParse(
                    coincidencia.Groups[1].Value,
                    out var alumnoId))
                    return coincidencia.Value;

                if (!usuarios.TryGetValue(alumnoId, out var alumno))
                    return coincidencia.Value;

                if (alumno.Rol != Rol.Alumno ||
                    string.IsNullOrWhiteSpace(alumno.Boleta))
                    return coincidencia.Value;

                return $"Alumno {alumno.Boleta}";
            },
            RegexOptions.IgnoreCase
        );
    }
}
