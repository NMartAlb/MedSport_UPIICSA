using ServiciosEstudiantiles.Aplicacion.Auditoria;
using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Aplicacion.Usuarios;
using ServiciosEstudiantiles.Dominio.ServicioMedico;

namespace ServiciosEstudiantiles.Aplicacion.ServicioMedico;

public record EntregaInsumoDto(string Descripcion, int Cantidad);

public record ConsultaDto(
    int Id,
    DateTimeOffset Fecha,
    string Motivo,
    string? Diagnostico,
    bool EsLesionDeportiva,
    bool GeneraAusencia,
    IReadOnlyList<EntregaInsumoDto> Entregas,
    string Medico
);

public record ExpedienteDto(
    int AlumnoId,
    string AlumnoNombre,
    string? TipoSangre,
    string? AntecedentesAlergicos,
    string? AntecedentesCronicos,
    string? AntecedentesPatologicos,
    IReadOnlyList<ConsultaDto> Consultas
);

public record GuardarExpedienteSolicitud(
    string? TipoSangre,
    string? AntecedentesAlergicos,
    string? AntecedentesCronicos,
    string? AntecedentesPatologicos
);

public record RegistrarConsultaSolicitud(
    string Motivo,
    string? Diagnostico,
    bool EsLesionDeportiva,
    bool GeneraAusencia,
    List<EntregaInsumoDto>? Entregas
);

/// Expediente clínico electrónico (RF16) y consultas con entrega de insumos (RF19).
/// El historial es compartido entre el personal médico autorizado y cada consulta
/// conserva la identidad del médico que la registró.
public class ExpedienteServicio
{
    private static readonly string[] TiposSangre =
    {
        "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"
    };

    private readonly IExpedienteRepositorio _expedientes;
    private readonly IConsultaRepositorio _consultas;
    private readonly IUsuarioRepositorio _usuarios;
    private readonly AuditoriaServicio _auditoria;
    private readonly TimeProvider _reloj;

    public ExpedienteServicio(
        IExpedienteRepositorio expedientes,
        IConsultaRepositorio consultas,
        IUsuarioRepositorio usuarios,
        AuditoriaServicio auditoria,
        TimeProvider reloj)
    {
        _expedientes = expedientes;
        _consultas = consultas;
        _usuarios = usuarios;
        _auditoria = auditoria;
        _reloj = reloj;
    }

    public async Task<ExpedienteDto> ObtenerAsync(
        UsuarioActual medico,
        int alumnoId)
    {
        var alumno = await _usuarios.ObtenerAlumnoAsync(alumnoId);

        await _auditoria.RegistrarAsync(
            medico.Id,
            "Consulta expediente",
            $"Alumno {alumnoId}"
        );

        return await ConstruirAsync(alumno.Id, alumno.NombreCompleto);
    }

    public async Task<ExpedienteDto> GuardarAsync(
        UsuarioActual medico,
        int alumnoId,
        GuardarExpedienteSolicitud solicitud)
    {
        var alumno = await _usuarios.ObtenerAlumnoAsync(alumnoId);

        var sangre = string.IsNullOrWhiteSpace(solicitud.TipoSangre)
            ? null
            : solicitud.TipoSangre.Trim().ToUpperInvariant();

        if (sangre is not null && !TiposSangre.Contains(sangre))
        {
            throw new ReglaNegocioException(
                "Tipo de sangre no válido (A+, A-, B+, B-, AB+, AB-, O+, O-)."
            );
        }

        foreach (var texto in new[]
        {
            solicitud.AntecedentesAlergicos,
            solicitud.AntecedentesCronicos,
            solicitud.AntecedentesPatologicos
        })
        {
            if ((texto?.Length ?? 0) > 1000)
            {
                throw new ReglaNegocioException(
                    "Cada antecedente admite máximo 1000 caracteres."
                );
            }
        }

        var expediente = (await _expedientes.BuscarAsync(
            e => e.AlumnoId == alumnoId
        )).FirstOrDefault();

        var esNuevo = expediente is null;
        expediente ??= new ExpedienteClinico { AlumnoId = alumnoId };

        expediente.TipoSangre = sangre;
        expediente.AntecedentesAlergicos = Normalizar(solicitud.AntecedentesAlergicos);
        expediente.AntecedentesCronicos = Normalizar(solicitud.AntecedentesCronicos);
        expediente.AntecedentesPatologicos = Normalizar(solicitud.AntecedentesPatologicos);

        if (esNuevo)
        {
            await _expedientes.AgregarAsync(expediente);
        }
        else
        {
            await _expedientes.ActualizarAsync(expediente);
        }

        await _auditoria.RegistrarAsync(
            medico.Id,
            "Modifica expediente",
            $"Alumno {alumnoId}"
        );

        return await ConstruirAsync(alumno.Id, alumno.NombreCompleto);
    }

    public async Task<ConsultaDto> RegistrarConsultaAsync(
        UsuarioActual medico,
        int alumnoId,
        RegistrarConsultaSolicitud solicitud)
    {
        await _usuarios.ObtenerAlumnoAsync(alumnoId);

        if (string.IsNullOrWhiteSpace(solicitud.Motivo) ||
            solicitud.Motivo.Trim().Length > 200)
        {
            throw new ReglaNegocioException(
                "El motivo de la consulta es obligatorio (máximo 200 caracteres)."
            );
        }

        if ((solicitud.Diagnostico?.Length ?? 0) > 1000)
        {
            throw new ReglaNegocioException(
                "El diagnóstico no puede exceder 1000 caracteres."
            );
        }

        var entregas = (solicitud.Entregas ?? new List<EntregaInsumoDto>())
            .ToList();

        if (entregas.Count > 20)
        {
            throw new ReglaNegocioException(
                "Máximo 20 entregas por consulta."
            );
        }

        if (entregas.Any(e =>
            string.IsNullOrWhiteSpace(e.Descripcion) ||
            e.Descripcion.Length > 100 ||
            e.Cantidad is < 1 or > 1000))
        {
            throw new ReglaNegocioException(
                "Cada entrega necesita descripción y una cantidad entre 1 y 1000."
            );
        }

        var consulta = await _consultas.AgregarAsync(new Consulta
        {
            AlumnoId = alumnoId,
            MedicoId = medico.Id,
            Fecha = _reloj.GetUtcNow(),
            Motivo = solicitud.Motivo.Trim(),
            Diagnostico = Normalizar(solicitud.Diagnostico),
            EsLesionDeportiva = solicitud.EsLesionDeportiva,
            GeneraAusencia = solicitud.GeneraAusencia,
            Entregas = entregas.Select(e => new EntregaInsumo
            {
                Descripcion = e.Descripcion.Trim(),
                Cantidad = e.Cantidad
            }).ToList()
        });

        await _auditoria.RegistrarAsync(
            medico.Id,
            "Registra consulta",
            $"Alumno {alumnoId}"
        );

        return await MapearAsync(consulta);
    }

    private async Task<ExpedienteDto> ConstruirAsync(
        int alumnoId,
        string nombre)
    {
        var expediente = (await _expedientes.BuscarAsync(
            e => e.AlumnoId == alumnoId
        )).FirstOrDefault();

        var consultas = await _consultas.BuscarAsync(
            c => c.AlumnoId == alumnoId
        );

        var consultasDto = new List<ConsultaDto>();

        foreach (var consulta in consultas.OrderByDescending(c => c.Fecha))
        {
            consultasDto.Add(await MapearAsync(consulta));
        }

        return new ExpedienteDto(
            alumnoId,
            nombre,
            expediente?.TipoSangre,
            expediente?.AntecedentesAlergicos,
            expediente?.AntecedentesCronicos,
            expediente?.AntecedentesPatologicos,
            consultasDto
        );
    }

    private async Task<ConsultaDto> MapearAsync(Consulta consulta)
    {
        var medico = await _usuarios.ObtenerAsync(consulta.MedicoId);

        return new ConsultaDto(
            consulta.Id,
            consulta.Fecha,
            consulta.Motivo,
            consulta.Diagnostico,
            consulta.EsLesionDeportiva,
            consulta.GeneraAusencia,
            consulta.Entregas.Select(e =>
                new EntregaInsumoDto(e.Descripcion, e.Cantidad)
            ).ToList(),
            medico?.NombreCompleto ?? "Personal médico"
        );
    }

    private static string? Normalizar(string? texto)
    {
        return string.IsNullOrWhiteSpace(texto)
            ? null
            : texto.Trim();
    }
}
