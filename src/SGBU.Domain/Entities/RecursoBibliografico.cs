using System.Xml.Serialization;

namespace SGBU.Domain.Entities;

[XmlInclude(typeof(Libro))]
[XmlInclude(typeof(Revista))]
[XmlInclude(typeof(Tesis))]
public abstract class RecursoBibliografico
{
    public int Id { get; set; }
    public abstract string TipoRecurso { get; }
    public string ISBN { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Autor { get; set; } = string.Empty;
    public string Genero { get; set; } = string.Empty;
    public int AnioPublicacion { get; set; }
    public int Stock { get; set; }
    public string Ubicacion { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;

    public string DetalleEspecifico => ObtenerDetalleEspecifico();
    public abstract string ObtenerDetalleEspecifico();
}

public class Libro : RecursoBibliografico
{
    public override string TipoRecurso => "Libro";
    public string Editorial { get; set; } = string.Empty;
    public int NumeroPaginas { get; set; }

    public override string ObtenerDetalleEspecifico() => $"Editorial: {Editorial} | {NumeroPaginas} págs.";
}

public class Revista : RecursoBibliografico
{
    public override string TipoRecurso => "Revista";
    public int NumeroEdicion { get; set; }
    public string Periodicidad { get; set; } = string.Empty;

    public override string ObtenerDetalleEspecifico() => $"Edición #{NumeroEdicion} ({Periodicidad})";
}

public class Tesis : RecursoBibliografico
{
    public override string TipoRecurso => "Tesis";
    public string Universidad { get; set; } = string.Empty;
    public string GradoAcademico { get; set; } = string.Empty;

    public override string ObtenerDetalleEspecifico() => $"{GradoAcademico} - {Universidad}";
}
