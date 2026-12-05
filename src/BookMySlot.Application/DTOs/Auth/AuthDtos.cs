namespace BookMySlot.Application.DTOs.Auth;

public record RegisterRequest(string FullName, string Email, string Password, string Role = "User");

public record LoginRequest(string Email, string Password);

public record AuthResponse(Guid UserId, string FullName, string Email, string Role, string Token);