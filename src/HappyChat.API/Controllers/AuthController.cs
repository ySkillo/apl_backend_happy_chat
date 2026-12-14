using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HappyChat.Application.Auth.DTOs;
using HappyChat.Application.Auth.Interfaces;
using HappyChat.Application.Users.DTOs;
using HappyChat.Application.Users.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HappyChat.API.Controllers;

/// <summary>Autenticação e identificação do usuário logado.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IUserService _userService;
    private readonly IPasswordResetService _passwordResetService;

    public AuthController(
        IAuthService authService,
        IUserService userService,
        IPasswordResetService passwordResetService)
    {
        _authService = authService;
        _userService = userService;
        _passwordResetService = passwordResetService;
    }

    /// <summary>Autentica o usuário e devolve um token JWT.</summary>
    /// <remarks>
    /// Use o valor de <c>accessToken</c> no header <c>Authorization: Bearer {token}</c>
    /// para acessar os endpoints protegidos. No Swagger, cole o token no botão
    /// <b>Authorize</b> (sem o prefixo "Bearer ").
    /// </remarks>
    /// <param name="request">E-mail e senha do usuário.</param>
    /// <response code="200">Login realizado: token JWT, data de expiração e dados do usuário.</response>
    /// <response code="400">Dados inválidos (campo obrigatório ausente ou formato incorreto).</response>
    /// <response code="401">E-mail ou senha inválidos, ou conta inativa.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var response = await _authService.LoginAsync(request);
        return Ok(response);
    }

    /// <summary>Devolve o usuário dono do token enviado.</summary>
    /// <remarks>
    /// Útil para o front recuperar os dados do usuário logado a partir do token,
    /// por exemplo ao reabrir o app. Requer token JWT válido.
    /// </remarks>
    /// <response code="200">Dados do usuário autenticado.</response>
    /// <response code="401">Token ausente, inválido ou expirado, ou usuário do token não existe mais.</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> Me()
    {
        if (!TryGetUserId(out var id))
            return Unauthorized();

        var user = await _userService.GetByIdAsync(id);
        return user is null ? Unauthorized() : Ok(user);
    }

    /// <summary>Encerra a sessão do usuário logado.</summary>
    /// <remarks>
    /// Marca o usuário como offline (<c>isOnline = false</c>). O front deve descartar o token;
    /// ele continua tecnicamente válido até expirar. Requer token JWT válido.
    /// </remarks>
    /// <response code="204">Sessão encerrada.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout()
    {
        if (!TryGetUserId(out var id))
            return Unauthorized();

        await _authService.LogoutAsync(id);
        return NoContent();
    }

    /// <summary>Solicita um código para redefinir a senha.</summary>
    /// <remarks>
    /// Responde sempre a mesma mensagem, exista ou não uma conta com o e-mail informado,
    /// para não revelar quem tem cadastro. Limites: um envio a cada 40 segundos e até
    /// 3 códigos por hora; ao atingir o limite, novos envios ficam bloqueados por 3 horas.
    /// O código vale por 10 minutos.
    /// </remarks>
    /// <param name="request">E-mail da conta.</param>
    /// <response code="200">Pedido recebido (mensagem genérica).</response>
    /// <response code="400">Dados inválidos (campo obrigatório ausente ou formato incorreto).</response>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MessageResponse>> ForgotPassword(ForgotPasswordRequest request)
    {
        await _passwordResetService.RequestResetAsync(request);
        return Ok(new MessageResponse(
            "Se o e-mail estiver cadastrado, você receberá um código para redefinir a senha. " +
            "É possível solicitar até 3 códigos por hora."));
    }

    /// <summary>Confere o código de redefinição, sem consumi-lo.</summary>
    /// <remarks>
    /// Usado pela tela de código do front, antes da tela de nova senha.
    /// O código continua válido e deve ser enviado de novo no <c>reset-password</c>.
    /// Códigos errados contam nas 5 tentativas permitidas.
    /// </remarks>
    /// <param name="request">E-mail e código de 6 dígitos.</param>
    /// <response code="200">Código válido.</response>
    /// <response code="400">Dados inválidos, ou código inválido ou expirado.</response>
    [HttpPost("verify-reset-code")]
    [AllowAnonymous]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MessageResponse>> VerifyResetCode(VerifyResetCodeRequest request)
    {
        await _passwordResetService.VerifyCodeAsync(request);
        return Ok(new MessageResponse("Código válido. Defina a nova senha."));
    }

    /// <summary>Redefine a senha com o código recebido por e-mail.</summary>
    /// <remarks>
    /// O código só pode ser usado uma vez. Após 5 tentativas erradas, é preciso solicitar outro.
    /// </remarks>
    /// <param name="request">E-mail, código de 6 dígitos e nova senha.</param>
    /// <response code="200">Senha alterada.</response>
    /// <response code="400">Dados inválidos, ou código inválido ou expirado.</response>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MessageResponse>> ResetPassword(ResetPasswordRequest request)
    {
        await _passwordResetService.ResetPasswordAsync(request);
        return Ok(new MessageResponse("Senha alterada com sucesso. Faça login com a nova senha."));
    }

    private bool TryGetUserId(out long id)
    {
        // Dependendo do mapeamento de claims, o "sub" chega com um dos dois nomes.
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return long.TryParse(sub, out id);
    }
}