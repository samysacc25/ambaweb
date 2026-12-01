using AmbaAuto.API.Data;
using AmbaAuto.API.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AmbaAuto.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class VehiculosController : ControllerBase
{
    private readonly AppDbContext      _db;
    private readonly IWebHostEnvironment _env;

    public VehiculosController(AppDbContext db, IWebHostEnvironment env)
    { _db = db; _env = env; }

    // GET /api/vehiculos?buscar=toyota&estado=Disponible
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? buscar, [FromQuery] string? estado)
    {
        var q = _db.Vehiculos.Include(v => v.Marca).Include(v => v.Fotos).AsQueryable();

        if (!string.IsNullOrEmpty(buscar))
            q = q.Where(v => v.Modelo.Contains(buscar) || v.Marca.Nombre.Contains(buscar));

        if (!string.IsNullOrEmpty(estado))
            q = q.Where(v => v.Estado == estado);

        var lista = await q.OrderByDescending(v => v.FechaCreacion)
            .Select(v => new {
                v.Id,
                Marca         = v.Marca.Nombre,
                v.Tipo,
                v.Modelo,
                v.Anio,
                v.Kilometraje,
                v.Precio,
                v.Estado,
                FotoPrincipal = v.Fotos.OrderBy(f => f.Orden).Select(f => f.RutaUrl).FirstOrDefault()
            }).ToListAsync();

        return Ok(lista);
    }

    // GET /api/vehiculos/{id}
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var v = await _db.Vehiculos
                         .Include(x => x.Marca)
                         .Include(x => x.Fotos.OrderBy(f => f.Orden))
                         .FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();

        return Ok(new {
            v.Id, Marca = v.Marca.Nombre, v.MarcaId, v.Tipo, v.Modelo,
            v.Anio, v.Kilometraje, v.Cilindraje, v.Color,
            v.Precio, v.Estado, v.Descripcion,
            Fotos = v.Fotos.Select(f => new { f.Id, f.RutaUrl, f.Orden })
        });
    }

    // POST /api/vehiculos  — solo Administrador
    [HttpPost]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Create([FromForm] VehiculoRequest req)
    {
        if (req.Fotos != null && req.Fotos.Count > 5)
            return BadRequest(new { mensaje = "Máximo 5 fotos permitidas" });

        var vehiculo = new Vehiculo {
            MarcaId     = req.MarcaId,
            Tipo        = req.Tipo,
            Modelo      = req.Modelo,
            Anio        = req.Anio,
            Kilometraje = req.Kilometraje,
            Cilindraje  = req.Cilindraje,
            Color       = req.Color,
            Precio      = req.Precio,
            Estado      = req.Estado ?? "Disponible",
            Descripcion = string.IsNullOrEmpty(req.Descripcion) ? null : req.Descripcion
        };

        _db.Vehiculos.Add(vehiculo);
        await _db.SaveChangesAsync();

        if (req.Fotos != null && req.Fotos.Count > 0)
            await GuardarFotos(vehiculo.Id, req.Fotos, 0);

        return CreatedAtAction(nameof(GetById), new { id = vehiculo.Id }, new { vehiculo.Id });
    }

    // PUT /api/vehiculos/{id}  — solo Administrador
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Update(int id, [FromForm] VehiculoRequest req)
    {
        var v = await _db.Vehiculos.Include(x => x.Fotos).FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();

        int fotosActuales = v.Fotos.Count;
        int fotasNuevas   = req.Fotos?.Count ?? 0;
        if (fotosActuales + fotasNuevas > 5)
            return BadRequest(new { mensaje = $"Ya tienes {fotosActuales} foto(s). Solo puedes agregar {5 - fotosActuales} más." });

        v.MarcaId            = req.MarcaId;
        v.Tipo               = req.Tipo;
        v.Modelo             = req.Modelo;
        v.Anio               = req.Anio;
        v.Kilometraje        = req.Kilometraje;
        v.Cilindraje         = req.Cilindraje;
        v.Color              = req.Color;
        v.Precio             = req.Precio;
        v.Estado             = req.Estado ?? v.Estado;
        v.Descripcion        = string.IsNullOrEmpty(req.Descripcion) ? null : req.Descripcion;
        v.FechaActualizacion = DateTime.UtcNow;

        if (req.Fotos != null && req.Fotos.Count > 0)
            await GuardarFotos(id, req.Fotos, fotosActuales);

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // DELETE /api/vehiculos/{id}/fotos/{fotoId}  — solo Administrador
    [HttpDelete("{id:int}/fotos/{fotoId:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> DeleteFoto(int id, int fotoId)
    {
        var foto = await _db.FotosVehiculo
                            .FirstOrDefaultAsync(f => f.Id == fotoId && f.VehiculoId == id);
        if (foto == null) return NotFound();

        BorrarArchivo(foto.NombreArchivo);
        _db.FotosVehiculo.Remove(foto);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // DELETE /api/vehiculos/{id}  — solo Administrador
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Delete(int id)
    {
        var v = await _db.Vehiculos.Include(x => x.Fotos).FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();

        foreach (var f in v.Fotos) BorrarArchivo(f.NombreArchivo);

        _db.Vehiculos.Remove(v);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private async Task GuardarFotos(int vehiculoId, List<IFormFile> fotos, int ordenBase)
    {
        var dir = Path.Combine(_env.WebRootPath, "uploads", "vehiculos");
        Directory.CreateDirectory(dir);

        for (int i = 0; i < fotos.Count; i++)
        {
            var file     = fotos[i];
            var ext      = Path.GetExtension(file.FileName).ToLower();
            var nombre   = $"{vehiculoId}_{ordenBase + i}_{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(dir, nombre);

            using var stream = System.IO.File.Create(fullPath);
            await file.CopyToAsync(stream);

            var url = $"{Request.Scheme}://{Request.Host}/uploads/vehiculos/{nombre}";

            _db.FotosVehiculo.Add(new FotoVehiculo {
                VehiculoId    = vehiculoId,
                NombreArchivo = nombre,
                RutaUrl       = url,
                Orden         = ordenBase + i
            });
        }
        await _db.SaveChangesAsync();
    }

    private void BorrarArchivo(string nombreArchivo)
    {
        var path = Path.Combine(_env.WebRootPath, "uploads", "vehiculos", nombreArchivo);
        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
    }
}

public class VehiculoRequest
{
    public int            MarcaId     { get; set; }
    public string         Tipo        { get; set; } = null!;
    public string         Modelo      { get; set; } = null!;
    public int            Anio        { get; set; }
    public int            Kilometraje { get; set; }
    public int            Cilindraje  { get; set; }
    public string         Color       { get; set; } = null!;
    public decimal        Precio      { get; set; }
    public string?        Estado      { get; set; }
    public string?        Descripcion { get; set; }
    public List<IFormFile>? Fotos     { get; set; }
}
