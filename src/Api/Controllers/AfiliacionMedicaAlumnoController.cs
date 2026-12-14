using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiciosEstudiantiles.Aplicacion.ServicioMedico;

namespace ServiciosEstudiantiles.Api.Controllers;

[Route("api/alumnos/mi-afiliacion-medica")]
[Authorize(Roles = "Alumno")]
public class AfiliacionMedicaAlumnoController : ApiControladorBase
{
    private readonly AfiliacionMedicaAlumnoServicio _servicio;

    public AfiliacionMedicaAlumnoController(
        AfiliacionMedicaAlumnoServicio servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<MiAfiliacionMedicaDto>> Obtener()
    {
        return Ok(await _servicio.MiAfiliacionAsync(Actual));
    }

    [HttpPut]
    public async Task<ActionResult<MiAfiliacionMedicaDto>> Guardar(
        [FromBody] GuardarMiAfiliacionMedicaSolicitud solicitud)
    {
        return Ok(await _servicio.GuardarMiAfiliacionAsync(
            Actual,
            solicitud));
    }
}
