
using ServiciosEstudiantiles.Aplicacion.Actividades;
using ServiciosEstudiantiles.Aplicacion.Auth;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Dominio.Comun;
using ServiciosEstudiantiles.Dominio.Deportes;

namespace ServiciosEstudiantiles.Aplicacion.Deportes;

public record DeporteDto(int Id, string Nombre);

public record CoachDeporteDto(
    int CoachId,
    string Coach,
    IReadOnlyList<DeporteDto> Deportes);

public class CoachDeporteServicio
{
    private readonly IDeporteRepositorio _deportes;
    private readonly ICoachDeporteRepositorio _coachDeportes;
    private readonly IUsuarioRepositorio _usuarios;
    private readonly IActividadRepositorio _actividades;

    public CoachDeporteServicio(
        IDeporteRepositorio deportes,
        ICoachDeporteRepositorio coachDeportes,
        IUsuarioRepositorio usuarios,
        IActividadRepositorio actividades)
    {
        _deportes = deportes;
        _coachDeportes = coachDeportes;
        _usuarios = usuarios;
        _actividades = actividades;
    }

    public async Task<IReadOnlyList<DeporteDto>> ListarDeportesAsync()
    {
        var deportes = await _deportes.BuscarAsync(d => d.Activo);

        return deportes
            .OrderBy(d => d.Nombre)
            .Select(d => new DeporteDto(d.Id, d.Nombre))
            .ToList();
    }


public async Task<IReadOnlyList<CoachDeporteDto>> ListarCoachesAsync()
{
    var coaches = await _usuarios.BuscarAsync(u =>
        u.Rol == Rol.Coach && u.Activo);

    var deportes = await _deportes.BuscarAsync(d => d.Activo);

    var autorizaciones = await _coachDeportes.BuscarAsync(a => a.Activa);

    return coaches
        .Select(coach =>
        {
            var ids = autorizaciones
                .Where(a => a.CoachId == coach.Id)
                .Select(a => a.DeporteId)
                .ToHashSet();

            var asignados = deportes
                .Where(d => ids.Contains(d.Id))
                .OrderBy(d => d.Nombre)
                .Select(d => new DeporteDto(d.Id, d.Nombre))
                .ToList();

            return new CoachDeporteDto(
                coach.Id,
                coach.NombreCompleto,
                asignados);
        })
        .Where(coach => coach.Deportes.Count > 0)
        .OrderBy(coach => coach.Coach)
        .ToList();
}


    public async Task<IReadOnlyList<DeporteDto>> ListarMisDeportesAsync(
        UsuarioActual quien)
    {
        if (quien.Rol != Rol.Coach)
        {
            throw new AccesoDenegadoException(
                "Esta consulta es exclusiva para coaches.");
        }

        var autorizaciones = await _coachDeportes.BuscarAsync(a =>
            a.CoachId == quien.Id && a.Activa);

        var ids = autorizaciones
            .Select(a => a.DeporteId)
            .ToHashSet();

        var deportes = await _deportes.BuscarAsync(d =>
            d.Activo && ids.Contains(d.Id));

        return deportes
            .OrderBy(d => d.Nombre)
            .Select(d => new DeporteDto(d.Id, d.Nombre))
            .ToList();
    }

    public async Task AutorizarAsync(int coachId, int deporteId)
    {
        var coach = await _usuarios.ObtenerAsync(coachId);

        if (coach is null ||
            coach.Rol != Rol.Coach ||
            !coach.Activo)
        {
            throw new ReglaNegocioException(
                "El coach indicado no existe o está inactivo.");
        }

        var deporte = await _deportes.ObtenerAsync(deporteId);

        if (deporte is null || !deporte.Activo)
        {
            throw new ReglaNegocioException(
                "El deporte indicado no existe o está inactivo.");
        }

        var existentes = await _coachDeportes.BuscarAsync(a =>
            a.CoachId == coachId &&
            a.DeporteId == deporteId);

        var autorizacion = existentes.FirstOrDefault();

        if (autorizacion is not null)
        {
            if (autorizacion.Activa)
            {
                throw new ReglaNegocioException(
                    "El coach ya tiene autorización para este deporte.");
            }

            autorizacion.Activa = true;
            await _coachDeportes.ActualizarAsync(autorizacion);
            return;
        }

        await _coachDeportes.AgregarAsync(new CoachDeporte
        {
            CoachId = coachId,
            DeporteId = deporteId,
            Activa = true
        });
    }

    public async Task RetirarAsync(int coachId, int deporteId)
    {
        var autorizaciones = await _coachDeportes.BuscarAsync(a =>
            a.CoachId == coachId &&
            a.DeporteId == deporteId &&
            a.Activa);

        var autorizacion = autorizaciones.FirstOrDefault();

        if (autorizacion is null)
        {
            throw new NoEncontradoException(
                "No existe una autorización activa para ese coach y deporte.");
        }

        var actividadesAsignadas = await _actividades.BuscarAsync(a =>
            a.Activa &&
            a.CoachId == coachId &&
            a.DeporteId == deporteId);

        if (actividadesAsignadas.Count > 0)
        {
            throw new ReglaNegocioException(
                "No se puede retirar esta autorización porque el coach " +
                "tiene actividades activas asignadas en ese deporte. " +
                "Reasigna las actividades o déjalas sin coach primero.");
        }

        autorizacion.Activa = false;

        await _coachDeportes.ActualizarAsync(autorizacion);
    }
}
