using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiciosEstudiantiles.Aplicacion.ServicioMedico;

namespace ServiciosEstudiantiles.Api.Controllers;

/// Trámite de nuevo ingreso al servicio médico (alumno).
[Route("api/servicio-medico/nuevo-ingreso")]
[Authorize(Roles = "Alumno")]
public class NuevoIngresoController : ApiControladorBase
{
    private readonly NuevoIngresoServicio _servicio;

    public NuevoIngresoController(NuevoIngresoServicio servicio)
    {
        _servicio = servicio;
    }

    [HttpPost]
    public async Task<ActionResult<TramiteNuevoIngresoDto>> Iniciar()
    {
        return Ok(await _servicio.IniciarAsync(Actual));
    }

    [HttpGet]
    public async Task<IActionResult> MiTramite()
    {
        var tramite = await _servicio.MiTramiteAsync(Actual);
        return tramite is null ? NoContent() : Ok(tramite);
    }
}

[Route("api/servicio-medico/valoraciones")]
[Authorize]
public class ValoracionesController : ApiControladorBase
{
    private readonly ValoracionServicio _servicio;

    public ValoracionesController(ValoracionServicio servicio)
    {
        _servicio = servicio;
    }

    [HttpGet("mias")]
    [Authorize(Roles = "Alumno")]
    public async Task<ActionResult<IReadOnlyList<ValoracionDto>>> Mias()
    {
        return Ok(await _servicio.MisValoracionesAsync(Actual));
    }

    [HttpPost]
    [Authorize(Roles = "PersonalMedico")]
    public async Task<ActionResult<ValoracionDto>> Cargar(
        CargarValoracionSolicitud solicitud)
    {
        return Ok(await _servicio.CargarAsync(Actual, solicitud));
    }

    [HttpPut("{valoracionId:int}")]
    [Authorize(Roles = "PersonalMedico")]
    public async Task<ActionResult<ValoracionDto>> Editar(
        int valoracionId,
        EditarValoracionSolicitud solicitud)
    {
        return Ok(await _servicio.EditarAsync(
            Actual,
            valoracionId,
            solicitud
        ));
    }

    [HttpGet("alumno/{alumnoId:int}")]
    [Authorize(Roles = "PersonalMedico")]
    public async Task<ActionResult<IReadOnlyList<ValoracionDto>>> PorAlumno(
        int alumnoId)
    {
        return Ok(await _servicio.PorAlumnoAsync(Actual, alumnoId));
    }
}

[Route("api/servicio-medico/expedientes")]
[Authorize(Roles = "PersonalMedico")]
public class ExpedientesController : ApiControladorBase
{
    private readonly ExpedienteServicio _servicio;

    public ExpedientesController(ExpedienteServicio servicio)
    {
        _servicio = servicio;
    }

    [HttpGet("{alumnoId:int}")]
    public async Task<ActionResult<ExpedienteDto>> Obtener(int alumnoId)
    {
        return Ok(await _servicio.ObtenerAsync(Actual, alumnoId));
    }

    [HttpPut("{alumnoId:int}")]
    public async Task<ActionResult<ExpedienteDto>> Guardar(
        int alumnoId,
        GuardarExpedienteSolicitud solicitud)
    {
        return Ok(await _servicio.GuardarAsync(
            Actual,
            alumnoId,
            solicitud
        ));
    }

    [HttpPost("{alumnoId:int}/consultas")]
    public async Task<ActionResult<ConsultaDto>> RegistrarConsulta(
        int alumnoId,
        RegistrarConsultaSolicitud solicitud)
    {
        return Ok(await _servicio.RegistrarConsultaAsync(
            Actual,
            alumnoId,
            solicitud
        ));
    }
}

[Route("api/servicio-medico")]
[Authorize(Roles = "PersonalMedico")]
public class AtencionesController : ApiControladorBase
{
    private readonly AtencionesServicio _servicio;

    public AtencionesController(AtencionesServicio servicio)
    {
        _servicio = servicio;
    }

    [HttpGet("primeros-auxilios")]
    public async Task<ActionResult<IReadOnlyList<PrimerosAuxiliosDto>>> ListarPrimerosAuxilios()
    {
        return Ok(await _servicio.ListarPrimerosAuxiliosAsync());
    }

    [HttpPost("primeros-auxilios")]
    public async Task<ActionResult<PrimerosAuxiliosDto>> RegistrarPrimerosAuxilios(
        RegistrarPrimerosAuxiliosSolicitud solicitud)
    {
        return Ok(await _servicio.RegistrarPrimerosAuxiliosAsync(
            Actual,
            solicitud
        ));
    }

    [HttpGet("urgencias")]
    public async Task<ActionResult<IReadOnlyList<UrgenciaDto>>> ListarUrgencias()
    {
        return Ok(await _servicio.ListarUrgenciasAsync());
    }

    [HttpPost("urgencias")]
    public async Task<ActionResult<UrgenciaDto>> RegistrarUrgencia(
        RegistrarUrgenciaSolicitud solicitud)
    {
        return Ok(await _servicio.RegistrarUrgenciaAsync(
            Actual,
            solicitud
        ));
    }
}

/// Consulta de urgencias del alumno autenticado.
[Route("api/servicio-medico/urgencias")]
[Authorize(Roles = "Alumno")]
public class UrgenciasAlumnoController : ApiControladorBase
{
    private readonly AtencionesServicio _servicio;

    public UrgenciasAlumnoController(AtencionesServicio servicio)
    {
        _servicio = servicio;
    }

    [HttpGet("mias")]
    public async Task<ActionResult<IReadOnlyList<UrgenciaDto>>> Mias()
    {
        return Ok(await _servicio.MisUrgenciasAsync(Actual));
    }
}

[Route("api/campanas")]
[Authorize]
public class CampanasController : ApiControladorBase
{
    private readonly CampanaServicio _servicio;

    public CampanasController(CampanaServicio servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CampanaDto>>> Vigentes()
    {
        return Ok(await _servicio.ListarVigentesAsync());
    }

    [HttpPost]
    [Authorize(Roles = "PersonalMedico")]
    public async Task<ActionResult<CampanaDto>> Crear(
        CrearCampanaSolicitud solicitud)
    {
        return Ok(await _servicio.CrearAsync(Actual, solicitud));
    }
}
