using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ServiciosEstudiantiles.Dominio.Actividades;
using ServiciosEstudiantiles.Dominio.Asistencias;
using ServiciosEstudiantiles.Dominio.Auditoria;
using ServiciosEstudiantiles.Dominio.Documentos;
using ServiciosEstudiantiles.Dominio.Inscripciones;
using ServiciosEstudiantiles.Dominio.Notificaciones;
using ServiciosEstudiantiles.Dominio.ServicioMedico;
using ServiciosEstudiantiles.Dominio.Usuarios;

namespace ServiciosEstudiantiles.Infraestructura.Persistencia;

/// <summary>
/// Puente entre las clases del Dominio y las tablas de PostgreSQL (db/01-esquema.sql).
/// Las tablas y columnas se llaman igual que las clases pero en minúsculas con guiones bajos:
/// ActividadId -> actividad_id, ExpedienteClinico -> expediente_clinico.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> opciones) : base(opciones) { }

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        // Entidades que se guardan en la base de datos
        modelo.Entity<Usuario>();
        modelo.Entity<CodigoVerificacion>();
        modelo.Entity<Actividad>();
        modelo.Entity<Inscripcion>();
        modelo.Entity<TipoDocumento>();
        modelo.Entity<Documento>();
        modelo.Entity<Notificacion>();
        modelo.Entity<Asistencia>();
        modelo.Entity<TramiteNuevoIngreso>();
        modelo.Entity<Valoracion>();
        modelo.Entity<ExpedienteClinico>();
        modelo.Entity<Consulta>();
        modelo.Entity<AtencionPrimerosAuxilios>();
        modelo.Entity<Urgencia>();
        modelo.Entity<Campana>();
        modelo.Entity<RegistroAcceso>();

        // Los enums se guardan como texto ('Alumno', 'Rechazado'...), igual que los CHECK del esquema.
        modelo.Entity<Usuario>().Property(u => u.Rol).HasConversion<string>();
        modelo.Entity<Actividad>().Property(a => a.Tipo).HasConversion<string>();
        modelo.Entity<TipoDocumento>().Property(t => t.Contexto).HasConversion<string>();
        modelo.Entity<Documento>().Property(d => d.Contexto).HasConversion<string>();
        modelo.Entity<Documento>().Property(d => d.Estado).HasConversion<string>();
        modelo.Entity<Urgencia>().Property(u => u.Triage).HasConversion<string>();

        // Las entregas de insumos viven en su propia tabla: entrega_insumo
        modelo.Entity<Consulta>().OwnsMany(c => c.Entregas, entrega =>
        {
            entrega.ToTable("entrega_insumo");
            entrega.WithOwner().HasForeignKey("ConsultaId");
            entrega.Property<int>("Id");
            entrega.HasKey("Id");
        });

        // Nombres en minúsculas con guiones bajos para tablas y columnas
        foreach (var entidad in modelo.Model.GetEntityTypes())
        {
            if (!entidad.IsOwned()) entidad.SetTableName(ASnakeCase(entidad.ClrType.Name));
            foreach (var propiedad in entidad.GetProperties())
                propiedad.SetColumnName(ASnakeCase(propiedad.Name));
        }
    }

    private static string ASnakeCase(string nombre) =>
        Regex.Replace(nombre, "(?<!^)([A-Z])", "_$1").ToLowerInvariant();
}
