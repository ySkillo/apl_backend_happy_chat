using HappyChat.Domain.Users.Entities;

namespace HappyChat.Domain.Users.Interfaces;

public interface IPasswordResetRepository
{
    Task<PasswordResetRequest?> GetByUserIdAsync(long userId);

    /// <summary>Salva o pedido; se já existir um para o usuário, sobrescreve.</summary>
    Task SaveAsync(PasswordResetRequest request);

    /// <summary>Soma 1 nas tentativas de forma atômica e devolve o total.</summary>
    Task<int> RegisterFailedAttemptAsync(long userId);

    Task RemoveAsync(long userId);
}
