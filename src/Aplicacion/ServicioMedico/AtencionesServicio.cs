using ServiciosEstudiantiles.Aplicacion.Auditoria;
using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Aplicacion.Usuarios;
using ServiciosEstudiantiles.Dominio.ServicioMedico;

namespace ServiciosEstudiantiles.Aplicacion.ServicioMedico;

public record RegistrarPrimerosAuxiliosSolicitud(
    string Lugar,
    string Motivo,
    string AtencionBrindada,
    int? AlumnoId
);

public record PrimerosAuxiliosDto(
    int Id,
    DateTimeOffset Fecha,
    string Lugar,
    string Motivo,
    string AtencionBrindada,
    int? AlumnoId,
    string Medico
);

public record RegistrarUrgenciaSolicitud(
    NivelTriage Triage,
    string DiagnosticoPreliminar,
    string? Derivacion,
    int? AlumnoId
);

public record UrgenciaDto(
    int Id,
    DateTimeOffset Fecha,
    string Triage,
    string DiagnosticoPreliminar,
    string? Derivacion,
    int? AlumnoId,
    string Medico
);

/// Bitácora de primeros auxilios y registro de urgencias con triage.
/// Cada atención conserva el médico responsable que la registró.
public class AtencionesServicio
{
    private readonly IPrimerosAuxiliosRepositorio _primerosAuxilios;
    private readonly IUrgenciaRepositorio _urgencias;
    private readonly IUsuarioRepositorio _usuarios;
    private readonly AuditoriaServicio _auditoria;
    private readonly TimeProvider _reloj;

    public AtencionesServicio(
        IPrimerosAuxiliosRepositorio primerosAuxilios,
        IUrgenciaRepositorio urgencias,
        IUsuarioRepositorio usuarios,
        AuditoriaServicio auditoria,
        TimeProvider reloj)
    {
        _primerosAuxilios = primerosAuxilios;
        _urgencias = urgencias;
        _usuarios = usuarios;
        _auditoria = auditoria;
        _reloj = reloj;
    }

    public async Task<PrimerosAuxiliosDto> RegistrarPrimerosAuxiliosAsync(
        UsuarioActual medico,
        RegistrarPrimerosAuxiliosSolicitud solicitud)
    {
        Exigir(solicitud.Lugar, "El lugar", 100);
        Exigir(solicitud.Motivo, "El motivo", 200);
        Exigir(solicitud.AtencionBrindada, "La atención brindada", 500);

        if (solicitud.AlumnoId.HasValue)
        {
            await _usuarios.ObtenerAlumnoAsync(solicitud.AlumnoId.Value);
        }

        var atencion = await _primerosAuxilios.AgregarAsync(
            new AtencionPrimerosAuxilios
            {
                Fecha = _reloj.GetUtcNow(),
                Lugar = solicitud.Lugar.Trim(),
                Motivo = solicitud.Motivo.Trim(),
                AtencionBrindada = solicitud.AtencionBrindada.Trim(),
                AlumnoId = solicitud.AlumnoId,
                MedicoId = medico.Id
            }
        );

        if (solicitud.AlumnoId.HasValue)
        {
            await _auditoria.RegistrarAsync(
                medico.Id,
                "Registra primeros auxilios",
                $"Alumno {solicitud.AlumnoId}"
            );
        }

        return await MapearAsync(atencion);
    }

    public async Task<IReadOnlyList<PrimerosAuxiliosDto>>
        ListarPrimerosAuxiliosAsync()
    {
        var lista = await _primerosAuxilios.ListarAsync();
        var resultado = new List<PrimerosAuxiliosDto>();

        foreach (var atencion in lista
            .OrderByDescending(a => a.Fecha)
            .Take(100))
        {
            resultado.Add(await MapearAsync(atencion));
        }

        return resultado;
    }

    public async Task<UrgenciaDto> RegistrarUrgenciaAsync(
        UsuarioActual medico,
        RegistrarUrgenciaSolicitud solicitud)
    {
        if (!Enum.IsDefined(solicitud.Triage))
        {
            throw new ReglaNegocioException(
                "Nivel de triage no válido."
            );
        }

        Exigir(
            solicitud.DiagnosticoPreliminar,
            "El diagnóstico preliminar",
            500
        );

        if ((solicitud.Derivacion?.Length ?? 0) > 200)
        {
            throw new ReglaNegocioException(
                "La derivación no puede exceder 200 caracteres."
            );
        }

        if (solicitud.AlumnoId.HasValue)
        {
            await _usuarios.ObtenerAlumnoAsync(solicitud.AlumnoId.Value);
        }

        var urgencia = await _urgencias.AgregarAsync(
            new Urgencia
            {
                Fecha = _reloj.GetUtcNow(),
                AlumnoId = solicitud.AlumnoId,
                MedicoId = medico.Id,
                Triage = solicitud.Triage,
                DiagnosticoPreliminar = solicitud.DiagnosticoPreliminar.Trim(),
                Derivacion = Normalizar(solicitud.Derivacion)
            }
        );

        if (solicitud.AlumnoId.HasValue)
        {
            await _auditoria.RegistrarAsync(
                medico.Id,
                "Registra urgencia",
                $"Alumno {solicitud.AlumnoId}"
            );
        }

        return await MapearAsync(urgencia);
    }

    public async Task<IReadOnlyList<UrgenciaDto>> ListarUrgenciasAsync()
    {
        var lista = await _urgencias.ListarAsync();
        var resultado = new List<UrgenciaDto>();

        foreach (var urgencia in lista
            .OrderByDescending(u => u.Fecha)
            .Take(100))
        {
            resultado.Add(await MapearAsync(urgencia));
        }

        return resultado;
    }

    public async Task<IReadOnlyList<UrgenciaDto>> MisUrgenciasAsync(
        UsuarioActual alumno)
    {
        var lista = await _urgencias.BuscarAsync(
            u => u.AlumnoId == alumno.Id
        );

        var resultado = new List<UrgenciaDto>();

        foreach (var urgencia in lista.OrderByDescending(u => u.Fecha))
        {
            resultado.Add(await MapearAsync(urgencia));
        }

        return resultado;
    }

    private static void Exigir(
        string? texto,
        string campo,
        int maximo)
    {
        if (string.IsNullOrWhiteSpace(texto) ||
            texto.Trim().Length > maximo)
        {
            throw new ReglaNegocioException(
                $"{campo} es obligatorio (máximo {maximo} caracteres)."
            );
        }
    }

    private static string? Normalizar(string? texto)
    {
        return string.IsNullOrWhiteSpace(texto)
            ? null
            : texto.Trim();
    }

    private async Task<PrimerosAuxiliosDto> MapearAsync(
        AtencionPrimerosAuxilios atencion)
    {
        var medico = await _usuarios.ObtenerAsync(atencion.MedicoId);

        return new PrimerosAuxiliosDto(
            atencion.Id,
            atencion.Fecha,
            atencion.Lugar,
            atencion.Motivo,
            atencion.AtencionBrindada,
            atencion.AlumnoId,
            medico?.NombreCompleto ?? "Personal médico"
        );
    }

    private async Task<UrgenciaDto> MapearAsync(Urgencia urgencia)
    {
        var medico = await _usuarios.ObtenerAsync(urgencia.MedicoId);

        return new UrgenciaDto(
            urgencia.Id,
            urgencia.Fecha,
            urgencia.Triage.ToString(),
            urgencia.DiagnosticoPreliminar,
            urgencia.Derivacion,
            urgencia.AlumnoId,
            medico?.NombreCompleto ?? "Personal médico"
        );
    }
}
