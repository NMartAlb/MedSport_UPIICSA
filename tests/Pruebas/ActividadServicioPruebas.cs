
using ServiciosEstudiantiles.Aplicacion.Actividades;
using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Dominio.Actividades;
using ServiciosEstudiantiles.Dominio.Comun;
using ServiciosEstudiantiles.Infraestructura.Actividades;
using ServiciosEstudiantiles.Infraestructura.Comun;
using ServiciosEstudiantiles.Infraestructura.Deportes;
using ServiciosEstudiantiles.Infraestructura.Documentos;
using ServiciosEstudiantiles.Infraestructura.Inscripciones;
using ServiciosEstudiantiles.Infraestructura.Persistencia;
using ServiciosEstudiantiles.Infraestructura.Usuarios;
using Xunit;

namespace ServiciosEstudiantiles.Pruebas;

public class ActividadServicioPruebas
{
    /// <summary>
    /// Repositorio vacío para las pruebas que asignan coaches.
    /// Evita que las actividades de la semilla interfieran
    /// con las pruebas de disponibilidad.
    /// </summary>
    private sealed class ActividadRepositorioVacio
        : RepositorioEnMemoria<Actividad>, IActividadRepositorio
    {
        public ActividadRepositorioVacio() : base()
        {
        }
    }

    private static ActividadServicio CrearServicio(
        IActividadRepositorio? actividades = null) =>
        new(
            actividades ?? new ActividadRepositorioEnMemoria(),
            new InscripcionRepositorioEnMemoria(),
            new UsuarioRepositorioEnMemoria(),
            new TipoDocumentoRepositorioEnMemoria(),
            new DeporteRepositorioEnMemoria(),
            new TransaccionEnMemoria());

    private static List<GuardarActividadHorarioSolicitud> HorariosPrueba() =>
        new()
        {
            new GuardarActividadHorarioSolicitud(
                "Lunes",
                null,
                new TimeOnly(10, 0),
                new TimeOnly(12, 0))
        };

    private static GuardarActividadSolicitud Solicitud(
        int deporteId = 1,
        int? coachId = null,
        string? deporteNuevo = null,
        string? instructorNombre = null) =>
        new(
            "Actividad de prueba",
            deporteId,
            "Lunes a viernes 10:00-12:00",
            20,
            new List<int>(),
            coachId,
            deporteNuevo,
            instructorNombre,
            coachId.HasValue ? HorariosPrueba() : null);

    private static ActividadServicio CrearServicioParaAsignacion() =>
        CrearServicio(new ActividadRepositorioVacio());

    [Fact]
    public async Task Estan_cargadas_las_23_actividades_deportivas_del_cartel()
    {
        var admin = new UsuarioActual(1, Rol.Administrador);

        var lista = await CrearServicio().ListarAsync(admin);

        Assert.Equal(23, lista.Count);

        Assert.All(lista, actividad =>
            Assert.False(string.IsNullOrWhiteSpace(actividad.Deporte)));
    }

    [Fact]
    public async Task El_catalogo_contiene_los_20_deportes()
    {
        var deportes = new DeporteRepositorioEnMemoria();

        var lista = await deportes.BuscarAsync(d => d.Activo);

        Assert.Equal(20, lista.Count);
    }

    [Fact]
    public async Task Un_coach_solo_consulta_sus_actividades()
    {
        var repositorio = new ActividadRepositorioEnMemoria();

        await repositorio.AgregarAsync(new Actividad
        {
            Nombre = "Actividad del coach 2",
            DeporteId = 1,
            Horario = "Lunes 10:00",
            CoachId = 2,
            CupoMaximo = 20
        });

        await repositorio.AgregarAsync(new Actividad
        {
            Nombre = "Actividad del coach 3",
            DeporteId = 1,
            Horario = "Martes 10:00",
            CoachId = 3,
            CupoMaximo = 20
        });

        var servicio = new ActividadServicio(
            repositorio,
            new InscripcionRepositorioEnMemoria(),
            new UsuarioRepositorioEnMemoria(),
            new TipoDocumentoRepositorioEnMemoria(),
            new DeporteRepositorioEnMemoria(),
            new TransaccionEnMemoria());

        var coach = new UsuarioActual(2, Rol.Coach);

        var lista = await servicio.ListarAsync(coach);

        Assert.NotEmpty(lista);

        Assert.All(lista, actividad =>
            Assert.Equal(2, actividad.CoachId));

        Assert.DoesNotContain(
            lista,
            actividad => actividad.Nombre == "Actividad del coach 3");
    }

    [Fact]
    public async Task Un_coach_solo_ve_actividades_asignadas_a_el()
    {
        var coach = new UsuarioActual(2, Rol.Coach);

        var lista = await CrearServicio().ListarAsync(coach);

        Assert.NotEmpty(lista);

        Assert.All(lista, actividad =>
            Assert.Equal(2, actividad.CoachId));
    }

    [Fact]
    public async Task Un_coach_no_puede_crear_actividades()
    {
        var coach = new UsuarioActual(2, Rol.Coach);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            CrearServicio().CrearAsync(
                coach,
                Solicitud(deporteId: 1)));
    }

    [Fact]
    public async Task Un_coach_no_puede_editar_actividades()
    {
        var coach = new UsuarioActual(2, Rol.Coach);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            CrearServicio().EditarAsync(
                coach,
                1,
                Solicitud(deporteId: 1)));
    }

    [Fact]
    public async Task Un_coach_no_puede_eliminar_actividades()
    {
        var coach = new UsuarioActual(2, Rol.Coach);

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            CrearServicio().EliminarAsync(
                coach,
                1));
    }

    [Fact]
    public async Task Un_administrador_puede_crear_actividad_sin_coach()
    {
        var admin = new UsuarioActual(1, Rol.Administrador);

        var actividad = await CrearServicio().CrearAsync(
            admin,
            Solicitud(deporteId: 1));

        Assert.Null(actividad.CoachId);
        Assert.Equal("Sin asignar", actividad.Coach);
        Assert.Equal("Básquetbol", actividad.Deporte);
    }

    [Fact]
    public async Task Administrador_puede_asignar_coach_sin_autorizacion_de_deporte()
    {
        var admin = new UsuarioActual(1, Rol.Administrador);

        var actividad = await CrearServicioParaAsignacion().CrearAsync(
            admin,
            Solicitud(deporteId: 2, coachId: 2));

        Assert.Equal(2, actividad.CoachId);
        Assert.NotEmpty(actividad.Horarios!);
    }

    [Fact]
    public async Task Administrador_puede_asignar_coach_activo()
    {
        var admin = new UsuarioActual(1, Rol.Administrador);

        var actividad = await CrearServicioParaAsignacion().CrearAsync(
            admin,
            Solicitud(deporteId: 5, coachId: 2));

        Assert.Equal(2, actividad.CoachId);
        Assert.Equal("Taekwondo", actividad.Deporte);
        Assert.NotEmpty(actividad.Horarios!);
    }

    [Fact]
    public async Task Administrador_puede_crear_deporte_nuevo_y_actividad_sin_coach()
    {
        var admin = new UsuarioActual(1, Rol.Administrador);

        var actividad = await CrearServicio().CrearAsync(
            admin,
            Solicitud(
                deporteId: 0,
                deporteNuevo: "Escalada deportiva"));

        Assert.Equal("Escalada deportiva", actividad.Deporte);
        Assert.Null(actividad.CoachId);
        Assert.Equal("Sin asignar", actividad.Coach);
    }

    [Fact]
    public async Task Administrador_puede_crear_deporte_nuevo_y_asignar_coach()
    {
        var admin = new UsuarioActual(1, Rol.Administrador);

        var actividad = await CrearServicioParaAsignacion().CrearAsync(
            admin,
            Solicitud(
                deporteId: 0,
                coachId: 2,
                deporteNuevo: "Escalada deportiva"));

        Assert.Equal("Escalada deportiva", actividad.Deporte);
        Assert.Equal(2, actividad.CoachId);
        Assert.NotEmpty(actividad.Horarios!);
    }

    [Fact]
    public async Task Instructor_y_coach_se_guardan_de_forma_independiente()
    {
        var admin = new UsuarioActual(1, Rol.Administrador);

        var actividad = await CrearServicioParaAsignacion().CrearAsync(
            admin,
            Solicitud(
                deporteId: 1,
                coachId: 2,
                instructorNombre: "Instructor externo"));

        Assert.Equal(2, actividad.CoachId);
        Assert.Equal("Instructor externo", actividad.Instructor);
        Assert.NotEqual("Instructor externo", actividad.Coach);
        Assert.NotEmpty(actividad.Horarios!);
    }

    [Fact]
    public async Task No_se_puede_registrar_un_deporte_que_ya_existe()
    {
        var admin = new UsuarioActual(1, Rol.Administrador);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            CrearServicio().CrearAsync(
                admin,
                Solicitud(
                    deporteId: 0,
                    deporteNuevo: "  básquetbol  ")));
    }
}
