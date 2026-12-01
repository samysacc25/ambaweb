using AmbaAuto.API.Data;
using AmbaAuto.API.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AmbaAuto.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CreditosController : ControllerBase
{
    private readonly AppDbContext _db;
    public CreditosController(AppDbContext db) => _db = db;

    // POST /api/creditos/calcular
    [HttpPost("calcular")]
    public async Task<IActionResult> Calcular([FromBody] CreditoRequest req)
    {
        double i     = (double)req.InteresPct / 100.0 / 12.0;
        double monto = (double)(req.ValorVehiculo - req.Entrada);
        int    n     = req.PlazoMeses;

        double cuota = i == 0
            ? monto / n
            : monto * (i * Math.Pow(1 + i, n)) / (Math.Pow(1 + i, n) - 1);

        var    filas = new List<TablaAmortizacion>();
        double saldo = monto;
        var    fecha = DateTime.Today;

        for (int k = 1; k <= n; k++)
        {
            double interesMes = saldo * i;
            double capitalMes = cuota - interesMes;
            saldo -= capitalMes;
            if (saldo < 0) saldo = 0;

            filas.Add(new TablaAmortizacion {
                NumCuota   = k,
                FechaCuota = fecha.AddMonths(k),
                Cuota      = Math.Round((decimal)cuota,      2),
                Interes    = Math.Round((decimal)interesMes, 2),
                Capital    = Math.Round((decimal)capitalMes, 2),
                Saldo      = Math.Round((decimal)saldo,      2)
            });
        }

        decimal totalPagar    = Math.Round((decimal)(cuota * n), 2);
        decimal totalIntereses= totalPagar - (decimal)monto;

        int userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        var credito = new Credito {
            VehiculoId     = req.VehiculoId,
            UsuarioId      = userId,
            ValorVehiculo  = req.ValorVehiculo,
            Entrada        = req.Entrada,
            InteresPct     = req.InteresPct,
            PlazoMeses     = req.PlazoMeses,
            TotalAPagar    = totalPagar,
            TotalIntereses = totalIntereses,
            Amortizacion   = filas
        };

        _db.Creditos.Add(credito);
        await _db.SaveChangesAsync();

        return Ok(new {
            credito.Id,
            credito.ValorVehiculo,
            credito.Entrada,
            MontoFinanciar = req.ValorVehiculo - req.Entrada,
            credito.InteresPct,
            credito.PlazoMeses,
            CuotaMensual   = Math.Round((decimal)cuota, 2),
            TotalAPagar    = totalPagar,
            TotalIntereses = totalIntereses,
            Tabla = filas.Select(f => new {
                f.NumCuota,
                Fecha   = f.FechaCuota.ToString("dd/MM/yyyy"),
                f.Cuota, f.Interes, f.Capital, f.Saldo
            })
        });
    }
}

public record CreditoRequest(
    int     VehiculoId,
    decimal ValorVehiculo,
    decimal Entrada,
    decimal InteresPct,
    int     PlazoMeses);
