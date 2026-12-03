using ServiciosEstudiantiles.Aplicacion.Actividades;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Dominio.Actividades;
using ServiciosEstudiantiles.Dominio.Comun;
using ServiciosEstudiantiles.Infraestructura.Actividades;
using ServiciosEstudiantiles.Infraestructura.Documentos;
using ServiciosEstudiantiles.Infraestructura.Inscripciones;
using ServiciosEstudiantiles.Infraestructura.Usuarios;
using Xunit;

namespace ServiciosEstudiantiles.Pruebas;

public class ActividadServicioPruebas
{
    private static ActividadServicio CrearServicio() =>
        new(new ActividadRepositorioEnMemoria(), new InscripcionRepositorioEnMemoria(),
            new UsuarioRepositorioEnMemoria(), new TipoDocumentoRepositorioEnMemoria());

    private static GuardarActividadSolicitud Solicitud(TipoActividad tipo) =>
        new("Actividad de prueba", tipo, "Lunes a viernes 10:00-12:00", 20, new List<int>(), null);

    [Fact]
    public async Task Estan_cargadas_las_23_actividades_deportivas_del_cartel()
    {
        var lista = await CrearServicio().ListarAsync(null);
        Assert.Equal(23, lista.Count);
        Assert.All(lista, a => Assert.Equal("Deportiva", a.Tipo));
    }

    [Fact]
    public async Task Un_coach_no_puede_crear_actividades_culturales()
    {
        var coach = new UsuarioActual(2, Rol.Coach);
        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            CrearServicio().CrearAsync(coach, Solicitud(TipoActividad.Cultural)));
    }

    [Fact]
    public async Task Un_coach_que_crea_una_actividad_deportiva_queda_como_responsable()
    {
        var coach = new UsuarioActual(2, Rol.Coach);
        var actividad = await CrearServicio().CrearAsync(coach, Solicitud(TipoActividad.Deportiva));
        Assert.Equal(2, actividad.CoachId);
    }

    [Fact]
    public async Task El_administrador_puede_crear_una_actividad_sin_coach_asignado()
    {
        var admin = new UsuarioActual(1, Rol.Administrador);
        var actividad = await CrearServicio().CrearAsync(admin, Solicitud(TipoActividad.Deportiva));
        Assert.Null(actividad.CoachId);
        Assert.Equal("Sin asignar", actividad.Coach);
    }
}
