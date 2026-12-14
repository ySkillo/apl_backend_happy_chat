namespace HappyChat.Application.Common.Interfaces;

/// <summary>
/// Gera e confere códigos numéricos de 6 dígitos enviados por e-mail
/// (confirmação de cadastro, redefinição de senha...).
/// </summary>
public interface IVerificationCodeService
{
    /// <summary>Gera um código aleatório de 6 dígitos (ex.: "042917").</summary>
    string Generate();

    /// <summary>
    /// Gera o hash do código. O <paramref name="key"/> amarra o código a um dono
    /// (ex.: o e-mail no cadastro), para o mesmo código não valer para outra pessoa.
    /// </summary>
    string Hash(string key, string code);

    /// <summary>Compara o código com o hash salvo em tempo constante.</summary>
    bool Matches(string key, string code, string expectedHash);
}
