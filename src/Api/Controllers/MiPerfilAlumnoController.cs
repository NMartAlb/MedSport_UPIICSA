
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiciosEstudiantiles.Aplicacion.Usuarios;

namespace ServiciosEstudiantiles.Api.Controllers;

[Route("api/alumnos/mi-perfil")]
[Authorize(Roles = "Alumno")]
public class MiPerfilAlumnoController : ApiControladorBase
{
    private readonly PerfilAlumnoServicio _servicio;

    public MiPerfilAlumnoController(PerfilAlumnoServicio servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<PerfilAlumnoDto>> Obtener()
    {
        return Ok(await _servicio.ObtenerAsync(Actual));
    }

    [HttpPut]
    public async Task<ActionResult<PerfilAlumnoDto>> Completar(
        [FromBody] CompletarPerfilAlumnoSolicitud solicitud)
    {
        return Ok(await _servicio.CompletarAsync(Actual, solicitud));
    }
}
