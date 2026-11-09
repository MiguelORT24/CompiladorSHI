namespace Compilador.Core;
public sealed class Token
{
    public Token(TipoToken tipo, string lexema, int linea, int columna)
    {
        Tipo = tipo;
        Lexema = lexema;
        Linea = linea;
        Columna = columna;
    }

    public TipoToken Tipo { get; }
    public string Lexema { get; }
    public int Linea { get; }
    public int Columna { get; }

    public override string ToString() => $"{Tipo} '{Lexema}' ({Linea},{Columna})";
}



