using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Dominio.Comun;

namespace ServiciosEstudiantiles.Infraestructura.Persistencia;

/// <summary>
/// Repositorio que guarda en PostgreSQL.
/// Permite personalizar la consulta base para cargar relaciones
/// mediante Include sin modificar el contrato IRepositorio.
/// </summary>
public abstract class RepositorioEf<T> : IRepositorio<T>
    where T : Entidad
{
    protected AppDbContext Contexto { get; }

    protected RepositorioEf(AppDbContext contexto)
    {
        Contexto = contexto;
    }

    /// <summary>
    /// Consulta base. Los repositorios especializados pueden
    /// sobrescribirla para incluir relaciones de navegación.
    /// </summary>
    protected virtual IQueryable<T> ConsultaBase()
    {
        return Contexto.Set<T>();
    }

    public async Task<T?> ObtenerAsync(int id)
    {
        return await ConsultaBase()
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<IReadOnlyList<T>> ListarAsync()
    {
        return await ConsultaBase()
            .ToListAsync();
    }

    public async Task<IReadOnlyList<T>> BuscarAsync(
        Expression<Func<T, bool>> filtro)
    {
        return await ConsultaBase()
            .Where(filtro)
            .ToListAsync();
    }

    public async Task<T> AgregarAsync(T entidad)
    {
        Contexto.Set<T>().Add(entidad);

        await Contexto.SaveChangesAsync();

        return entidad;
    }

    public async Task ActualizarAsync(T entidad)
    {
        if (Contexto.Entry(entidad).State == EntityState.Detached)
        {
            Contexto.Set<T>().Update(entidad);
        }

        await Contexto.SaveChangesAsync();
    }
}
