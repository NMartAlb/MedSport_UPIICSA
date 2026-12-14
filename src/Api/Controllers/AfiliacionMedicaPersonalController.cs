using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiciosEstudiantiles.Aplicacion.ServicioMedico;

namespace ServiciosEstudiantiles.Api.Controllers;

[Route("api/servicio-medico/afiliaciones")]
[Authorize(Roles = "PersonalMedico")]
public class AfiliacionMedicaPersonalController : ApiControladorBase
{
    private readonly AfiliacionMedicaAlumnoServicio _servicio;

    public AfiliacionMedicaPersonalController(
        AfiliacionMedicaAlumnoServicio servicio)
    {
        _servicio = servicio;
    }

    [HttpGet("{alumnoId:int}")]
    public async Task<ActionResult<AfiliacionMedicaPersonalDto>> Obtener(
        int alumnoId)
    {
        return Ok(await _servicio.ObtenerParaPersonalMedicoAsync(
            Actual,
            alumnoId));
    }
}
