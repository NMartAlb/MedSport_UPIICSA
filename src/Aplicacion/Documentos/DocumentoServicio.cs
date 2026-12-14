using ServiciosEstudiantiles.Aplicacion.Actividades;
using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Aplicacion.Inscripciones;
using ServiciosEstudiantiles.Aplicacion.Notificaciones;
using ServiciosEstudiantiles.Aplicacion.ServicioMedico;
using ServiciosEstudiantiles.Dominio.Comun;
using ServiciosEstudiantiles.Dominio.Documentos;

namespace ServiciosEstudiantiles.Aplicacion.Documentos;

public record TipoDocumentoDto(
    int Id,
    string Nombre,
    string Descripcion,
    string Contexto);

public record CargarDocumentoSolicitud(
    ContextoTramite Contexto,
    int ReferenciaId,
    int TipoDocumentoId,
    string NombreOriginal,
    Stream Contenido);

public record DocumentoCargadoDto(int Id, string Estado);

public record DocumentoRevisionDto(
    int Id,
    int AlumnoId,
    string AlumnoCorreo,
    string AlumnoNombre,
    string TipoDocumento,
    string Contexto,
    string Referencia,
    string Estado,
    DateTimeOffset FechaCarga);

public record DocumentoAfiliacionDto(
    int Id,
    string TipoDocumento,
    string NombreOriginal,
    string Estado,
    string? MotivoRechazo,
    DateTimeOffset FechaCarga,
    DateTimeOffset? FechaRevision);

public record RevisarDocumentoSolicitud(bool Aprobar, string? Motivo);

public record ArchivoDescarga(
    Stream Contenido,
    string NombreOriginal,
    string TipoContenido);

public class DocumentoServicio
{
    private const long TamanoMaximoBytes = 5 * 1024 * 1024;

    private static readonly string[] ExtensionesPermitidas =
    {
        ".pdf", ".jpg", ".jpeg", ".png"
    };

    private readonly IDocumentoRepositorio _documentos;
    private readonly ITipoDocumentoRepositorio _tipos;
    private readonly IInscripcionRepositorio _inscripciones;
    private readonly IActividadRepositorio _actividades;
    private readonly ITramiteNuevoIngresoRepositorio _tramites;
    private readonly IAfiliacionMedicaAlumnoRepositorio _afiliaciones;
    private readonly IUsuarioRepositorio _usuarios;
    private readonly IAlmacenArchivos _almacen;
    private readonly NotificacionServicio _notificaciones;
    private readonly TimeProvider _reloj;

    public DocumentoServicio(
        IDocumentoRepositorio documentos,
        ITipoDocumentoRepositorio tipos,
        IInscripcionRepositorio inscripciones,
        IActividadRepositorio actividades,
        ITramiteNuevoIngresoRepositorio tramites,
        IAfiliacionMedicaAlumnoRepositorio afiliaciones,
        IUsuarioRepositorio usuarios,
        IAlmacenArchivos almacen,
        NotificacionServicio notificaciones,
        TimeProvider reloj)
    {
        _documentos = documentos;
        _tipos = tipos;
        _inscripciones = inscripciones;
        _actividades = actividades;
        _tramites = tramites;
        _afiliaciones = afiliaciones;
        _usuarios = usuarios;
        _almacen = almacen;
        _notificaciones = notificaciones;
        _reloj = reloj;
    }

    // Tipos de documentos

    public async Task<IReadOnlyList<TipoDocumentoDto>> TiposAsync(
        ContextoTramite? contexto)
    {
        var tipos = await _tipos.ListarAsync();

        return tipos
            .Where(t => contexto is null || t.Contexto == contexto)
            .OrderBy(t => t.Id)
            .Select(t => new TipoDocumentoDto(
                t.Id,
                t.Nombre,
                t.Descripcion,
                t.Contexto.ToString()))
            .ToList();
    }

    // Carga de documentos

    public async Task<DocumentoCargadoDto> CargarAsync(
        UsuarioActual alumno,
        CargarDocumentoSolicitud solicitud)
    {
        if (alumno.Rol != Rol.Alumno)
        {
            throw new AccesoDenegadoException(
                "Solo los alumnos pueden cargar documentos.");
        }

        if (solicitud is null || solicitud.Contenido is null)
        {
            throw new ReglaNegocioException(
                "Debes seleccionar un archivo.");
        }

        var tipo = await _tipos.ObtenerAsync(solicitud.TipoDocumentoId)
            ?? throw new ReglaNegocioException(
                "El tipo de documento no existe.");

        if (tipo.Contexto != solicitud.Contexto)
        {
            throw new ReglaNegocioException(
                "Ese documento no corresponde a este trámite.");
        }

        await ValidarPertenenciaAsync(alumno, solicitud, tipo);

        var nombreOriginal = solicitud.NombreOriginal ?? string.Empty;
        var extension = Path.GetExtension(nombreOriginal)
            .ToLowerInvariant();

        if (!ExtensionesPermitidas.Contains(extension))
        {
            throw new ReglaNegocioException(
                "Solo se permiten archivos PDF, JPG o PNG.");
        }

        var bytes = await LeerConLimiteAsync(solicitud.Contenido);

        if (!ContenidoCoincideConExtension(bytes, extension))
        {
            throw new ReglaNegocioException(
                "El contenido del archivo no corresponde a su formato.");
        }

        string almacenado;

        using (var flujo = new MemoryStream(bytes))
        {
            almacenado = await _almacen.GuardarAsync(
                flujo,
                extension == ".jpeg" ? ".jpg" : extension);
        }

        var documento = await _documentos.AgregarAsync(
            new Documento
            {
                AlumnoId = alumno.Id,
                TipoDocumentoId = tipo.Id,
                Contexto = solicitud.Contexto,

                // Para afiliación médica se utiliza el ID del propio alumno.
                ReferenciaId = solicitud.Contexto ==
                    ContextoTramite.AfiliacionMedica
                        ? alumno.Id
                        : solicitud.ReferenciaId,

                NombreOriginal = LimpiarNombre(nombreOriginal),
                ArchivoAlmacenado = almacenado,
                Estado = EstadoDocumento.Recibido,
                FechaCarga = _reloj.GetUtcNow()
            });

        return new DocumentoCargadoDto(
            documento.Id,
            documento.Estado.ToString());
    }

    private async Task ValidarPertenenciaAsync(
        UsuarioActual alumno,
        CargarDocumentoSolicitud solicitud,
        TipoDocumento tipo)
    {
        switch (solicitud.Contexto)
        {
            case ContextoTramite.Actividad:
            {
                var inscripcion = await _inscripciones.ObtenerAsync(
                    solicitud.ReferenciaId);

                if (inscripcion is null ||
                    inscripcion.AlumnoId != alumno.Id ||
                    inscripcion.Cancelada)
                {
                    throw new NoEncontradoException(
                        "Inscripción no encontrada.");
                }

                var actividad = await _actividades.ObtenerAsync(
                    inscripcion.ActividadId);

                if (actividad is null ||
                    !actividad.TiposDocumentoRequeridos.Contains(tipo.Id))
                {
                    throw new ReglaNegocioException(
                        "Ese documento no se requiere para esta actividad.");
                }

                break;
            }

            case ContextoTramite.NuevoIngresoMedico:
            {
                var tramite = await _tramites.ObtenerAsync(
                    solicitud.ReferenciaId);

                if (tramite is null ||
                    tramite.AlumnoId != alumno.Id)
                {
                    throw new NoEncontradoException(
                        "Trámite no encontrado.");
                }

                break;
            }

            case ContextoTramite.AfiliacionMedica:
            {
                if (solicitud.ReferenciaId != alumno.Id)
                {
                    throw new AccesoDenegadoException(
                        "Solo puedes cargar documentos de tu propia afiliación.");
                }

                var afiliaciones = await _afiliaciones.BuscarAsync(
                    a => a.AlumnoId == alumno.Id);

                var afiliacion = afiliaciones.FirstOrDefault();

                if (afiliacion is null)
                {
                    throw new ReglaNegocioException(
                        "Primero debes registrar tus datos de afiliación médica.");
                }

                if (!string.Equals(
                    afiliacion.Institucion.Trim(),
                    "IMSS",
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new ReglaNegocioException(
                        "La constancia de vigencia de derechos IMSS solo aplica cuando tu institución de afiliación es el IMSS.");
                }

                break;
            }

            default:
                throw new ReglaNegocioException(
                    "El contexto del documento no es válido.");
        }
    }

    private static async Task<byte[]> LeerConLimiteAsync(
        Stream contenido)
    {
        using var memoria = new MemoryStream();

        var buffer = new byte[81920];
        int leidos;

        while ((leidos = await contenido.ReadAsync(buffer)) > 0)
        {
            memoria.Write(buffer, 0, leidos);

            if (memoria.Length > TamanoMaximoBytes)
            {
                throw new ReglaNegocioException(
                    "El archivo excede el tamaño máximo de 5 MB.");
            }
        }

        if (memoria.Length == 0)
        {
            throw new ReglaNegocioException(
                "El archivo está vacío.");
        }

        return memoria.ToArray();
    }

    private static bool ContenidoCoincideConExtension(
        byte[] b,
        string extension) =>
        extension switch
        {
            ".pdf" =>
                b.Length > 4 &&
                b[0] == 0x25 &&
                b[1] == 0x50 &&
                b[2] == 0x44 &&
                b[3] == 0x46,

            ".jpg" or ".jpeg" =>
                b.Length > 3 &&
                b[0] == 0xFF &&
                b[1] == 0xD8 &&
                b[2] == 0xFF,

            ".png" =>
                b.Length > 8 &&
                b[0] == 0x89 &&
                b[1] == 0x50 &&
                b[2] == 0x4E &&
                b[3] == 0x47,

            _ => false
        };

    private static string LimpiarNombre(string nombre)
    {
        var limpio = new string(
            Path.GetFileName(nombre)
                .Where(c => !char.IsControl(c))
                .ToArray());

        return limpio.Length > 120
            ? limpio[..120]
            : limpio;
    }

    // Revisión de documentos

    public async Task<IReadOnlyList<DocumentoRevisionDto>>
        PendientesRevisionAsync(
            UsuarioActual revisor,
            ContextoTramite? contexto = null)
    {
        List<Documento> pendientes;

        if (revisor.Rol == Rol.Coach)
        {
            if (contexto is not null &&
                contexto != ContextoTramite.Actividad)
            {
                throw new AccesoDenegadoException(
                    "No tienes permiso para revisar este contexto.");
            }

            var misActividades = (
                await _actividades.BuscarAsync(
                    a => a.CoachId == revisor.Id))
                .Select(a => a.Id)
                .ToList();

            var inscripciones = await _inscripciones.BuscarAsync(
                i => misActividades.Contains(i.ActividadId) &&
                     !i.Cancelada);

            var idsInscripciones = inscripciones
                .Select(i => i.Id)
                .ToList();

            pendientes = (
                await _documentos.BuscarAsync(d =>
                    d.Contexto == ContextoTramite.Actividad &&
                    idsInscripciones.Contains(d.ReferenciaId) &&
                    (d.Estado == EstadoDocumento.Recibido ||
                     d.Estado == EstadoDocumento.EnRevision)))
                .ToList();
        }
        else if (revisor.Rol == Rol.PersonalMedico)
        {
            if (contexto is not null &&
                contexto != ContextoTramite.NuevoIngresoMedico &&
                contexto != ContextoTramite.AfiliacionMedica)
            {
                throw new ReglaNegocioException(
                    "El contexto solicitado no corresponde al servicio médico.");
            }

            pendientes = (
                await _documentos.BuscarAsync(d =>
                    (contexto == null || d.Contexto == contexto) &&
                    (d.Contexto == ContextoTramite.NuevoIngresoMedico ||
                     d.Contexto == ContextoTramite.AfiliacionMedica) &&
                    (d.Estado == EstadoDocumento.Recibido ||
                     d.Estado == EstadoDocumento.EnRevision)))
                .ToList();
        }
        else
        {
            throw new AccesoDenegadoException(
                "No tienes permiso para revisar documentos.");
        }

        var resultado = new List<DocumentoRevisionDto>();

        foreach (var documento in pendientes.OrderBy(d => d.FechaCarga))
        {
            var alumno = await _usuarios.ObtenerAsync(
                documento.AlumnoId);

            var tipo = await _tipos.ObtenerAsync(
                documento.TipoDocumentoId);

            var referencia = documento.Contexto switch
            {
                ContextoTramite.Actividad =>
                    await NombreDeActividadAsync(documento.ReferenciaId),

                ContextoTramite.NuevoIngresoMedico =>
                    "Nuevo ingreso al servicio médico",

                ContextoTramite.AfiliacionMedica =>
                    "Afiliación médica",

                _ => "Documento"
            };

            resultado.Add(new DocumentoRevisionDto(
                documento.Id,
                documento.AlumnoId,
                alumno?.Correo ?? "",
                alumno?.NombreCompleto ?? "",
                tipo?.Nombre ?? "",
                documento.Contexto.ToString(),
                referencia,
                EstadoVisible(documento),
                documento.FechaCarga));
        }

        return resultado;
    }

    public async Task<IReadOnlyList<DocumentoAfiliacionDto>>
        MisDocumentosAfiliacionAsync(UsuarioActual alumno)
    {
        ExigirRolAlumno(alumno);

        var documentos = await _documentos.BuscarAsync(d =>
            d.AlumnoId == alumno.Id &&
            d.Contexto == ContextoTramite.AfiliacionMedica &&
            d.ReferenciaId == alumno.Id);

        return await MapearHistorialAfiliacionAsync(documentos);
    }

    public async Task<IReadOnlyList<DocumentoAfiliacionDto>>
        DocumentosAfiliacionDeAlumnoAsync(
            UsuarioActual personalMedico,
            int alumnoId)
    {
        ExigirRolPersonalMedico(personalMedico);

        if (alumnoId <= 0)
        {
            throw new ReglaNegocioException(
                "El identificador del alumno no es válido.");
        }

        var alumno = await _usuarios.ObtenerAsync(alumnoId);

        if (alumno is null || alumno.Rol != Rol.Alumno)
        {
            throw new NoEncontradoException(
                "No se encontró el alumno solicitado.");
        }

        var documentos = await _documentos.BuscarAsync(d =>
            d.AlumnoId == alumnoId &&
            d.Contexto == ContextoTramite.AfiliacionMedica &&
            d.ReferenciaId == alumnoId);

        return await MapearHistorialAfiliacionAsync(documentos);
    }

    private async Task<IReadOnlyList<DocumentoAfiliacionDto>>
        MapearHistorialAfiliacionAsync(
            IEnumerable<Documento> documentos)
    {
        var resultado = new List<DocumentoAfiliacionDto>();

        foreach (var documento in documentos
            .OrderByDescending(d => d.FechaCarga)
            .ThenByDescending(d => d.Id))
        {
            var tipo = await _tipos.ObtenerAsync(
                documento.TipoDocumentoId);

            resultado.Add(new DocumentoAfiliacionDto(
                documento.Id,
                tipo?.Nombre ?? "Constancia de afiliación",
                documento.NombreOriginal,
                EstadoVisible(documento),
                documento.MotivoRechazo,
                documento.FechaCarga,
                documento.FechaRevision));
        }

        return resultado;
    }

    private static string EstadoVisible(Documento documento)
    {
        if (documento.Contexto == ContextoTramite.AfiliacionMedica &&
            documento.Estado == EstadoDocumento.Rechazado)
        {
            return "Observado";
        }

        return documento.Estado.ToString();
    }

    public async Task RevisarAsync(
        UsuarioActual revisor,
        int documentoId,
        RevisarDocumentoSolicitud solicitud)
    {
        if (solicitud is null)
        {
            throw new ReglaNegocioException(
                "Debes indicar el resultado de la revisión.");
        }

        var documento = await _documentos.ObtenerAsync(documentoId)
            ?? throw new NoEncontradoException(
                "Documento no encontrado.");

        await ExigirPermisoDeRevisionAsync(revisor, documento);

        if (documento.Estado is
            EstadoDocumento.Aprobado or EstadoDocumento.Rechazado)
        {
            throw new ReglaNegocioException(
                "Este documento ya fue revisado.");
        }

        var motivo = (solicitud.Motivo ?? string.Empty).Trim();

        if (!solicitud.Aprobar && motivo.Length < 5)
        {
            throw new ReglaNegocioException(
                "Indica el motivo de la observación o rechazo (mínimo 5 caracteres).");
        }

        if (motivo.Length > 300)
        {
            throw new ReglaNegocioException(
                "El motivo no puede exceder 300 caracteres.");
        }

        documento.Estado = solicitud.Aprobar
            ? EstadoDocumento.Aprobado
            : EstadoDocumento.Rechazado;

        documento.MotivoRechazo = solicitud.Aprobar
            ? null
            : motivo;

        documento.RevisadoPorId = revisor.Id;
        documento.FechaRevision = _reloj.GetUtcNow();

        await _documentos.ActualizarAsync(documento);

        var tipo = await _tipos.ObtenerAsync(
            documento.TipoDocumentoId);

        var nombreTipo = tipo?.Nombre ?? "documento";

        if (solicitud.Aprobar)
        {
            await _notificaciones.NotificarAsync(
                documento.AlumnoId,
                $"Tu documento «{nombreTipo}» fue aprobado.");

            // La constancia de afiliación no pertenece al trámite
            // de nuevo ingreso ni al trámite de una actividad.
            if (documento.Contexto is
                ContextoTramite.Actividad or
                ContextoTramite.NuevoIngresoMedico)
            {
                if (await TramiteCompletoAsync(documento))
                {
                    await _notificaciones.NotificarAsync(
                        documento.AlumnoId,
                        "Tu trámite quedó completo.");
                }
            }
        }
        else
        {
            var mensajeEstado =
                documento.Contexto == ContextoTramite.AfiliacionMedica
                    ? "fue observado"
                    : "fue rechazado";

            await _notificaciones.NotificarAsync(
                documento.AlumnoId,
                $"Tu documento «{nombreTipo}» {mensajeEstado}. Motivo: {motivo}");
        }
    }

    // Descarga de documentos

    public async Task<ArchivoDescarga> AbrirArchivoAsync(
        UsuarioActual quien,
        int documentoId)
    {
        var documento = await _documentos.ObtenerAsync(documentoId)
            ?? throw new NoEncontradoException(
                "Documento no encontrado.");

        var esDueno =
            quien.Rol == Rol.Alumno &&
            documento.AlumnoId == quien.Id;

        if (!esDueno)
        {
            await ExigirPermisoDeRevisionAsync(quien, documento);
        }

        var flujo = await _almacen.AbrirAsync(
            documento.ArchivoAlmacenado)
            ?? throw new NoEncontradoException(
                "El archivo ya no está disponible.");

        if (!esDueno &&
            documento.Estado == EstadoDocumento.Recibido)
        {
            documento.Estado = EstadoDocumento.EnRevision;
            await _documentos.ActualizarAsync(documento);
        }

        var extension = Path.GetExtension(
            documento.ArchivoAlmacenado).ToLowerInvariant();

        var tipoContenido = extension switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            _ => "image/jpeg"
        };

        return new ArchivoDescarga(
            flujo,
            documento.NombreOriginal,
            tipoContenido);
    }

    // Permisos

    private async Task ExigirPermisoDeRevisionAsync(
        UsuarioActual quien,
        Documento documento)
    {
        switch (documento.Contexto)
        {
            case ContextoTramite.NuevoIngresoMedico:
            case ContextoTramite.AfiliacionMedica:

                ExigirRolPersonalMedico(quien);
                return;

            case ContextoTramite.Actividad:

                if (quien.Rol != Rol.Coach)
                {
                    throw new AccesoDenegadoException(
                        "No tienes permiso para este documento.");
                }

                var inscripcion = await _inscripciones.ObtenerAsync(
                    documento.ReferenciaId);

                var actividad = inscripcion is null
                    ? null
                    : await _actividades.ObtenerAsync(
                        inscripcion.ActividadId);

                if (actividad is null ||
                    actividad.CoachId != quien.Id)
                {
                    throw new AccesoDenegadoException(
                        "Este documento pertenece a una actividad de otro coach.");
                }

                return;

            default:
                throw new AccesoDenegadoException(
                    "No tienes permiso para este documento.");
        }
    }

    private static void ExigirRolAlumno(UsuarioActual quien)
    {
        if (quien.Rol != Rol.Alumno)
        {
            throw new AccesoDenegadoException(
                "Solo los alumnos pueden consultar sus documentos.");
        }
    }

    private static void ExigirRolPersonalMedico(
        UsuarioActual quien)
    {
        if (quien.Rol != Rol.PersonalMedico)
        {
            throw new AccesoDenegadoException(
                "Solo el personal médico puede consultar estos documentos.");
        }
    }

    // Apoyo

    private async Task<string> NombreDeActividadAsync(
        int inscripcionId)
    {
        var inscripcion = await _inscripciones.ObtenerAsync(
            inscripcionId);

        var actividad = inscripcion is null
            ? null
            : await _actividades.ObtenerAsync(
                inscripcion.ActividadId);

        return actividad?.Nombre ?? "Actividad";
    }

    private async Task<bool> TramiteCompletoAsync(
        Documento documento)
    {
        IEnumerable<TipoDocumento> requeridos;

        if (documento.Contexto == ContextoTramite.Actividad)
        {
            var inscripcion = await _inscripciones.ObtenerAsync(
                documento.ReferenciaId);

            var actividad = inscripcion is null
                ? null
                : await _actividades.ObtenerAsync(
                    inscripcion.ActividadId);

            var ids = (
                actividad?.TiposDocumentoRequeridos ??
                new List<int>())
                .ToList();

            requeridos = await _tipos.BuscarAsync(
                t => ids.Contains(t.Id));
        }
        else if (documento.Contexto ==
                 ContextoTramite.NuevoIngresoMedico)
        {
            requeridos = await _tipos.BuscarAsync(
                t => t.Contexto ==
                    ContextoTramite.NuevoIngresoMedico);
        }
        else
        {
            return false;
        }

        var contexto = documento.Contexto;
        var referenciaId = documento.ReferenciaId;

        var entregados = await _documentos.BuscarAsync(d =>
            d.Contexto == contexto &&
            d.ReferenciaId == referenciaId);

        return RequisitosTramite.Evaluar(
            requeridos,
            entregados).Estado == EstadoTramite.Completado;
    }
}
