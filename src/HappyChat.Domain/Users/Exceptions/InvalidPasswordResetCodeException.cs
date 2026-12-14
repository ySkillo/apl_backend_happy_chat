using HappyChat.Domain.Common;

namespace HappyChat.Domain.Users.Exceptions;

public class InvalidPasswordResetCodeException : DomainException
{
    // Mensagem genérica de propósito: cobre código errado, expirado, tentativas esgotadas
    // e e-mail inexistente, sem revelar qual foi o caso.
    public InvalidPasswordResetCodeException()
        : base("Código inválido ou expirado. Solicite um novo código.") { }
}
