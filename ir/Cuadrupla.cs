namespace Compilador.IR;

public sealed class Cuadrupla
{
    public Cuadrupla(string operador, string argumento1 = "", string argumento2 = "", string resultado = "", int numero = 0)
    {
        Numero = numero;
        Operador = operador;
        Argumento1 = argumento1;
        Argumento2 = argumento2;
        Resultado = resultado;
    }

    public int Numero { get; }
    public string Operador { get; }
    public string Argumento1 { get; }
    public string Argumento2 { get; }
    public string Resultado { get; }

    public static Cuadrupla DesdeInstruccion(InstruccionIR instruccion)
    {
        ArgumentNullException.ThrowIfNull(instruccion);
        return new Cuadrupla(instruccion.Operador, instruccion.Argumento1, instruccion.Argumento2, instruccion.Resultado, instruccion.Numero);
    }
}
