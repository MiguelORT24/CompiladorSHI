namespace Compilador.Core;
public enum TipoErrorCompilador
{
    Lexico,
    Sintactico
}
public sealed class ErrorCompilador
{
    public ErrorCompilador(TipoErrorCompilador tipo, int linea, int columna, string mensaje)
    {
        Tipo = tipo;
        Linea = linea;
        Columna = columna;
        Mensaje = mensaje;
    }

    public TipoErrorCompilador Tipo { get; }
    public int Linea { get; }
    public int Columna { get; }
    public string Mensaje { get; }

    public override string ToString() => Tipo switch
    {
        TipoErrorCompilador.Lexico => $"Error léxico línea {Linea}: {Mensaje}",
        TipoErrorCompilador.Sintactico => $"Error sintáctico línea {Linea}: {Mensaje}",
        _ => $"Error línea {Linea}: {Mensaje}"
    };
}



