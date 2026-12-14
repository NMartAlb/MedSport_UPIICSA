
using ServiciosEstudiantiles.Aplicacion.Actividades;
using ServiciosEstudiantiles.Aplicacion.Asistencias;
using ServiciosEstudiantiles.Aplicacion.Auditoria;
using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Deportes;
using ServiciosEstudiantiles.Aplicacion.Documentos;
using ServiciosEstudiantiles.Aplicacion.Inscripciones;
using ServiciosEstudiantiles.Aplicacion.Notificaciones;
using ServiciosEstudiantiles.Aplicacion.ServicioMedico;
using ServiciosEstudiantiles.Dominio.Actividades;
using ServiciosEstudiantiles.Dominio.Asistencias;
using ServiciosEstudiantiles.Dominio.Auditoria;
using ServiciosEstudiantiles.Dominio.Deportes;
using ServiciosEstudiantiles.Dominio.Documentos;
using ServiciosEstudiantiles.Dominio.Inscripciones;
using ServiciosEstudiantiles.Dominio.Notificaciones;
using ServiciosEstudiantiles.Dominio.ServicioMedico;
using ServiciosEstudiantiles.Dominio.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace ServiciosEstudiantiles.Infraestructura.Persistencia;

// Un repositorio de PostgreSQL por cada contrato de la capa Aplicacion.

public class UsuarioRepositorioPg : RepositorioEf<Usuario>, IUsuarioRepositorio
{
    public UsuarioRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class CodigoVerificacionRepositorioPg : RepositorioEf<CodigoVerificacion>, ICodigoVerificacionRepositorio
{
    public CodigoVerificacionRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class ActividadRepositorioPg : RepositorioEf<Actividad>, IActividadRepositorio
{
    public ActividadRepositorioPg(AppDbContext contexto) : base(contexto) { }

    protected override IQueryable<Actividad> ConsultaBase()
    {
        return Contexto.Set<Actividad>()
            .Include(a => a.Horarios);
    }
}
public class InscripcionRepositorioPg : RepositorioEf<Inscripcion>, IInscripcionRepositorio
{
    public InscripcionRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class TipoDocumentoRepositorioPg : RepositorioEf<TipoDocumento>, ITipoDocumentoRepositorio
{
    public TipoDocumentoRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class DocumentoRepositorioPg : RepositorioEf<Documento>, IDocumentoRepositorio
{
    public DocumentoRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class NotificacionRepositorioPg : RepositorioEf<Notificacion>, INotificacionRepositorio
{
    public NotificacionRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class AsistenciaRepositorioPg : RepositorioEf<Asistencia>, IAsistenciaRepositorio
{
    public AsistenciaRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class TramiteNuevoIngresoRepositorioPg : RepositorioEf<TramiteNuevoIngreso>, ITramiteNuevoIngresoRepositorio
{
    public TramiteNuevoIngresoRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class AfiliacionMedicaAlumnoRepositorioPg
    : RepositorioEf<AfiliacionMedicaAlumno>, IAfiliacionMedicaAlumnoRepositorio
{
    public AfiliacionMedicaAlumnoRepositorioPg(AppDbContext contexto)
        : base(contexto) { }
}
public class ValoracionRepositorioPg : RepositorioEf<Valoracion>, IValoracionRepositorio
{
    public ValoracionRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class ExpedienteRepositorioPg : RepositorioEf<ExpedienteClinico>, IExpedienteRepositorio
{
    public ExpedienteRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class ConsultaRepositorioPg : RepositorioEf<Consulta>, IConsultaRepositorio
{
    public ConsultaRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class PrimerosAuxiliosRepositorioPg : RepositorioEf<AtencionPrimerosAuxilios>, IPrimerosAuxiliosRepositorio
{
    public PrimerosAuxiliosRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class UrgenciaRepositorioPg : RepositorioEf<Urgencia>, IUrgenciaRepositorio
{
    public UrgenciaRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class CampanaRepositorioPg : RepositorioEf<Campana>, ICampanaRepositorio
{
    public CampanaRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class RegistroAccesoRepositorioPg : RepositorioEf<RegistroAcceso>, IRegistroAccesoRepositorio
{
    public RegistroAccesoRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

// Repositorios de deportes
public class DeporteRepositorioPg : RepositorioEf<Deporte>, IDeporteRepositorio
{
    public DeporteRepositorioPg(AppDbContext contexto) : base(contexto) { }
}

public class CoachDeporteRepositorioPg : RepositorioEf<CoachDeporte>, ICoachDeporteRepositorio
{
    public CoachDeporteRepositorioPg(AppDbContext contexto) : base(contexto) { }
}
