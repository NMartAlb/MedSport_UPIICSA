namespace ServiciosEstudiantiles.Aplicacion.ServicioMedico;

/// <summary>
/// Cifra y descifra información personal sensible.
/// </summary>
public interface IProtectorDatoSensible
{
    string Cifrar(string valor);

    string Descifrar(string valorCifrado);
}