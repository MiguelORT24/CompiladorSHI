namespace Compilador.Core;
public sealed class TablaSimbolos
{
    private readonly Stack<Dictionary<string, Simbolo>> ambitos = new();
    private readonly Stack<string> nombresAmbito = new();

    public TablaSimbolos() => EntrarAmbito("Global");
    public IReadOnlyCollection<Simbolo> Simbolos => ambitos.SelectMany(ambito => ambito.Values).ToArray();
    public void EntrarAmbito(string nombre = "Local") { ambitos.Push(new(StringComparer.Ordinal)); nombresAmbito.Push(nombre); }
    public void SalirAmbito() { if (ambitos.Count <= 1) return; ambitos.Pop(); nombresAmbito.Pop(); }
    public bool Declarar(string nombre, TipoDato tipo, int linea)
    {
        var ambito = ambitos.Peek();
        if (ambito.ContainsKey(nombre)) return false;
        ambito[nombre] = new Simbolo(nombre, tipo, nombresAmbito.Peek(), linea);
        return true;
    }
    public Simbolo? Buscar(string nombre)
    {
        foreach (var ambito in ambitos) if (ambito.TryGetValue(nombre, out var simbolo)) return simbolo;
        return null;
    }
}



