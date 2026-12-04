namespace Shared.DTOs.Employees;

public sealed record LoginRequestDto(
    string Email,
    string Password,
    bool RememberMe = false);
