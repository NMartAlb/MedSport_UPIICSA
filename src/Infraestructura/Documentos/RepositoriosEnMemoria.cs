using ServiciosEstudiantiles.Aplicacion.Documentos;
using ServiciosEstudiantiles.Dominio.Documentos;
using ServiciosEstudiantiles.Infraestructura.Comun;

namespace ServiciosEstudiantiles.Infraestructura.Documentos;

public class TipoDocumentoRepositorioEnMemoria : RepositorioEnMemoria<TipoDocumento>, ITipoDocumentoRepositorio
{
    public TipoDocumentoRepositorioEnMemoria() : base(Semilla()) { }

    // Requisitos del cartel de actividades deportivas. El original se presenta además en persona para cotejo.
    private static IEnumerable<TipoDocumento> Semilla() => new[]
    {
        new TipoDocumento { Nombre = "Credencial vigente del IPN", Descripcion = "Foto o escaneo legible por ambos lados.", Contexto = ContextoTramite.Actividad },
        new TipoDocumento { Nombre = "Horario de clases (SAES)", Descripcion = "Comprobante de horario vigente descargado del SAES.", Contexto = ContextoTramite.Actividad },
        new TipoDocumento { Nombre = "Vigencia de derechos IMSS", Descripcion = "Constancia de vigencia de derechos vigente.", Contexto = ContextoTramite.Actividad },
        new TipoDocumento { Nombre = "Certificado médico vigente", Descripcion = "Certificado médico vigente. El original se presenta para cotejo en el Gimnasio UPIICSA.", Contexto = ContextoTramite.Actividad },
        new TipoDocumento { Nombre = "Certificado médico", Descripcion = "Certificado médico para el nuevo ingreso al servicio médico.", Contexto = ContextoTramite.NuevoIngresoMedico }
    };
}

public class DocumentoRepositorioEnMemoria : RepositorioEnMemoria<Documento>, IDocumentoRepositorio { }
