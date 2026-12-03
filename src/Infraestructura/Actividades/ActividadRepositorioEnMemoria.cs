using ServiciosEstudiantiles.Aplicacion.Actividades;
using ServiciosEstudiantiles.Dominio.Actividades;
using ServiciosEstudiantiles.Infraestructura.Comun;

namespace ServiciosEstudiantiles.Infraestructura.Actividades;

/// <summary>Actividades del cartel «Actividades Deportivas 2027-1». Son los mismos datos que db/02-datos-iniciales.sql.</summary>
public class ActividadRepositorioEnMemoria : RepositorioEnMemoria<Actividad>, IActividadRepositorio
{
    public ActividadRepositorioEnMemoria() : base(Semilla()) { }

    // CoachId = 2 es el coach de prueba (coach@ipn.mx). El resto queda sin cuenta ligada hasta que el administrador la asigne.
    // CupoMaximo = 30 es provisional: el cartel no indica el cupo.
    private static IEnumerable<Actividad> Semilla() => new[]
    {
        Crear("Básquetbol Nuevos Valores", "Lunes a viernes (horario por confirmar)", "Rodolfo Gutiérrez Martínez", null),
        Crear("Básquetbol Selecciones", "Lunes a viernes 09:00-12:00 · martes y jueves 14:00-16:00", "Marcos Bautista López", 2),
        Crear("Voleibol", "Selectivo femenil: lunes y miércoles 16:30-18:30, martes 18:30-20:00 · Selectivo varonil: lunes, miércoles y jueves 18:30-20:00 · Nuevos valores: martes y jueves 16:30-18:30", "Adán Consuelo Palma", null),
        Crear("Futbol Soccer Varonil", "Lunes a viernes 13:00-15:30 · martes, miércoles y jueves 11:00-13:00", "Baldomero Santiago Pedro", null),
        Crear("Futbol Soccer Femenil", "Lunes a viernes 13:00-15:30 · martes, miércoles y jueves 11:00-13:00", "Baldomero Santiago Pedro", null),
        Crear("Football Americano Varonil", "Lunes a viernes 09:00-11:00", "José Fabián García León", null),
        Crear("Football Americano Femenil", "Lunes a viernes 07:00-09:00", "Brandao Ramírez Feltrín", null),
        Crear("Tocho Flag", "Lunes a viernes 15:30-17:30", "Mario Josafat Piña Martínez", null),
        Crear("Natación", "Sábado y domingo 06:00-09:00", "Utopía Mixiuhca", null),
        Crear("Taekwondo", "Lunes a viernes: principiantes 14:00-15:30 · selectivos 15:30-17:00", "Alexis Jaciel Jacinto Reséndiz", 2),
        Crear("Karate Do", "Lunes a viernes 11:00-14:00", "Marcos Flores Cervantes", null),
        Crear("Lucha Olímpica", "Principiantes: lunes y miércoles 14:00-16:00 · Intermedios y avanzados: lunes a jueves 18:00-21:00", "Alejandro Gallardo Ocampo", null),
        Crear("Remo bajo techo", "Lunes a viernes 08:00-09:30, 09:30-11:00 y 15:00-18:00", "Daniel Jurado Acevedo", null),
        Crear("Fisicoconstructivismo", "Lunes a viernes: principiantes 15:00-17:00 · avanzados 17:00-19:00", "Oscar Osornio Esparza", null),
        Crear("Tenis", "Lunes a viernes: nuevo ingreso 09:00-10:00 · principiantes 10:00-12:00 · avanzados 12:00-14:00", "Oscar Castillo Ángeles", null),
        Crear("Atletismo", "Lunes a viernes 11:00-15:00 · sábado 08:00-12:00 (Zacatenco)", "Ignacio Rentería Jiménez", null),
        Crear("Acondicionamiento físico (con pesas)", "Lunes a viernes 08:00-15:00 y 15:00-21:00", "Manuel E. Vázquez Córdoba", null),
        Crear("Cardio", "Lunes a viernes 08:00-15:00", "Guillermo Aguilar Ruiz", null),
        Crear("E-Sports", "Lunes a viernes 10:00-14:00", "Marco Antonio Moya Pacheco", null),
        Crear("Animación (Cheerleading)", "Lunes a viernes 16:00-18:00", "Alejandro Cuadra Arellano", null),
        Crear("Escolta", "Martes y jueves 15:00-16:00", "Baldomero Santiago Pedro", null),
        Crear("Boxeo", "Lunes a viernes 11:00-15:00", "Hugo Hazael Barrera", null),
        Crear("Ajedrez", "Lunes, miércoles y viernes 13:00-15:00 · sábado 10:00-12:00", "Ignacio Rentería Jiménez", null)
    };

    private static Actividad Crear(string nombre, string horario, string instructor, int? coachId) => new()
    {
        Nombre = nombre,
        Tipo = TipoActividad.Deportiva,
        Horario = horario,
        InstructorNombre = instructor,
        CoachId = coachId,
        CupoMaximo = 30,
        TiposDocumentoRequeridos = new List<int> { 1, 2, 3, 4 }
    };
}
