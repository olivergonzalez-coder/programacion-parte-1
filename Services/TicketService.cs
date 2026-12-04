using MesaDeAyudaBlazor.Models;
using MySqlConnector;

namespace MesaDeAyudaBlazor.Services;

public class TicketService
{
    private readonly string _connectionString;

    public TicketService(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new Exception("No se encontró la cadena de conexión DefaultConnection.");
    }

    // CONSULTAR CATEGORÍAS
    public async Task<List<Categoria>> GetCategoriasAsync()
    {
        var lista = new List<Categoria>();

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = new MySqlCommand(
            "SELECT Id, Nombre FROM Categorias ORDER BY Nombre", conn);

        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            lista.Add(new Categoria
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1)
            });
        }

        return lista;
    }

    // CONSULTAR TICKETS Y APLICAR FILTROS
    public async Task<List<Ticket>> GetTicketsAsync(
        string? estado, int? categoriaId)
    {
        var lista = new List<Ticket>();

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        var sql = @"
            SELECT t.Id, t.Titulo, t.Descripcion, t.CategoriaId,
                   c.Nombre, t.Estado, t.FechaCreacion
            FROM Tickets t
            INNER JOIN Categorias c ON c.Id = t.CategoriaId
            WHERE 1=1";

        if (!string.IsNullOrEmpty(estado))
            sql += " AND t.Estado = @estado";

        if (categoriaId.HasValue)
            sql += " AND t.CategoriaId = @cat";

        sql += " ORDER BY t.Id DESC";

        using var cmd = new MySqlCommand(sql, conn);

        if (!string.IsNullOrEmpty(estado))
            cmd.Parameters.AddWithValue("@estado", estado);

        if (categoriaId.HasValue)
            cmd.Parameters.AddWithValue("@cat", categoriaId.Value);

        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            lista.Add(new Ticket
            {
                Id = reader.GetInt32(0),
                Titulo = reader.GetString(1),
                Descripcion = reader.GetString(2),
                CategoriaId = reader.GetInt32(3),
                Categoria = new Categoria
                {
                    Id = reader.GetInt32(3),
                    Nombre = reader.GetString(4)
                },
                Estado = reader.GetString(5),
                FechaCreacion = reader.GetDateTime(6)
            });
        }

        return lista;
    }

    // CONTAR TICKETS
    public async Task<(int total, int abiertos, int cerrados)>
        GetCantidadesAsync()
    {
        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = new MySqlCommand(@"
            SELECT
                COUNT(*),
                SUM(CASE WHEN Estado = 'Abierto' THEN 1 ELSE 0 END),
                SUM(CASE WHEN Estado = 'Cerrado' THEN 1 ELSE 0 END)
            FROM Tickets", conn);

        using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();

        int total = Convert.ToInt32(reader.GetValue(0));
        int abiertos = reader.IsDBNull(1)
            ? 0 : Convert.ToInt32(reader.GetValue(1));
        int cerrados = reader.IsDBNull(2)
            ? 0 : Convert.ToInt32(reader.GetValue(2));

        return (total, abiertos, cerrados);
    }

    // REGISTRAR TICKET
    public async Task CrearAsync(Ticket t)
    {
        if (string.IsNullOrWhiteSpace(t.Titulo))
            throw new Exception("Debes escribir un título.");

        if (string.IsNullOrWhiteSpace(t.Descripcion))
            throw new Exception("Debes escribir una descripción.");

        if (t.CategoriaId <= 0)
            throw new Exception("Debes elegir una categoría.");

        if (string.IsNullOrEmpty(t.Estado))
            t.Estado = "Abierto";

        if (t.FechaCreacion == default)
            t.FechaCreacion = DateTime.Now;

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = new MySqlCommand(@"
            INSERT INTO Tickets
                (Titulo, Descripcion, CategoriaId, Estado, FechaCreacion)
            VALUES
                (@t, @d, @c, @e, @f)", conn);

        cmd.Parameters.AddWithValue("@t", t.Titulo.Trim());
        cmd.Parameters.AddWithValue("@d", t.Descripcion.Trim());
        cmd.Parameters.AddWithValue("@c", t.CategoriaId);
        cmd.Parameters.AddWithValue("@e", t.Estado);
        cmd.Parameters.AddWithValue("@f", t.FechaCreacion);

        await cmd.ExecuteNonQueryAsync();
    }

    // EDITAR TICKET
    public async Task ActualizarAsync(Ticket t)
    {
        if (t.Id <= 0)
            throw new Exception("El ticket que intentas editar no es válido.");

        if (string.IsNullOrWhiteSpace(t.Titulo))
            throw new Exception("Debes escribir un título.");

        if (string.IsNullOrWhiteSpace(t.Descripcion))
            throw new Exception("Debes escribir una descripción.");

        if (t.CategoriaId <= 0)
            throw new Exception("Debes elegir una categoría.");

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = new MySqlCommand(@"
            UPDATE Tickets
            SET Titulo = @t,
                Descripcion = @d,
                CategoriaId = @c
            WHERE Id = @id", conn);

        cmd.Parameters.AddWithValue("@t", t.Titulo.Trim());
        cmd.Parameters.AddWithValue("@d", t.Descripcion.Trim());
        cmd.Parameters.AddWithValue("@c", t.CategoriaId);
        cmd.Parameters.AddWithValue("@id", t.Id);

        int filas = await cmd.ExecuteNonQueryAsync();

        if (filas == 0)
            throw new Exception("No se encontró el ticket que intentas editar.");
    }

    // CERRAR TICKET
    public async Task CerrarAsync(Ticket t)
    {
        if (t.Estado == "Cerrado")
            throw new Exception("Este ticket ya está cerrado.");

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = new MySqlCommand(@"
            UPDATE Tickets
            SET Estado = 'Cerrado'
            WHERE Id = @id AND Estado = 'Abierto'", conn);

        cmd.Parameters.AddWithValue("@id", t.Id);

        int filas = await cmd.ExecuteNonQueryAsync();

        if (filas == 0)
            throw new Exception("No se pudo cerrar el ticket. Verifica su estado.");

        t.Estado = "Cerrado";
    }

    // ELIMINAR TICKET
    public async Task EliminarAsync(int id)
    {
        if (id <= 0)
            throw new Exception("El ID del ticket no es válido.");

        using var conn = new MySqlConnection(_connectionString);
        await conn.OpenAsync();

        using var cmd = new MySqlCommand(
            "DELETE FROM Tickets WHERE Id = @id", conn);

        cmd.Parameters.AddWithValue("@id", id);

        int filas = await cmd.ExecuteNonQueryAsync();

        if (filas == 0)
            throw new Exception("No se encontró el ticket que deseas eliminar.");
    }
}