using System.ComponentModel.DataAnnotations;

namespace AssetManagerApi.DTOs;

public class LoginRequestDto
{
    [Required(ErrorMessage = "O usuário é obrigatório.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "A senha é obrigatória.")]
    public string Password { get; set; } = string.Empty;
}
