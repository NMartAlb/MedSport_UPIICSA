using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Dominio.Comun;

namespace ServiciosEstudiantiles.Infraestructura.Persistencia;

/// <summary>
/// Repositorio que guarda en PostgreSQL. Cumple el mismo contrato (IRepositorio) que el repositorio en memoria,
/// por eso los servicios no se enteran del cambio. Los filtros (Expression) se convierten solos en consultas SQL parametrizadas.
/// </summary>
public abstract class RepositorioEf<T> : IRepositorio<T> where T : Entidad
{
    protected AppDbContext Contexto { get; }

    protected RepositorioEf(AppDbContext contexto) => Contexto = contexto;

    public async Task<T?> ObtenerAsync(int id) =>
        await Contexto.Set<T>().FirstOrDefaultAsync(e => e.Id == id);

    public async Task<IReadOnlyList<T>> ListarAsync() =>
        await Contexto.Set<T>().ToListAsync();

    public async Task<IReadOnlyList<T>> BuscarAsync(Expression<Func<T, bool>> filtro) =>
        await Contexto.Set<T>().Where(filtro).ToListAsync();

    public async Task<T> AgregarAsync(T entidad)
    {
        Contexto.Set<T>().Add(entidad);
        await Contexto.SaveChangesAsync();
        return entidad;
    }

    public async Task ActualizarAsync(T entidad)
    {
        if (Contexto.Entry(entidad).State == EntityState.Detached)
            Contexto.Set<T>().Update(entidad);
        await Contexto.SaveChangesAsync();
    }
}
