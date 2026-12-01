namespace AmbaAuto.API.Models.Entities;

public class Role
{
    public int    Id     { get; set; }
    public string Nombre { get; set; } = null!;
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}

public class Usuario
{
    public int      Id            { get; set; }
    public string   NombreUsuario { get; set; } = null!;
    public string   PasswordHash  { get; set; } = null!;
    public int      RolId         { get; set; }
    public Role     Rol           { get; set; } = null!;
    public bool     Activo        { get; set; } = true;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}

public class Marca
{
    public int    Id     { get; set; }
    public string Nombre { get; set; } = null!;
    public ICollection<Vehiculo> Vehiculos { get; set; } = new List<Vehiculo>();
}

public class Vehiculo
{
    public int      Id                 { get; set; }
    public int      MarcaId            { get; set; }
    public Marca    Marca              { get; set; } = null!;
    public string   Tipo               { get; set; } = null!;
    public string   Modelo             { get; set; } = null!;
    public int      Anio               { get; set; }
    public int      Kilometraje        { get; set; }
    public int      Cilindraje         { get; set; }
    public string   Color              { get; set; } = null!;
    public decimal  Precio             { get; set; }
    public string   Estado             { get; set; } = "Disponible";
    public string?  Descripcion        { get; set; }
    public DateTime FechaCreacion      { get; set; } = DateTime.UtcNow;
    public DateTime FechaActualizacion { get; set; } = DateTime.UtcNow;
    public ICollection<FotoVehiculo> Fotos { get; set; } = new List<FotoVehiculo>();
}

public class FotoVehiculo
{
    public int      Id            { get; set; }
    public int      VehiculoId    { get; set; }
    public Vehiculo Vehiculo      { get; set; } = null!;
    public string   NombreArchivo { get; set; } = null!;
    public string   RutaUrl       { get; set; } = null!;
    public int      Orden         { get; set; }
    public DateTime FechaSubida   { get; set; } = DateTime.UtcNow;
}

public class Credito
{
    public int      Id             { get; set; }
    public int      VehiculoId     { get; set; }
    public Vehiculo Vehiculo       { get; set; } = null!;
    public int      UsuarioId      { get; set; }
    public Usuario  Usuario        { get; set; } = null!;
    public decimal  ValorVehiculo  { get; set; }
    public decimal  Entrada        { get; set; }
    public decimal  InteresPct     { get; set; }
    public int      PlazoMeses     { get; set; }
    public decimal  TotalAPagar    { get; set; }
    public decimal  TotalIntereses { get; set; }
    public DateTime FechaCalculo   { get; set; } = DateTime.UtcNow;
    public ICollection<TablaAmortizacion> Amortizacion { get; set; } = new List<TablaAmortizacion>();
}

public class TablaAmortizacion
{
    public int      Id         { get; set; }
    public int      CreditoId  { get; set; }
    public int      NumCuota   { get; set; }
    public DateTime FechaCuota { get; set; }
    public decimal  Cuota      { get; set; }
    public decimal  Interes    { get; set; }
    public decimal  Capital    { get; set; }
    public decimal  Saldo      { get; set; }
}

public class RefreshToken
{
    public int      Id            { get; set; }
    public int      UsuarioId     { get; set; }
    public Usuario  Usuario       { get; set; } = null!;
    public string   Token         { get; set; } = null!;
    public DateTime Expiracion    { get; set; }
    public bool     Revocado      { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
}
