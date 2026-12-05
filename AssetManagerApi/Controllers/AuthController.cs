using System.Security.Cryptography;
using System.Text;
using AssetManagerApi.DTOs;
using AssetManagerApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagerApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly ITokenService _tokenService;

    public AuthController(IConfiguration configuration, ITokenService tokenService)
    {
        _configuration = configuration;
        _tokenService = tokenService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public ActionResult<LoginResponseDto> Login([FromBody] LoginRequestDto request)
    {
        var configuredUser = _configuration["Auth:DemoUser"];
        var configuredPassword = _configuration["Auth:DemoPassword"];

        if (string.IsNullOrWhiteSpace(configuredUser) || string.IsNullOrWhiteSpace(configuredPassword))
        {
            return Problem(
                title: "Configuração de autenticação ausente",
                detail: "As credenciais de autenticação não estão configuradas no ambiente.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        var userMatches = string.Equals(request.Username.Trim(), configuredUser, StringComparison.OrdinalIgnoreCase);
        var passwordMatches = FixedTimeEquals(request.Password, configuredPassword);

        if (!userMatches || !passwordMatches)
        {
            return Unauthorized(new { mensagem = "Usuário ou senha inválidos." });
        }

        var (token, expiresAtUtc) = _tokenService.GerarToken(configuredUser, role: "Admin");

        return Ok(new LoginResponseDto
        {
            Token = token,
            ExpiresAtUtc = expiresAtUtc
        });
    }

    private static bool FixedTimeEquals(string a, string b)
    {
        var bytesA = Encoding.UTF8.GetBytes(a);
        var bytesB = Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(bytesA, bytesB);
    }
}
