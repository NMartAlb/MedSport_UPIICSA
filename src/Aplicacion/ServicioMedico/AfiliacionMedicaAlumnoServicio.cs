using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Dominio.Comun;
using ServiciosEstudiantiles.Dominio.ServicioMedico;

namespace ServiciosEstudiantiles.Aplicacion.ServicioMedico;

public record MiAfiliacionMedicaDto(
    bool Completo,
    string Institucion,
    string? NssEnmascarado,
    bool TieneNss,
    string? Umf,
    string? ContactoEmergenciaNombre,
    string? ContactoEmergenciaParentesco,
    string? ContactoEmergenciaTelefono,
    DateTimeOffset? FechaActualizacion
);

public record AfiliacionMedicaPersonalDto(
    int AlumnoId,
    string Institucion,
    string? Nss,
    string? Umf,
    string? ContactoEmergenciaNombre,
    string? ContactoEmergenciaParentesco,
    string? ContactoEmergenciaTelefono,
    DateTimeOffset? FechaActualizacion
);

public record GuardarMiAfiliacionMedicaSolicitud(
    string? Institucion,
    string? Nss,
    string? Umf,
    string? ContactoEmergenciaNombre,
    string? ContactoEmergenciaParentesco,
    string? ContactoEmergenciaTelefono
);

public class AfiliacionMedicaAlumnoServicio
{
    private readonly IAfiliacionMedicaAlumnoRepositorio _afiliaciones;
    private readonly IUsuarioRepositorio _usuarios;
    private readonly IProtectorDatoSensible _protector;
    private readonly ITransaccionAplicacion _transaccion;
    private readonly TimeProvider _reloj;

    public AfiliacionMedicaAlumnoServicio(
        IAfiliacionMedicaAlumnoRepositorio afiliaciones,
        IUsuarioRepositorio usuarios,
        IProtectorDatoSensible protector,
        ITransaccionAplicacion transaccion,
        TimeProvider reloj)
    {
        _afiliaciones = afiliaciones;
        _usuarios = usuarios;
        _protector = protector;
        _transaccion = transaccion;
        _reloj = reloj;
    }

    public async Task<MiAfiliacionMedicaDto> MiAfiliacionAsync(
        UsuarioActual quien)
    {
        ValidarRolAlumno(quien);

        await ValidarAlumnoAsync(quien.Id, exigirActivo: true);

        var afiliacion = await BuscarPorAlumnoAsync(quien.Id);

        return MapearParaAlumno(afiliacion);
    }

    public async Task<MiAfiliacionMedicaDto> GuardarMiAfiliacionAsync(
        UsuarioActual quien,
        GuardarMiAfiliacionMedicaSolicitud solicitud)
    {
        ValidarRolAlumno(quien);

        await ValidarAlumnoAsync(quien.Id, exigirActivo: true);

        ValidarSolicitud(solicitud);

        return await _transaccion.EjecutarAsync(async () =>
        {
            var afiliacion = await BuscarPorAlumnoAsync(quien.Id);

            if (afiliacion is null)
            {
                afiliacion = new AfiliacionMedicaAlumno
                {
                    AlumnoId = quien.Id
                };
            }

            afiliacion.Institucion = solicitud.Institucion!.Trim();

            // null significa conservar el NSS anterior.
            // Una cadena vacía significa eliminarlo.
            if (solicitud.Nss is not null)
            {
                var nss = solicitud.Nss.Trim();

                afiliacion.NssCifrado =
                    string.IsNullOrWhiteSpace(nss)
                        ? null
                        : _protector.Cifrar(nss);
            }

            afiliacion.Umf = Limpiar(solicitud.Umf);

            afiliacion.ContactoEmergenciaNombre =
                Limpiar(solicitud.ContactoEmergenciaNombre);

            afiliacion.ContactoEmergenciaParentesco =
                Limpiar(solicitud.ContactoEmergenciaParentesco);

            afiliacion.ContactoEmergenciaTelefono =
                Limpiar(solicitud.ContactoEmergenciaTelefono);

            afiliacion.FechaActualizacion = _reloj.GetUtcNow();

            if (afiliacion.Id == 0)
            {
                await _afiliaciones.AgregarAsync(afiliacion);
            }
            else
            {
                await _afiliaciones.ActualizarAsync(afiliacion);
            }

            return MapearParaAlumno(afiliacion);
        });
    }

    public async Task<AfiliacionMedicaPersonalDto> ObtenerParaPersonalMedicoAsync(
        UsuarioActual quien,
        int alumnoId)
    {
        ValidarRolPersonalMedico(quien);

        if (alumnoId <= 0)
        {
            throw new ReglaNegocioException(
                "El identificador del alumno no es válido.");
        }

        await ValidarAlumnoAsync(alumnoId, exigirActivo: false);

        var afiliacion = await BuscarPorAlumnoAsync(alumnoId);

        if (afiliacion is null)
        {
            throw new NoEncontradoException(
                "El alumno todavía no ha registrado sus datos de afiliación médica.");
        }

        string? nss = null;

        if (!string.IsNullOrWhiteSpace(afiliacion.NssCifrado))
        {
            nss = _protector.Descifrar(afiliacion.NssCifrado);
        }

        return new AfiliacionMedicaPersonalDto(
            afiliacion.AlumnoId,
            afiliacion.Institucion,
            nss,
            afiliacion.Umf,
            afiliacion.ContactoEmergenciaNombre,
            afiliacion.ContactoEmergenciaParentesco,
            afiliacion.ContactoEmergenciaTelefono,
            afiliacion.FechaActualizacion
        );
    }

    private async Task<AfiliacionMedicaAlumno?> BuscarPorAlumnoAsync(
        int alumnoId)
    {
        var resultados = await _afiliaciones.BuscarAsync(
            a => a.AlumnoId == alumnoId);

        return resultados.FirstOrDefault();
    }

    private async Task ValidarAlumnoAsync(
        int alumnoId,
        bool exigirActivo)
    {
        var alumno = await _usuarios.ObtenerAsync(alumnoId);

        if (alumno is null || alumno.Rol != Rol.Alumno)
        {
            throw new NoEncontradoException(
                "No se encontró el alumno solicitado.");
        }

        if (exigirActivo && !alumno.Activo)
        {
            throw new AccesoDenegadoException(
                "La cuenta del alumno está inactiva.");
        }
    }

    private static void ValidarSolicitud(
        GuardarMiAfiliacionMedicaSolicitud solicitud)
    {
        if (solicitud is null)
        {
            throw new ReglaNegocioException(
                "Debes proporcionar los datos de afiliación.");
        }

        if (string.IsNullOrWhiteSpace(solicitud.Institucion))
        {
            throw new ReglaNegocioException(
                "Debes indicar tu institución de afiliación.");
        }

        if (solicitud.Institucion.Trim().Length > 100)
        {
            throw new ReglaNegocioException(
                "El nombre de la institución no puede superar 100 caracteres.");
        }

        if (solicitud.Nss is not null)
        {
            var nss = solicitud.Nss.Trim();

            if (nss.Length > 40)
            {
                throw new ReglaNegocioException(
                    "El número de afiliación no puede superar 40 caracteres.");
            }

            if (!string.IsNullOrWhiteSpace(nss))
            {
                if (EsImss(solicitud.Institucion))
                {
                    if (nss.Length != 11 ||
                        !nss.All(char.IsDigit))
                    {
                        throw new ReglaNegocioException(
                            "Para IMSS, el NSS debe contener exactamente 11 dígitos.");
                    }
                }
                else if (!nss.All(c =>
                    char.IsLetterOrDigit(c) ||
                    c == '-' ||
                    c == ' '))
                {
                    throw new ReglaNegocioException(
                        "El número de afiliación contiene caracteres no válidos.");
                }
            }
        }

        ValidarLongitud(
            solicitud.Umf,
            100,
            "La UMF no puede superar 100 caracteres.");

        ValidarLongitud(
            solicitud.ContactoEmergenciaNombre,
            160,
            "El nombre del contacto no puede superar 160 caracteres.");

        ValidarLongitud(
            solicitud.ContactoEmergenciaParentesco,
            60,
            "El parentesco no puede superar 60 caracteres.");

        ValidarLongitud(
            solicitud.ContactoEmergenciaTelefono,
            20,
            "El teléfono no puede superar 20 caracteres.");

        if (!string.IsNullOrWhiteSpace(
            solicitud.ContactoEmergenciaTelefono))
        {
            var digitos = new string(
                solicitud.ContactoEmergenciaTelefono
                    .Where(char.IsDigit)
                    .ToArray());

            if (digitos.Length < 10 || digitos.Length > 15)
            {
                throw new ReglaNegocioException(
                    "El teléfono del contacto de emergencia debe contener entre 10 y 15 dígitos.");
            }
        }
    }

    private static void ValidarLongitud(
        string? valor,
        int maximo,
        string mensaje)
    {
        if (valor?.Trim().Length > maximo)
        {
            throw new ReglaNegocioException(mensaje);
        }
    }

    private static bool EsImss(string institucion)
    {
        return string.Equals(
            institucion.Trim(),
            "IMSS",
            StringComparison.OrdinalIgnoreCase);
    }

    private static string? Limpiar(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor)
            ? null
            : valor.Trim();
    }

    private static bool EstaCompleta(
        AfiliacionMedicaAlumno? afiliacion)
    {
        if (afiliacion is null ||
            string.IsNullOrWhiteSpace(afiliacion.Institucion) ||
            string.IsNullOrWhiteSpace(
                afiliacion.ContactoEmergenciaNombre) ||
            string.IsNullOrWhiteSpace(
                afiliacion.ContactoEmergenciaParentesco) ||
            string.IsNullOrWhiteSpace(
                afiliacion.ContactoEmergenciaTelefono))
        {
            return false;
        }

        if (EsImss(afiliacion.Institucion) &&
            string.IsNullOrWhiteSpace(afiliacion.NssCifrado))
        {
            return false;
        }

        return true;
    }

    private MiAfiliacionMedicaDto MapearParaAlumno(
        AfiliacionMedicaAlumno? afiliacion)
    {
        string? nssEnmascarado = null;
        bool tieneNss = !string.IsNullOrWhiteSpace(
            afiliacion?.NssCifrado);

        if (tieneNss)
        {
            var nss = _protector.Descifrar(
                afiliacion!.NssCifrado!);

            nssEnmascarado = EnmascararNss(nss);
        }

        return new MiAfiliacionMedicaDto(
            EstaCompleta(afiliacion),
            afiliacion?.Institucion ?? string.Empty,
            nssEnmascarado,
            tieneNss,
            afiliacion?.Umf,
            afiliacion?.ContactoEmergenciaNombre,
            afiliacion?.ContactoEmergenciaParentesco,
            afiliacion?.ContactoEmergenciaTelefono,
            afiliacion?.FechaActualizacion
        );
    }

    private static string EnmascararNss(string nss)
    {
        if (nss.Length <= 4)
        {
            return new string('*', nss.Length);
        }

        return new string('*', nss.Length - 4) +
            nss[^4..];
    }

    private static void ValidarRolAlumno(UsuarioActual quien)
    {
        if (quien.Rol != Rol.Alumno)
        {
            throw new AccesoDenegadoException(
                "Solo los alumnos pueden administrar sus datos de afiliación.");
        }
    }

    private static void ValidarRolPersonalMedico(
        UsuarioActual quien)
    {
        if (quien.Rol != Rol.PersonalMedico)
        {
            throw new AccesoDenegadoException(
                "No tienes permiso para consultar estos datos médicos.");
        }
    }
}
