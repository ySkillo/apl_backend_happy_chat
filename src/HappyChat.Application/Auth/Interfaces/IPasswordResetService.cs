using HappyChat.Application.Auth.DTOs;

namespace HappyChat.Application.Auth.Interfaces;

public interface IPasswordResetService
{
    /// <summary>
    /// Envia um código de redefinição, se o e-mail existir e os limites de envio permitirem.
    /// Nunca indica se o e-mail existe.
    /// </summary>
    Task RequestResetAsync(ForgotPasswordRequest request);

    /// <summary>
    /// Confere o código sem consumi-lo (tela de código do front).
    /// Erros contam como tentativa, igual ao reset.
    /// </summary>
    Task VerifyCodeAsync(VerifyResetCodeRequest request);

    /// <summary>Confere o código de novo e troca a senha.</summary>
    Task ResetPasswordAsync(ResetPasswordRequest request);
}
