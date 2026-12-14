using ServiciosEstudiantiles.Aplicacion.Documentos;
using ServiciosEstudiantiles.Dominio.Documentos;
using ServiciosEstudiantiles.Infraestructura.Comun;

namespace ServiciosEstudiantiles.Infraestructura.Documentos;

public class TipoDocumentoRepositorioEnMemoria
    : RepositorioEnMemoria<TipoDocumento>, ITipoDocumentoRepositorio
{
    public TipoDocumentoRepositorioEnMemoria() : base(Semilla()) { }

    private static IEnumerable<TipoDocumento> Semilla() => new[]
    {
        new TipoDocumento
        {
            Nombre = "Credencial vigente del IPN",
            Descripcion = "Foto o escaneo legible por ambos lados.",
            Contexto = ContextoTramite.Actividad
        },
        new TipoDocumento
        {
            Nombre = "Horario de clases (SAES)",
            Descripcion = "Comprobante de horario vigente descargado del SAES.",
            Contexto = ContextoTramite.Actividad
        },
        new TipoDocumento
        {
            Nombre = "Vigencia de derechos IMSS",
            Descripcion = "Constancia de vigencia de derechos vigente.",
            Contexto = ContextoTramite.Actividad
        },
        new TipoDocumento
        {
            Nombre = "Certificado médico vigente",
            Descripcion = "Certificado médico vigente. El original se presenta para cotejo en el Gimnasio UPIICSA.",
            Contexto = ContextoTramite.Actividad
        },
        new TipoDocumento
        {
            Nombre = "Certificado médico",
            Descripcion = "Certificado médico para el nuevo ingreso al servicio médico.",
            Contexto = ContextoTramite.NuevoIngresoMedico
        },
        new TipoDocumento
        {
            Nombre = "Constancia de vigencia de derechos IMSS",
            Descripcion = "Constancia vigente de vigencia de derechos del IMSS para el expediente de afiliación médica.",
            Contexto = ContextoTramite.AfiliacionMedica
        }
    };
}

public class DocumentoRepositorioEnMemoria
    : RepositorioEnMemoria<Documento>, IDocumentoRepositorio
{
}