using System.Security.Cryptography;
using System.Text;
using ServiciosEstudiantiles.Aplicacion.ServicioMedico;
using ServiciosEstudiantiles.Infraestructura.Archivos;

namespace ServiciosEstudiantiles.Infraestructura.Seguridad;

public sealed class ProtectorDatoSensibleAesGcm
    : IProtectorDatoSensible
{
    private const int TamanoNonce = 12;
    private const int TamanoEtiqueta = 16;

    private static readonly byte[] Contexto =
        Encoding.UTF8.GetBytes(
            "MedSport:AfiliacionMedica:NSS:v1");

    private readonly byte[] _clave;

    public ProtectorDatoSensibleAesGcm(
        OpcionesAlmacenamiento opciones)
    {
        if (opciones.ClaveCifrado is null ||
            opciones.ClaveCifrado.Length != 32)
        {
            throw new ArgumentException(
                "La clave de cifrado debe tener 32 bytes.");
        }

        _clave = opciones.ClaveCifrado;
    }

    public string Cifrar(string valor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(valor);

        byte[] nonce = RandomNumberGenerator.GetBytes(TamanoNonce);
        byte[] textoPlano = Encoding.UTF8.GetBytes(valor);
        byte[] cifrado = new byte[textoPlano.Length];
        byte[] etiqueta = new byte[TamanoEtiqueta];

        using (var aes = new AesGcm(_clave, TamanoEtiqueta))
        {
            aes.Encrypt(
                nonce,
                textoPlano,
                cifrado,
                etiqueta,
                Contexto);
        }

        byte[] resultado = new byte[
            TamanoNonce + TamanoEtiqueta + cifrado.Length];

        Buffer.BlockCopy(
            nonce, 0, resultado, 0, TamanoNonce);

        Buffer.BlockCopy(
            etiqueta, 0, resultado, TamanoNonce, TamanoEtiqueta);

        Buffer.BlockCopy(
            cifrado, 0, resultado,
            TamanoNonce + TamanoEtiqueta,
            cifrado.Length);

        CryptographicOperations.ZeroMemory(textoPlano);

        return Convert.ToBase64String(resultado);
    }

    public string Descifrar(string valorCifrado)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(valorCifrado);

        byte[] datos;

        try
        {
            datos = Convert.FromBase64String(valorCifrado);
        }
        catch (FormatException ex)
        {
            throw new CryptographicException(
                "El dato cifrado tiene un formato inválido.", ex);
        }

        if (datos.Length < TamanoNonce + TamanoEtiqueta)
        {
            throw new CryptographicException(
                "El dato cifrado está incompleto.");
        }

        byte[] nonce = datos.AsSpan(0, TamanoNonce).ToArray();

        byte[] etiqueta = datos.AsSpan(
            TamanoNonce, TamanoEtiqueta).ToArray();

        byte[] cifrado = datos.AsSpan(
            TamanoNonce + TamanoEtiqueta).ToArray();

        byte[] textoPlano = new byte[cifrado.Length];

        try
        {
            using var aes = new AesGcm(_clave, TamanoEtiqueta);

            aes.Decrypt(
                nonce,
                cifrado,
                etiqueta,
                textoPlano,
                Contexto);

            return Encoding.UTF8.GetString(textoPlano);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(textoPlano);
        }
    }
}
