using System.ComponentModel.DataAnnotations;

namespace HappyChat.Application.Auth.DTOs;

/// <summary>Pedido de código para redefinir a senha.</summary>
public class ForgotPasswordRequest
{
    /// <summary>E-mail da conta.</summary>
    /// <example>maria@email.com</example>
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;
}
