using ServiciosEstudiantiles.Aplicacion.Comun;
using ServiciosEstudiantiles.Aplicacion.ServicioMedico;
using ServiciosEstudiantiles.Dominio.Comun;
using ServiciosEstudiantiles.Dominio.Usuarios;
using ServiciosEstudiantiles.Dominio.ServicioMedico;
using ServiciosEstudiantiles.Infraestructura.Archivos;
using ServiciosEstudiantiles.Infraestructura.Comun;
using ServiciosEstudiantiles.Infraestructura.Persistencia;
using ServiciosEstudiantiles.Infraestructura.ServicioMedico;
using ServiciosEstudiantiles.Infraestructura.Seguridad;
using ServiciosEstudiantiles.Infraestructura.Usuarios;
using Xunit;

namespace ServiciosEstudiantiles.Pruebas;

public class AfiliacionMedicaAlumnoPruebas
{
    private const string NssPrueba = "12345678901";

    private static ProtectorDatoSensibleAesGcm CrearProtector()
    {
        var clavePrueba = Enumerable
            .Range(0, 32)
            .Select(i => (byte)i)
            .ToArray();

        return new ProtectorDatoSensibleAesGcm(
            new OpcionesAlmacenamiento(
                Path.GetTempPath(),
                clavePrueba));
    }

    private static async Task<(
        AfiliacionMedicaAlumnoServicio Servicio,
        UsuarioRepositorioEnMemoria Usuarios,
        AfiliacionMedicaAlumnoRepositorioEnMemoria Afiliaciones,
        int AlumnoId)> PrepararAsync()
    {
        var usuarios = new UsuarioRepositorioEnMemoria();

        var alumno = await usuarios.AgregarAsync(new Usuario
        {
            Correo = "alumno.prueba@ipn.mx",
            NombreCompleto = "Alumno de prueba",
            Rol = Rol.Alumno
        });

        var afiliaciones =
            new AfiliacionMedicaAlumnoRepositorioEnMemoria();

        var servicio = new AfiliacionMedicaAlumnoServicio(
            afiliaciones,
            usuarios,
            CrearProtector(),
            new TransaccionEnMemoria(),
            TimeProvider.System);

        return (
            servicio,
            usuarios,
            afiliaciones,
            alumno.Id);
    }

    private static GuardarMiAfiliacionMedicaSolicitud SolicitudValida(
        string? nss = NssPrueba)
    {
        return new GuardarMiAfiliacionMedicaSolicitud(
            "IMSS",
            nss,
            "UMF 15",
            "Contacto de prueba",
            "Madre",
            "5512345678");
    }

    [Fact]
    public void Protector_cifra_y_descifra_correctamente()
    {
        var protector = CrearProtector();

        var cifrado = protector.Cifrar(NssPrueba);

        Assert.NotEqual(NssPrueba, cifrado);
        Assert.Equal(
            NssPrueba,
            protector.Descifrar(cifrado));
    }

    [Fact]
    public void Protector_genera_cifrados_diferentes_para_el_mismo_valor()
    {
        var protector = CrearProtector();

        var primero = protector.Cifrar(NssPrueba);
        var segundo = protector.Cifrar(NssPrueba);

        Assert.NotEqual(primero, segundo);

        Assert.Equal(NssPrueba, protector.Descifrar(primero));
        Assert.Equal(NssPrueba, protector.Descifrar(segundo));
    }

    [Fact]
    public async Task Alumno_solo_recibe_el_NSS_enmascarado()
    {
        var (servicio, _, afiliaciones, alumnoId) =
            await PrepararAsync();

        await servicio.GuardarMiAfiliacionAsync(
            new UsuarioActual(alumnoId, Rol.Alumno),
            SolicitudValida());

        var respuesta = await servicio.MiAfiliacionAsync(
            new UsuarioActual(alumnoId, Rol.Alumno));

        var registro = Assert.Single(
            await afiliaciones.ListarAsync());

        Assert.True(respuesta.Completo);
        Assert.True(respuesta.TieneNss);
        Assert.Equal("*******8901", respuesta.NssEnmascarado);

        // El NSS no debe almacenarse en texto plano.
        Assert.NotEqual(NssPrueba, registro.NssCifrado);
        Assert.DoesNotContain(
            NssPrueba,
            registro.NssCifrado);
    }

    [Fact]
    public async Task Personal_medico_puede_consultar_el_NSS_completo()
    {
        var (servicio, _, _, alumnoId) =
            await PrepararAsync();

        await servicio.GuardarMiAfiliacionAsync(
            new UsuarioActual(alumnoId, Rol.Alumno),
            SolicitudValida());

        var respuesta =
            await servicio.ObtenerParaPersonalMedicoAsync(
                new UsuarioActual(3, Rol.PersonalMedico),
                alumnoId);

        Assert.Equal(alumnoId, respuesta.AlumnoId);
        Assert.Equal(NssPrueba, respuesta.Nss);
        Assert.Equal("IMSS", respuesta.Institucion);
    }

    [Fact]
    public async Task Coach_no_puede_consultar_datos_completos_de_afiliacion()
    {
        var (servicio, _, _, alumnoId) =
            await PrepararAsync();

        await servicio.GuardarMiAfiliacionAsync(
            new UsuarioActual(alumnoId, Rol.Alumno),
            SolicitudValida());

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => servicio.ObtenerParaPersonalMedicoAsync(
                new UsuarioActual(2, Rol.Coach),
                alumnoId));
    }

    [Fact]
    public async Task Personal_medico_no_puede_modificar_afiliacion_del_alumno()
    {
        var (servicio, _, afiliaciones, alumnoId) =
            await PrepararAsync();

        await servicio.GuardarMiAfiliacionAsync(
            new UsuarioActual(alumnoId, Rol.Alumno),
            SolicitudValida());

        var error = await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => servicio.GuardarMiAfiliacionAsync(
                new UsuarioActual(3, Rol.PersonalMedico),
                SolicitudValida("98765432109")));

        var registro = Assert.Single(
            await afiliaciones.ListarAsync());

        Assert.NotEqual("98765432109",
            CrearProtector().Descifrar(registro.NssCifrado!));

        Assert.Contains("Solo los alumnos", error.Message);
    }

    [Fact]
    public async Task Alumno_no_puede_usar_el_endpoint_de_consulta_medica()
    {
        var (servicio, _, _, alumnoId) =
            await PrepararAsync();

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => servicio.ObtenerParaPersonalMedicoAsync(
                new UsuarioActual(alumnoId, Rol.Alumno),
                alumnoId));
    }

    [Fact]
    public async Task Alumno_inactivo_no_puede_consultar_su_afiliacion()
    {
        var (servicio, usuarios, _, alumnoId) =
            await PrepararAsync();

        var alumno = await usuarios.ObtenerAsync(alumnoId);
        Assert.NotNull(alumno);

        alumno.Activo = false;
        await usuarios.ActualizarAsync(alumno);

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => servicio.MiAfiliacionAsync(
                new UsuarioActual(alumnoId, Rol.Alumno)));
    }

    [Fact]
    public async Task NSS_nulo_conserva_el_registro_anterior()
    {
        var (servicio, _, afiliaciones, alumnoId) =
            await PrepararAsync();

        var usuarioActual = new UsuarioActual(
            alumnoId,
            Rol.Alumno);

        await servicio.GuardarMiAfiliacionAsync(
            usuarioActual,
            SolicitudValida());

        await servicio.GuardarMiAfiliacionAsync(
            usuarioActual,
            SolicitudValida(null));

        var registro = Assert.Single(
            await afiliaciones.ListarAsync());

        Assert.Equal(
            NssPrueba,
            CrearProtector().Descifrar(registro.NssCifrado!));
    }
}
