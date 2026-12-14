using ServiciosEstudiantiles.Aplicacion.Auditoria;
using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Aplicacion.Notificaciones;
using ServiciosEstudiantiles.Aplicacion.Usuarios;
using ServiciosEstudiantiles.Dominio.ServicioMedico;

namespace ServiciosEstudiantiles.Aplicacion.ServicioMedico;

public record CargarValoracionSolicitud(
    int AlumnoId,
    decimal? PesoKg,
    decimal? EstaturaCm,
    string? PresionArterial,
    int? FrecuenciaCardiaca,
    decimal? TemperaturaC,
    string Resultado,
    string? Observaciones
);

public record EditarValoracionSolicitud(
    decimal? PesoKg,
    decimal? EstaturaCm,
    string? PresionArterial,
    int? FrecuenciaCardiaca,
    decimal? TemperaturaC,
    string Resultado,
    string? Observaciones
);

public record ValoracionDto(
    int Id,
    int AlumnoId,
    DateTimeOffset Fecha,
    decimal? PesoKg,
    decimal? EstaturaCm,
    string? PresionArterial,
    int? FrecuenciaCardiaca,
    decimal? TemperaturaC,
    decimal? Imc,
    string Resultado,
    string? Observaciones,
    string Medico,
    bool PuedeEditar
);

/// Valoración médica: el personal médico registra y edita sus propias valoraciones.
/// El historial es compartido entre personal médico autorizado y el alumno consulta
/// sus propios reportes.
public class ValoracionServicio
{
    private readonly IValoracionRepositorio _valoraciones;
    private readonly IUsuarioRepositorio _usuarios;
    private readonly NotificacionServicio _notificaciones;
    private readonly AuditoriaServicio _auditoria;
    private readonly TimeProvider _reloj;

    public ValoracionServicio(
        IValoracionRepositorio valoraciones,
        IUsuarioRepositorio usuarios,
        NotificacionServicio notificaciones,
        AuditoriaServicio auditoria,
        TimeProvider reloj)
    {
        _valoraciones = valoraciones;
        _usuarios = usuarios;
        _notificaciones = notificaciones;
        _auditoria = auditoria;
        _reloj = reloj;
    }

    public async Task<ValoracionDto> CargarAsync(
        UsuarioActual medico,
        CargarValoracionSolicitud solicitud)
    {
        var alumno = await _usuarios.ObtenerAlumnoAsync(solicitud.AlumnoId);

        ValidarDatos(
            solicitud.PesoKg,
            solicitud.EstaturaCm,
            solicitud.PresionArterial,
            solicitud.FrecuenciaCardiaca,
            solicitud.TemperaturaC,
            solicitud.Resultado,
            solicitud.Observaciones
        );

        var valoracion = await _valoraciones.AgregarAsync(new Valoracion
        {
            AlumnoId = alumno.Id,
            MedicoId = medico.Id,
            Fecha = _reloj.GetUtcNow(),

            PesoKg = solicitud.PesoKg,
            EstaturaCm = solicitud.EstaturaCm,
            PresionArterial = Normalizar(solicitud.PresionArterial),
            FrecuenciaCardiaca = solicitud.FrecuenciaCardiaca,
            TemperaturaC = solicitud.TemperaturaC,
            Imc = CalcularImc(
                solicitud.PesoKg,
                solicitud.EstaturaCm
            ),

            Resultado = solicitud.Resultado.Trim(),
            Observaciones = Normalizar(solicitud.Observaciones)
        });

        await _auditoria.RegistrarAsync(
            medico.Id,
            "Carga valoración médica",
            $"Alumno {alumno.Id}"
        );

        await _notificaciones.NotificarAsync(
            alumno.Id,
            "Ya está disponible tu valoración médica."
        );

        return await MapearAsync(valoracion, medico.Id);
    }

    public async Task<ValoracionDto> EditarAsync(
        UsuarioActual medico,
        int valoracionId,
        EditarValoracionSolicitud solicitud)
    {
        var valoracion = (await _valoraciones.BuscarAsync(
            v => v.Id == valoracionId
        )).FirstOrDefault();

        if (valoracion is null)
        {
            throw new ReglaNegocioException(
                "No se encontró la valoración médica."
            );
        }

        // Un médico solo puede modificar las valoraciones que registró.
        if (valoracion.MedicoId != medico.Id)
        {
            throw new AccesoDenegadoException(
                "Solo el médico que registró esta valoración puede modificarla."
            );
        }

        ValidarDatos(
            solicitud.PesoKg,
            solicitud.EstaturaCm,
            solicitud.PresionArterial,
            solicitud.FrecuenciaCardiaca,
            solicitud.TemperaturaC,
            solicitud.Resultado,
            solicitud.Observaciones
        );

        valoracion.PesoKg = solicitud.PesoKg;
        valoracion.EstaturaCm = solicitud.EstaturaCm;
        valoracion.PresionArterial = Normalizar(solicitud.PresionArterial);
        valoracion.FrecuenciaCardiaca = solicitud.FrecuenciaCardiaca;
        valoracion.TemperaturaC = solicitud.TemperaturaC;

        valoracion.Imc = CalcularImc(
            solicitud.PesoKg,
            solicitud.EstaturaCm
        );

        valoracion.Resultado = solicitud.Resultado.Trim();
        valoracion.Observaciones = Normalizar(solicitud.Observaciones);

        await _valoraciones.ActualizarAsync(valoracion);

        await _auditoria.RegistrarAsync(
            medico.Id,
            "Edita valoración médica",
            $"Valoración {valoracion.Id}, alumno {valoracion.AlumnoId}"
        );

        return await MapearAsync(valoracion, medico.Id);
    }

    public async Task<IReadOnlyList<ValoracionDto>> MisValoracionesAsync(
        UsuarioActual alumno)
    {
        // El alumno consulta sus propias valoraciones, sin permiso de edición.
        return await ListarDeAlumnoAsync(alumno.Id);
    }

    public async Task<IReadOnlyList<ValoracionDto>> PorAlumnoAsync(
        UsuarioActual medico,
        int alumnoId)
    {
        await _usuarios.ObtenerAlumnoAsync(alumnoId);

        await _auditoria.RegistrarAsync(
            medico.Id,
            "Consulta valoraciones",
            $"Alumno {alumnoId}"
        );

        // Historial compartido: se muestran las valoraciones de todos los médicos.
        // PuedeEditar solo será true para las del médico autenticado.
        return await ListarDeAlumnoAsync(alumnoId, medico.Id);
    }

    private async Task<IReadOnlyList<ValoracionDto>> ListarDeAlumnoAsync(
        int alumnoId,
        int? medicoActualId = null)
    {
        var lista = await _valoraciones.BuscarAsync(
            v => v.AlumnoId == alumnoId
        );

        var resultado = new List<ValoracionDto>();

        foreach (var valoracion in lista.OrderByDescending(v => v.Fecha))
        {
            resultado.Add(
                await MapearAsync(valoracion, medicoActualId)
            );
        }

        return resultado;
    }

    private async Task<ValoracionDto> MapearAsync(
        Valoracion valoracion,
        int? medicoActualId = null)
    {
        var medico = await _usuarios.ObtenerAsync(valoracion.MedicoId);

        return new ValoracionDto(
            valoracion.Id,
            valoracion.AlumnoId,
            valoracion.Fecha,
            valoracion.PesoKg,
            valoracion.EstaturaCm,
            valoracion.PresionArterial,
            valoracion.FrecuenciaCardiaca,
            valoracion.TemperaturaC,
            valoracion.Imc,
            valoracion.Resultado,
            valoracion.Observaciones,
            medico?.NombreCompleto ?? "Personal médico",
            medicoActualId.HasValue &&
                valoracion.MedicoId == medicoActualId.Value
        );
    }

    private static decimal? CalcularImc(
        decimal? pesoKg,
        decimal? estaturaCm)
    {
        if (!pesoKg.HasValue || !estaturaCm.HasValue)
            return null;

        if (pesoKg.Value <= 0 || estaturaCm.Value <= 0)
            return null;

        var estaturaMetros = estaturaCm.Value / 100m;

        return Math.Round(
            pesoKg.Value / (estaturaMetros * estaturaMetros),
            2
        );
    }

    private static void ValidarDatos(
        decimal? pesoKg,
        decimal? estaturaCm,
        string? presionArterial,
        int? frecuenciaCardiaca,
        decimal? temperaturaC,
        string? resultado,
        string? observaciones)
    {
        if (pesoKg.HasValue &&
            (pesoKg.Value <= 0 || pesoKg.Value > 999))
        {
            throw new ReglaNegocioException(
                "El peso debe ser mayor que 0 y no exceder 999 kg."
            );
        }

        if (estaturaCm.HasValue &&
            (estaturaCm.Value <= 0 || estaturaCm.Value > 300))
        {
            throw new ReglaNegocioException(
                "La estatura debe ser mayor que 0 y no exceder 300 cm."
            );
        }

        if (presionArterial?.Length > 20)
        {
            throw new ReglaNegocioException(
                "La presión arterial no puede exceder 20 caracteres."
            );
        }

        if (frecuenciaCardiaca.HasValue &&
            (frecuenciaCardiaca.Value <= 0 ||
             frecuenciaCardiaca.Value > 500))
        {
            throw new ReglaNegocioException(
                "La frecuencia cardiaca debe estar entre 1 y 500."
            );
        }

        if (temperaturaC.HasValue &&
            (temperaturaC.Value <= 0 || temperaturaC.Value > 100))
        {
            throw new ReglaNegocioException(
                "La temperatura debe ser mayor que 0 y no exceder 100 °C."
            );
        }

        if (string.IsNullOrWhiteSpace(resultado) ||
            resultado.Trim().Length > 500)
        {
            throw new ReglaNegocioException(
                "El resultado es obligatorio (máximo 500 caracteres)."
            );
        }

        if ((observaciones?.Length ?? 0) > 1000)
        {
            throw new ReglaNegocioException(
                "Las observaciones no pueden exceder 1000 caracteres."
            );
        }
    }

    private static string? Normalizar(string? texto)
    {
        return string.IsNullOrWhiteSpace(texto)
            ? null
            : texto.Trim();
    }
}
