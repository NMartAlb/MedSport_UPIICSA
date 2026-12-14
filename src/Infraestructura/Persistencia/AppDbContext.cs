using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ServiciosEstudiantiles.Dominio.Actividades;
using ServiciosEstudiantiles.Dominio.Asistencias;
using ServiciosEstudiantiles.Dominio.Auditoria;
using ServiciosEstudiantiles.Dominio.Deportes;
using ServiciosEstudiantiles.Dominio.Documentos;
using ServiciosEstudiantiles.Dominio.Inscripciones;
using ServiciosEstudiantiles.Dominio.Notificaciones;
using ServiciosEstudiantiles.Dominio.ServicioMedico;
using ServiciosEstudiantiles.Dominio.Usuarios;

namespace ServiciosEstudiantiles.Infraestructura.Persistencia;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> opciones)
        : base(opciones)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Usuario>();
        modelo.Entity<CodigoVerificacion>();

        // Una boleta no puede pertenecer a dos cuentas.
        // Se permiten NULL y cadenas vacÃ­as para registros antiguos.
        modelo.Entity<Usuario>()
            .HasIndex(u => u.Boleta)
            .IsUnique()
            .HasDatabaseName("ux_usuario_boleta_unica")
            .HasFilter("boleta IS NOT NULL AND btrim(boleta) <> ''");

        modelo.Entity<Actividad>();
        modelo.Entity<ActividadHorario>();

        modelo.Entity<Inscripcion>();
        modelo.Entity<TipoDocumento>();
        modelo.Entity<Documento>();
        modelo.Entity<Notificacion>();
        modelo.Entity<Asistencia>();
        modelo.Entity<TramiteNuevoIngreso>();
        modelo.Entity<AfiliacionMedicaAlumno>();
        // Cada alumno puede tener un solo registro de afiliaciÃ³n mÃ©dica.
        modelo.Entity<AfiliacionMedicaAlumno>()
            .HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(a => a.AlumnoId)
            .OnDelete(DeleteBehavior.Cascade);
        
        modelo.Entity<AfiliacionMedicaAlumno>()
            .HasIndex(a => a.AlumnoId)
            .IsUnique()
            .HasDatabaseName("ux_afiliacion_medica_alumno_id");

        modelo.Entity<AfiliacionMedicaAlumno>()
            .Property(a => a.Institucion)
            .HasMaxLength(100)
            .IsRequired();

        modelo.Entity<AfiliacionMedicaAlumno>()
            .Property(a => a.NssCifrado)
            .HasMaxLength(128);

        modelo.Entity<AfiliacionMedicaAlumno>()
            .Property(a => a.Umf)
            .HasMaxLength(100);

        modelo.Entity<AfiliacionMedicaAlumno>()
            .Property(a => a.ContactoEmergenciaNombre)
            .HasMaxLength(160);

        modelo.Entity<AfiliacionMedicaAlumno>()
            .Property(a => a.ContactoEmergenciaParentesco)
            .HasMaxLength(60);

        modelo.Entity<AfiliacionMedicaAlumno>()
            .Property(a => a.ContactoEmergenciaTelefono)
            .HasMaxLength(20);

        modelo.Entity<AfiliacionMedicaAlumno>()
            .Property(a => a.FechaActualizacion)
            .IsRequired();
            
        modelo.Entity<Valoracion>();
        modelo.Entity<ExpedienteClinico>();
        modelo.Entity<Consulta>();
        modelo.Entity<AtencionPrimerosAuxilios>();
        modelo.Entity<Urgencia>();
        modelo.Entity<Campana>();
        modelo.Entity<RegistroAcceso>();
        modelo.Entity<Deporte>();
        modelo.Entity<CoachDeporte>();

        // Conversiones de enumeraciones.
        modelo.Entity<Usuario>()
            .Property(u => u.Rol)
            .HasConversion<string>();

        modelo.Entity<TipoDocumento>()
            .Property(t => t.Contexto)
            .HasConversion<string>();

        modelo.Entity<Documento>()
            .Property(d => d.Contexto)
            .HasConversion<string>();

        modelo.Entity<Documento>()
            .Property(d => d.Estado)
            .HasConversion<string>();

        modelo.Entity<Urgencia>()
            .Property(u => u.Triage)
            .HasConversion<string>();

        // RelaciÃ³n entre actividad y deporte.
        modelo.Entity<Actividad>()
            .HasOne<Deporte>()
            .WithMany()
            .HasForeignKey(a => a.DeporteId)
            .OnDelete(DeleteBehavior.Restrict);

        // Una actividad puede tener varios bloques de horario.
        // Cada bloque pertenece a una sola actividad.
        modelo.Entity<Actividad>()
            .HasMany(a => a.Horarios)
            .WithOne()
            .HasForeignKey(h => h.ActividadId)
            .OnDelete(DeleteBehavior.Cascade);

        // ConfiguraciÃ³n de los bloques de horario.
        modelo.Entity<ActividadHorario>()
            .Property(h => h.Dia)
            .HasMaxLength(10)
            .IsRequired();

        modelo.Entity<ActividadHorario>()
            .Property(h => h.Grupo)
            .HasMaxLength(80);

        modelo.Entity<ActividadHorario>()
            .HasIndex(h => new
            {
                h.ActividadId,
                h.Dia
            });

        // RelaciÃ³n entre coach y usuario.
        modelo.Entity<CoachDeporte>()
            .HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(cd => cd.CoachId)
            .OnDelete(DeleteBehavior.Restrict);

        // RelaciÃ³n entre coach y deporte.
        modelo.Entity<CoachDeporte>()
            .HasOne<Deporte>()
            .WithMany()
            .HasForeignKey(cd => cd.DeporteId)
            .OnDelete(DeleteBehavior.Restrict);

        modelo.Entity<CoachDeporte>()
            .HasIndex(cd => new
            {
                cd.CoachId,
                cd.DeporteId
            })
            .IsUnique();

        // Entregas de insumos pertenecientes a una consulta.
        modelo.Entity<Consulta>().OwnsMany(c => c.Entregas, entrega =>
        {
            entrega.ToTable("entrega_insumo");
            entrega.WithOwner().HasForeignKey("ConsultaId");
            entrega.Property<int>("Id");
            entrega.HasKey("Id");
        });

        // ConvenciÃ³n de nombres snake_case para tablas y columnas.
        foreach (var entidad in modelo.Model.GetEntityTypes())
        {
            if (!entidad.IsOwned())
            {
                entidad.SetTableName(ASnakeCase(entidad.ClrType.Name));
            }

            foreach (var propiedad in entidad.GetProperties())
            {
                propiedad.SetColumnName(ASnakeCase(propiedad.Name));
            }
        }
    }

    private static string ASnakeCase(string nombre)
    {
        return Regex
            .Replace(nombre, "(?<!^)([A-Z])", "_$1")
            .ToLowerInvariant();
    }
}
