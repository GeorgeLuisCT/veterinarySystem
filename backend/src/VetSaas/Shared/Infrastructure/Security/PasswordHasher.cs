using System.Security.Cryptography;
using System.Text;

namespace VetSaas.Shared.Infrastructure.Security;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
    /// <summary>True si el hash guardado es de un esquema anterior y conviene volver a guardarlo con <see cref="Hash"/>.</summary>
    bool NeedsRehash(string hash);
    /// <summary>Gasta el mismo tiempo que una verificación real: evita revelar por tiempo si una cuenta existe.</summary>
    void VerifyDummy(string password);
}

/// <summary>
/// Único punto de hash de contraseñas (ADR 0003 §1): BCrypt factor 12 aplicado a <c>base64(SHA-256(contraseña UTF-8))</c>,
/// guardado con el prefijo <c>$bcrypt-sha256$</c>. El SHA-256 previo evita el corte de BCrypt a 72 bytes, así cuentan los
/// 128 caracteres permitidos. Un hash <c>$2…</c> sin prefijo (BCrypt directo, esquema anterior) se sigue aceptando y
/// <see cref="NeedsRehash"/> avisa para volver a guardarlo al iniciar sesión.
/// </summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    public const int WorkFactor = 12;
    public const string Prefix = "$bcrypt-sha256$";
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword(PreHash("dummy-password-for-timing"), WorkFactor);

    private static string PreHash(string password) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(password)));

    public string Hash(string password) => Prefix + BCrypt.Net.BCrypt.HashPassword(PreHash(password), WorkFactor);

    public bool Verify(string password, string hash)
    {
        if (string.IsNullOrEmpty(hash)) return false;
        try
        {
            if (hash.StartsWith(Prefix, StringComparison.Ordinal))
                return BCrypt.Net.BCrypt.Verify(PreHash(password), hash[Prefix.Length..]);
            if (hash.StartsWith("$2", StringComparison.Ordinal))
                return BCrypt.Net.BCrypt.Verify(password, hash);
            return false;
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }

    public bool NeedsRehash(string hash)
    {
        if (!hash.StartsWith(Prefix, StringComparison.Ordinal)) return true;
        try { return BCrypt.Net.BCrypt.PasswordNeedsRehash(hash[Prefix.Length..], WorkFactor); }
        catch (BCrypt.Net.SaltParseException) { return true; }
    }

    public void VerifyDummy(string password) => BCrypt.Net.BCrypt.Verify(PreHash(password), DummyHash);
}
