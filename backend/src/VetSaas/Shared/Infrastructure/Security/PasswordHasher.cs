namespace VetSaas.Shared.Infrastructure.Security;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
    /// <summary>Gasta el mismo tiempo que una verificación real: evita revelar por tiempo si una cuenta existe.</summary>
    void VerifyDummy(string password);
}

/// <summary>BCrypt con factor 12 (ADR 0003).</summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    public const int WorkFactor = 12;
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("dummy-password-for-timing", WorkFactor);

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string hash)
    {
        try { return BCrypt.Net.BCrypt.Verify(password, hash); }
        catch (BCrypt.Net.SaltParseException) { return false; }
    }

    public void VerifyDummy(string password) => BCrypt.Net.BCrypt.Verify(password, DummyHash);
}
