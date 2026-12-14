using System.ComponentModel.DataAnnotations;

namespace HappyChat.Application.Auth.DTOs;

/// <summary>Troca da senha com o código recebido por e-mail.</summary>
public class ResetPasswordRequest
{
    /// <summary>E-mail da conta.</summary>
    /// <example>maria@email.com</example>
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Código de 6 dígitos recebido por e-mail.</summary>
    /// <example>042917</example>
    [Required]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "O código deve ter 6 dígitos.")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Nova senha de acesso.</summary>
    /// <example>novaSenh@Forte123</example>
    [Required]
    [StringLength(128, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;
}
