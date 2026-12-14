namespace HappyChat.Domain.Users.Entities;

public class PasswordResetRequest
{
    // Identificação (1:1 com User)
    public long UserId { get; set; }                 // PK e FK pro User

    // Código atual
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }          // até quando o código vale
    public int Attempts { get; set; }                // tentativas erradas do código atual

    // Controle de envios (rate limiting por conta)
    public DateTime LastSentAt { get; set; }         // cooldown de 40s entre envios
    public int SendCount { get; set; }               // envios dentro da janela atual
    public DateTime WindowStartedAt { get; set; }    // início da janela de 1h
    public DateTime? BlockedUntil { get; set; }      // null = não bloqueado

    public User User { get; set; } = null!;          // navegação
}
