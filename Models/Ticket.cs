namespace MesaDeAyudaBlazor.Models;

// ============ CATEGORIA ============
public class Categoria
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public List<Ticket> Tickets { get; set; } = new();
}

// ============ TICKET ============
public class Ticket
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }
    public string Estado { get; set; } = "Abierto";
    public DateTime FechaCreacion { get; set; } = DateTime.Now;

    public void Actualizar(string titulo, string descripcion, int categoriaId, string estado)
    {
        if (string.IsNullOrWhiteSpace(titulo)) throw new Exception("El título es obligatorio");
        if (string.IsNullOrWhiteSpace(descripcion)) throw new Exception("La descripción es obligatoria");
        if (categoriaId <= 0) throw new Exception("Debes elegir una categoría");
        // if (estado != "Abierto" && estado != "Cerrado") throw new Exception("El estado debe ser Abierto o Cerrado"); 
        

        Titulo = titulo.Trim();
        Descripcion = descripcion.Trim();
        CategoriaId = categoriaId;
        Estado = estado;
    }

    public void Cerrar()
    {
        if (Estado == "Cerrado") throw new Exception("El ticket ya está cerrado.");
        Estado = "Cerrado";
    }

    public void Abrir()
    {
        if (Estado == "Abierto") throw new Exception("El ticket ya está abierto.");
        Estado = "Abierto";
    }
}