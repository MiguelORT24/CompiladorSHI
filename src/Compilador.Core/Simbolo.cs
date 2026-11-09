namespace Compilador.Core;
public sealed class Simbolo
{
    public Simbolo(string nombre, TipoDato tipoDato, string ambito, int linea)
    { Nombre = nombre; TipoDato = tipoDato; Ambito = ambito; Linea = linea; }
    public string Nombre { get; }
    public TipoDato TipoDato { get; }
    public string Ambito { get; }
    public int Linea { get; }
}



