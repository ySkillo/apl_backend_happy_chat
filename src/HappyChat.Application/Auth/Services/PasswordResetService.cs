using HappyChat.Application.Auth.DTOs;
using HappyChat.Application.Auth.Interfaces;
using HappyChat.Application.Common.Interfaces;
using HappyChat.Application.Users.Interfaces;
using HappyChat.Domain.Users.Entities;
using HappyChat.Domain.Users.Exceptions;
using HappyChat.Domain.Users.Interfaces;

namespace HappyChat.Application.Auth.Services;

public class PasswordResetService : IPasswordResetService
{
    // Regras de negócio ficam aqui, não na entidade: mudar um limite não exige migration.
    private static readonly TimeSpan CodeValidity = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(40);
    private static readonly TimeSpan SendWindow = TimeSpan.FromHours(1);
    private static readonly TimeSpan BlockDuration = TimeSpan.FromHours(3);
    private const int MaxSendsPerWindow = 3;
    private const int MaxAttempts = 5;

    private readonly IUserRepository _userRepository;
    private readonly IPasswordResetRepository _resetRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IVerificationCodeService _codeService;
    private readonly IEmailNotifier _emailNotifier;

    public PasswordResetService(
        IUserRepository userRepository,
        IPasswordResetRepository resetRepository,
        IPasswordHasher passwordHasher,
        IVerificationCodeService codeService,
        IEmailNotifier emailNotifier)
    {
        _userRepository = userRepository;
        _resetRepository = resetRepository;
        _passwordHasher = passwordHasher;
        _codeService = codeService;
        _emailNotifier = emailNotifier;
    }

    public async Task RequestResetAsync(ForgotPasswordRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email);

        // E-mail inexistente ou conta inativa: sai em silêncio.
        // O controller responde a mesma mensagem em todos os casos.
        if (user is null || !user.IsActive)
            return;

        var now = DateTime.UtcNow;
        var reset = await _resetRepository.GetByUserIdAsync(user.Id)
                    ?? new PasswordResetRequest { UserId = user.Id, WindowStartedAt = now };

        // 1. Bloqueado (estourou o limite de envios): não envia.
        if (reset.BlockedUntil > now)
            return;

        // 2. Janela de 1h venceu: começa uma nova e zera a contagem.
        if (now - reset.WindowStartedAt >= SendWindow)
        {
            reset.WindowStartedAt = now;
            reset.SendCount = 0;
            reset.BlockedUntil = null;
        }

        // 3. Cooldown entre envios (num pedido novo, LastSentAt é DateTime.MinValue e passa direto).
        if (now - reset.LastSentAt < ResendCooldown)
            return;

        // 4. Gera um código novo; o anterior deixa de valer.
        var code = _codeService.Generate();
        reset.CodeHash = _codeService.Hash(CodeKey(user.Id), code);
        reset.ExpiresAt = now.Add(CodeValidity);
        reset.Attempts = 0; // seguro: a quantidade de códigos novos já é limitada pelo SendCount
        reset.LastSentAt = now;
        reset.SendCount++;

        // 5. Atingiu o limite da janela: bloqueia os próximos envios.
        if (reset.SendCount >= MaxSendsPerWindow)
            reset.BlockedUntil = now.Add(BlockDuration);

        // Salva antes de enviar: se o envio falhar, o envio ainda conta no limite.
        await _resetRepository.SaveAsync(reset);

        try
        {
            await _emailNotifier.SendPasswordResetCodeAsync(user.Email, user.Name, code);
        }
        catch (EmailDeliveryFailedException)
        {
            // Não propaga: um 503 só para e-mails cadastrados revelaria quem tem conta.
            // O EmailServiceClient já registra a falha no log.
        }
    }

    public async Task VerifyCodeAsync(VerifyResetCodeRequest request) =>
        await ValidateCodeAsync(request.Email, request.Code);

    public async Task ResetPasswordAsync(ResetPasswordRequest request)
    {
        // Valida de novo: o reset não confia que o front passou pelo verify antes.
        var user = await ValidateCodeAsync(request.Email, request.Code);

        // Consome o código ANTES de trocar a senha: se algo falhar no meio,
        // o pior caso é o usuário pedir outro código, nunca um código reutilizável.
        await _resetRepository.RemoveAsync(user.Id);
        await _userRepository.UpdatePasswordAsync(user.Id, _passwordHasher.Hash(request.NewPassword));
    }

    /// <summary>
    /// Regras comuns ao verify e ao reset. Devolve o usuário dono do código
    /// ou lança <see cref="InvalidPasswordResetCodeException"/>.
    /// </summary>
    private async Task<User> ValidateCodeAsync(string rawEmail, string code)
    {
        var email = rawEmail.Trim().ToLowerInvariant();
        var user = await _userRepository.GetByEmailAsync(email);

        // Todos os casos de falha geram a MESMA exceção, para não revelar se o e-mail existe,
        // se há pedido aberto, se expirou ou se as tentativas acabaram.
        if (user is null || !user.IsActive)
            throw new InvalidPasswordResetCodeException();

        var reset = await _resetRepository.GetByUserIdAsync(user.Id);
        var now = DateTime.UtcNow;

        if (reset is null
            || string.IsNullOrEmpty(reset.CodeHash)
            || reset.ExpiresAt < now
            || reset.Attempts >= MaxAttempts)
            throw new InvalidPasswordResetCodeException();

        if (!_codeService.Matches(CodeKey(user.Id), code, reset.CodeHash))
        {
            await _resetRepository.RegisterFailedAttemptAsync(user.Id);
            throw new InvalidPasswordResetCodeException();
        }

        return user;
    }

    // Prefixo "reset:" separa este código do código de cadastro (que usa o e-mail como chave).
    private static string CodeKey(long userId) => $"reset:{userId}";
}
