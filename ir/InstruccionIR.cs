namespace Compilador.IR;

public sealed class InstruccionIR
{
    public InstruccionIR(int numero, string operador, string argumento1 = "", string argumento2 = "", string resultado = "")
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

    // mostramos cada instrucción con el formato de una cuádrupla
    public override string ToString() => string.IsNullOrEmpty(Argumento2) || Argumento2 == "-"
        ? $"#{Numero} ({Operador}, {Argumento1}, , {Resultado})"
        : $"#{Numero} ({Operador}, {Argumento1}, {Argumento2}, {Resultado})";
}




