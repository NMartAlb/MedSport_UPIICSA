using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using ServiciosEstudiantiles.Aplicacion.Actividades;
using ServiciosEstudiantiles.Aplicacion.Asistencias;
using ServiciosEstudiantiles.Aplicacion.Auditoria;
using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Aplicacion.Deportes;
using ServiciosEstudiantiles.Aplicacion.Documentos;
using ServiciosEstudiantiles.Aplicacion.Inscripciones;
using ServiciosEstudiantiles.Aplicacion.Notificaciones;
using ServiciosEstudiantiles.Aplicacion.Reportes;
using ServiciosEstudiantiles.Aplicacion.ServicioMedico;
using ServiciosEstudiantiles.Aplicacion.Usuarios;
using ServiciosEstudiantiles.Infraestructura.Actividades;
using ServiciosEstudiantiles.Infraestructura.Archivos;
using ServiciosEstudiantiles.Infraestructura.Asistencias;
using ServiciosEstudiantiles.Infraestructura.Auditoria;
using ServiciosEstudiantiles.Infraestructura.Correo;
using ServiciosEstudiantiles.Infraestructura.Deportes;
using ServiciosEstudiantiles.Infraestructura.Documentos;
using ServiciosEstudiantiles.Infraestructura.Inscripciones;
using ServiciosEstudiantiles.Infraestructura.Notificaciones;
using ServiciosEstudiantiles.Infraestructura.Persistencia;
using ServiciosEstudiantiles.Infraestructura.Seguridad;
using ServiciosEstudiantiles.Infraestructura.ServicioMedico;
using ServiciosEstudiantiles.Infraestructura.Usuarios;

namespace ServiciosEstudiantiles.Api.Configuracion;

/// <summary>
/// Aquí se conectan las capas: qué clase concreta cumple cada contrato.
/// </summary>
public static class RegistroDeServicios
{
    /// <summary>
    /// Servicios con las reglas de negocio.
    /// </summary>
    public static IServiceCollection AgregarAplicacion(this IServiceCollection servicios)
    {
        servicios.AddSingleton(TimeProvider.System);
        servicios.AddScoped<AutenticacionServicio>();
        servicios.AddScoped<UsuarioServicio>();
        servicios.AddScoped<PerfilAlumnoServicio>();
        servicios.AddScoped<AfiliacionMedicaAlumnoServicio>();
        servicios.AddScoped<ActividadServicio>();
        servicios.AddScoped<CoachDeporteServicio>();
        servicios.AddScoped<InscripcionServicio>();
        servicios.AddScoped<DocumentoServicio>();
        servicios.AddScoped<NotificacionServicio>();
        servicios.AddScoped<AsistenciaServicio>();
        servicios.AddScoped<AuditoriaServicio>();
        servicios.AddScoped<NuevoIngresoServicio>();
        servicios.AddScoped<ValoracionServicio>();
        servicios.AddScoped<ExpedienteServicio>();
        servicios.AddScoped<AtencionesServicio>();
        servicios.AddScoped<CampanaServicio>();
        servicios.AddScoped<ReporteServicio>();

        return servicios;
    }

    /// <summary>
    /// Datos, correo, archivos y seguridad.
    /// </summary>
    public static IServiceCollection AgregarInfraestructura(
        this IServiceCollection servicios,
        IConfiguration configuracion,
        IHostEnvironment entorno,
        OpcionesJwt jwt)
    {
        // ----- Datos: PostgreSQL o memoria -----
        var cadenaConexion = configuracion.GetConnectionString("ServiciosEstudiantiles");

        if (!string.IsNullOrWhiteSpace(cadenaConexion))
        {
            AgregarRepositoriosPostgreSql(servicios, cadenaConexion);
        }
        else if (entorno.IsDevelopment())
        {
            AgregarRepositoriosEnMemoria(servicios);
        }
        else
        {
            throw new InvalidOperationException(
                "Falta la cadena de conexión ConnectionStrings:ServiciosEstudiantiles. " +
                "Fuera de desarrollo la aplicación no puede guardar datos en memoria.");
        }

        // ----- Seguridad -----
        servicios.AddSingleton(jwt);
        servicios.AddSingleton<ITokenServicio, TokenJwtServicio>();
        servicios.AddSingleton<IHasheadorContrasena, HasheadorContrasenaPbkdf2>();

        // ----- Correo -----
        servicios.AddSingleton(new OpcionesCorreo(
            configuracion["Correo:Host"] ?? "localhost",
            configuracion.GetValue<int?>("Correo:Puerto") ?? 1025,
            configuracion.GetValue<bool>("Correo:UsarSsl"),
            configuracion["Correo:Usuario"],
            configuracion["Correo:Contrasena"],
            configuracion["Correo:Remitente"] ?? "no-responder@ipn.mx"));

        servicios.AddSingleton<IServicioCorreo, ServicioCorreoSmtp>();

        // ----- Archivos cifrados -----
        var ruta = configuracion["Almacenamiento:Ruta"]
            ?? Path.Combine(entorno.ContentRootPath, "ArchivosSubidos");

        servicios.AddSingleton(new OpcionesAlmacenamiento(
            ruta,
            ResolverClaveCifrado(configuracion, entorno, ruta)));

        servicios.AddSingleton<IAlmacenArchivos, AlmacenArchivosLocal>();

        servicios.AddSingleton<IProtectorDatoSensible, ProtectorDatoSensibleAesGcm>();

        return servicios;
    }

    /// <summary>
    /// Datos reales en PostgreSQL.
    /// Los repositorios son Scoped porque usan el DbContext de cada petición.
    /// </summary>
    private static void AgregarRepositoriosPostgreSql(
        IServiceCollection servicios,
        string cadenaConexion)
    {
        servicios.AddDbContext<AppDbContext>(
            opciones => opciones.UseNpgsql(cadenaConexion));

        // ----- Transacciones -----
        servicios.AddScoped<ITransaccionAplicacion, TransaccionEf>();

        servicios.AddScoped<IUsuarioRepositorio, UsuarioRepositorioPg>();
        servicios.AddScoped<ICodigoVerificacionRepositorio, CodigoVerificacionRepositorioPg>();
        servicios.AddScoped<IActividadRepositorio, ActividadRepositorioPg>();
        servicios.AddScoped<IInscripcionRepositorio, InscripcionRepositorioPg>();
        servicios.AddScoped<ITipoDocumentoRepositorio, TipoDocumentoRepositorioPg>();
        servicios.AddScoped<IDocumentoRepositorio, DocumentoRepositorioPg>();
        servicios.AddScoped<INotificacionRepositorio, NotificacionRepositorioPg>();
        servicios.AddScoped<IAsistenciaRepositorio, AsistenciaRepositorioPg>();
        servicios.AddScoped<ITramiteNuevoIngresoRepositorio, TramiteNuevoIngresoRepositorioPg>();
        servicios.AddScoped<IAfiliacionMedicaAlumnoRepositorio, AfiliacionMedicaAlumnoRepositorioPg>();
        servicios.AddScoped<IValoracionRepositorio, ValoracionRepositorioPg>();
        servicios.AddScoped<IExpedienteRepositorio, ExpedienteRepositorioPg>();
        servicios.AddScoped<IConsultaRepositorio, ConsultaRepositorioPg>();
        servicios.AddScoped<IPrimerosAuxiliosRepositorio, PrimerosAuxiliosRepositorioPg>();
        servicios.AddScoped<IUrgenciaRepositorio, UrgenciaRepositorioPg>();
        servicios.AddScoped<ICampanaRepositorio, CampanaRepositorioPg>();
        servicios.AddScoped<IRegistroAccesoRepositorio, RegistroAccesoRepositorioPg>();

        // ----- Repositorios de deportes -----
        servicios.AddScoped<IDeporteRepositorio, DeporteRepositorioPg>();
        servicios.AddScoped<ICoachDeporteRepositorio, CoachDeporteRepositorioPg>();
    }

    /// <summary>
    /// Datos de prueba en memoria.
    /// Se pierden al reiniciar. Singleton para conservarlos entre peticiones.
    /// </summary>
    private static void AgregarRepositoriosEnMemoria(IServiceCollection servicios)
    {
        // ----- Transacciones -----
        servicios.AddSingleton<ITransaccionAplicacion, TransaccionEnMemoria>();

        servicios.AddSingleton<IUsuarioRepositorio, UsuarioRepositorioEnMemoria>();
        servicios.AddSingleton<ICodigoVerificacionRepositorio, CodigoVerificacionRepositorioEnMemoria>();
        servicios.AddSingleton<IActividadRepositorio, ActividadRepositorioEnMemoria>();
        servicios.AddSingleton<IInscripcionRepositorio, InscripcionRepositorioEnMemoria>();
        servicios.AddSingleton<ITipoDocumentoRepositorio, TipoDocumentoRepositorioEnMemoria>();
        servicios.AddSingleton<IDocumentoRepositorio, DocumentoRepositorioEnMemoria>();
        servicios.AddSingleton<INotificacionRepositorio, NotificacionRepositorioEnMemoria>();
        servicios.AddSingleton<IAsistenciaRepositorio, AsistenciaRepositorioEnMemoria>();
        servicios.AddSingleton<ITramiteNuevoIngresoRepositorio, TramiteNuevoIngresoRepositorioEnMemoria>();
        servicios.AddSingleton<IAfiliacionMedicaAlumnoRepositorio, AfiliacionMedicaAlumnoRepositorioEnMemoria>();
        servicios.AddSingleton<IValoracionRepositorio, ValoracionRepositorioEnMemoria>();
        servicios.AddSingleton<IExpedienteRepositorio, ExpedienteRepositorioEnMemoria>();
        servicios.AddSingleton<IConsultaRepositorio, ConsultaRepositorioEnMemoria>();
        servicios.AddSingleton<IPrimerosAuxiliosRepositorio, PrimerosAuxiliosRepositorioEnMemoria>();
        servicios.AddSingleton<IUrgenciaRepositorio, UrgenciaRepositorioEnMemoria>();
        servicios.AddSingleton<ICampanaRepositorio, CampanaRepositorioEnMemoria>();
        servicios.AddSingleton<IRegistroAccesoRepositorio, RegistroAccesoRepositorioEnMemoria>();

        // ----- Repositorios de deportes -----
        servicios.AddSingleton<IDeporteRepositorio, DeporteRepositorioEnMemoria>();
        servicios.AddSingleton<ICoachDeporteRepositorio, CoachDeporteRepositorioEnMemoria>();
    }

    private static byte[] ResolverClaveCifrado(
        IConfiguration configuracion,
        IHostEnvironment entorno,
        string ruta)
    {
        var base64 = configuracion["Almacenamiento:ClaveCifradoBase64"];

        if (!string.IsNullOrWhiteSpace(base64))
        {
            var bytes = Convert.FromBase64String(base64);

            if (bytes.Length != 32)
            {
                throw new InvalidOperationException(
                    "Almacenamiento:ClaveCifradoBase64 debe ser una clave de 32 bytes en Base64.");
            }

            return bytes;
        }

        if (!entorno.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Falta Almacenamiento:ClaveCifradoBase64 (clave de 32 bytes en Base64).");
        }

        // Solo desarrollo: se crea una clave una vez.
        Directory.CreateDirectory(ruta);

        var archivoClave = Path.Combine(ruta, ".clave-desarrollo");

        if (File.Exists(archivoClave))
        {
            return Convert.FromBase64String(
                File.ReadAllText(archivoClave).Trim());
        }

        var nueva = RandomNumberGenerator.GetBytes(32);

        File.WriteAllText(
            archivoClave,
            Convert.ToBase64String(nueva));

        return nueva;
    }
}
