using AmbaAuto.API.Data;
using AmbaAuto.API.Helpers;
using AmbaAuto.API.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmbaAuto.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext   _db;
    private readonly JwtHelper      _jwt;
    private readonly IConfiguration _cfg;

    public AuthController(AppDbContext db, JwtHelper jwt, IConfiguration cfg)
    { _db = db; _jwt = jwt; _cfg = cfg; }

    // POST /api/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var user = await _db.Usuarios
                            .Include(u => u.Rol)
                            .FirstOrDefaultAsync(u => u.NombreUsuario == req.Usuario && u.Activo);

        // Si el hash es PENDING_HASH, inicializarlo la primera vez
        if (user != null && user.PasswordHash == "PENDING_HASH")
        {
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password);
            await _db.SaveChangesAsync();
        }

        if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { mensaje = "Credenciales incorrectas" });

        var accessToken  = _jwt.GenerateAccessToken(user);
        var refreshToken = _jwt.GenerateRefreshToken();
        int days         = int.Parse(_cfg["Jwt:RefreshTokenDays"]!);

        _db.RefreshTokens.Add(new RefreshToken {
            UsuarioId  = user.Id,
            Token      = refreshToken,
            Expiracion = DateTime.UtcNow.AddDays(days)
        });
        await _db.SaveChangesAsync();

        return Ok(new {
            accessToken,
            refreshToken,
            rol           = user.Rol.Nombre,
            nombreUsuario = user.NombreUsuario
        });
    }

    // POST /api/auth/refresh
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest req)
    {
        var stored = await _db.RefreshTokens
                              .Include(r => r.Usuario).ThenInclude(u => u.Rol)
                              .FirstOrDefaultAsync(r => r.Token == req.RefreshToken
                                                     && !r.Revocado
                                                     && r.Expiracion > DateTime.UtcNow);
        if (stored == null)
            return Unauthorized(new { mensaje = "Sesión expirada, inicia sesión nuevamente" });

        var newAccess  = _jwt.GenerateAccessToken(stored.Usuario);
        var newRefresh = _jwt.GenerateRefreshToken();

        stored.Revocado = true;
        _db.RefreshTokens.Add(new RefreshToken {
            UsuarioId  = stored.UsuarioId,
            Token      = newRefresh,
            Expiracion = DateTime.UtcNow.AddDays(int.Parse(_cfg["Jwt:RefreshTokenDays"]!))
        });
        await _db.SaveChangesAsync();

        return Ok(new { accessToken = newAccess, refreshToken = newRefresh });
    }

    // POST /api/auth/logout
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest req)
    {
        var stored = await _db.RefreshTokens
                              .FirstOrDefaultAsync(r => r.Token == req.RefreshToken);
        if (stored != null) { stored.Revocado = true; await _db.SaveChangesAsync(); }
        return NoContent();
    }
}

public record LoginRequest(string Usuario, string Password);
public record RefreshRequest(string RefreshToken);
