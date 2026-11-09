namespace Compilador.Core;
public sealed class ProgramaAST : NodoSentenciaAST
{
    public ProgramaAST(IReadOnlyList<NodoSentenciaAST> sentencias) : base(1) => Sentencias = sentencias;
    public IReadOnlyList<NodoSentenciaAST> Sentencias { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class LecturaAST : NodoSentenciaAST
{
    public LecturaAST(int linea, string nombre) : base(linea) => Nombre = nombre;
    public string Nombre { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class EscrituraAST : NodoSentenciaAST
{
    public EscrituraAST(int linea, NodoExpresionAST expresion) : base(linea) => Expresion = expresion;
    public NodoExpresionAST Expresion { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}
public sealed class BloqueAST : NodoSentenciaAST
{
    public BloqueAST(int linea, IReadOnlyList<NodoSentenciaAST> sentencias) : base(linea) => Sentencias = sentencias;
    public IReadOnlyList<NodoSentenciaAST> Sentencias { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class DeclaracionAST : NodoSentenciaAST
{
    public DeclaracionAST(int linea, string nombre, TipoDato tipo, NodoExpresionAST? inicializador) : base(linea)
    { Nombre = nombre; Tipo = tipo; Inicializador = inicializador; }
    public string Nombre { get; }
    public TipoDato Tipo { get; }
    public NodoExpresionAST? Inicializador { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class AsignacionAST : NodoSentenciaAST
{
    public AsignacionAST(int linea, string nombre, NodoExpresionAST expresion) : base(linea) { Nombre = nombre; Expresion = expresion; }
    public string Nombre { get; }
    public NodoExpresionAST Expresion { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class CondicionalAST : NodoSentenciaAST
{
    public CondicionalAST(int linea, NodoExpresionAST condicion, BloqueAST entonces, BloqueAST? siNo) : base(linea)
    { Condicion = condicion; Entonces = entonces; SiNo = siNo; }
    public NodoExpresionAST Condicion { get; }
    public BloqueAST Entonces { get; }
    public BloqueAST? SiNo { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class BucleMientrasAST : NodoSentenciaAST
{
    public BucleMientrasAST(int linea, NodoExpresionAST condicion, BloqueAST cuerpo) : base(linea) { Condicion = condicion; Cuerpo = cuerpo; }
    public NodoExpresionAST Condicion { get; }
    public BloqueAST Cuerpo { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class BucleParaAST : NodoSentenciaAST
{
    public BucleParaAST(int linea, NodoSentenciaAST? inicializacion, NodoExpresionAST? condicion, NodoSentenciaAST? incremento, BloqueAST cuerpo) : base(linea)
    { Inicializacion = inicializacion; Condicion = condicion; Incremento = incremento; Cuerpo = cuerpo; }
    public NodoSentenciaAST? Inicializacion { get; }
    public NodoExpresionAST? Condicion { get; }
    public NodoSentenciaAST? Incremento { get; }
    public BloqueAST Cuerpo { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class RetornoAST : NodoSentenciaAST
{
    public RetornoAST(int linea, NodoExpresionAST? expresion) : base(linea) => Expresion = expresion;
    public NodoExpresionAST? Expresion { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class LiteralAST : NodoExpresionAST
{
    public LiteralAST(int linea, TipoDato tipo, string valor) : base(linea) { Tipo = tipo; Valor = valor; }
    public TipoDato Tipo { get; }
    public string Valor { get; }
    public override TipoDato Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class VariableAST : NodoExpresionAST
{
    public VariableAST(int linea, string nombre) : base(linea) => Nombre = nombre;
    public string Nombre { get; }
    public override TipoDato Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class ExpresionBinariaAST : NodoExpresionAST
{
    public ExpresionBinariaAST(int linea, NodoExpresionAST izquierda, TipoToken operador, NodoExpresionAST derecha) : base(linea)
    { Izquierda = izquierda; Operador = operador; Derecha = derecha; }
    public NodoExpresionAST Izquierda { get; }
    public TipoToken Operador { get; }
    public NodoExpresionAST Derecha { get; }
    public override TipoDato Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

public sealed class ExpresionUnariaAST : NodoExpresionAST
{
    public ExpresionUnariaAST(int linea, TipoToken operador, NodoExpresionAST expresion) : base(linea)
    { Operador = operador; Expresion = expresion; }
    public TipoToken Operador { get; }
    public NodoExpresionAST Expresion { get; }
    public override TipoDato Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}




/// <summary>Directiva <c>using System;</c>. Se conserva en el AST pero no genera código.</summary>
public sealed class UsingAST : NodoSentenciaAST
{
    public UsingAST(int linea, string espacioNombres) : base(linea) => EspacioNombres = espacioNombres;
    /// <summary>Nombre completo del espacio de nombres (por ejemplo "System.Collections.Generic").</summary>
    public string EspacioNombres { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

/// <summary>Parámetro formal de un método: <c>int a</c>.</summary>
public sealed record ParametroAST(string Nombre, TipoDato Tipo, int Linea);

/// <summary>Método declarado dentro de una clase: <c>public static int Calcular() { ... }</c>.</summary>
public sealed class MetodoAST : NodoSentenciaAST
{
    public MetodoAST(int linea, IReadOnlyList<string> modificadores, TipoDato? tipoRetorno, string nombre,
        IReadOnlyList<ParametroAST> parametros, BloqueAST cuerpo) : base(linea)
    {
        Modificadores = modificadores; TipoRetorno = tipoRetorno; Nombre = nombre; Parametros = parametros; Cuerpo = cuerpo;
    }
    public IReadOnlyList<string> Modificadores { get; }
    /// <summary>Tipo de retorno; <c>null</c> significa <c>void</c>.</summary>
    public TipoDato? TipoRetorno { get; }
    public string Nombre { get; }
    public IReadOnlyList<ParametroAST> Parametros { get; }
    public BloqueAST Cuerpo { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

/// <summary>Declaración de clase: <c>public class Suma { ...métodos... }</c>.</summary>
public sealed class ClaseAST : NodoSentenciaAST
{
    public ClaseAST(int linea, IReadOnlyList<string> modificadores, string nombre, IReadOnlyList<MetodoAST> metodos) : base(linea)
    {
        Modificadores = modificadores; Nombre = nombre; Metodos = metodos;
    }
    public IReadOnlyList<string> Modificadores { get; }
    public string Nombre { get; }
    public IReadOnlyList<MetodoAST> Metodos { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

/// <summary>
/// Llamada a método con nombre calificado por puntos: <c>Console.ReadLine()</c>, <c>int.Parse(x)</c>
/// o una llamada simple <c>Calcular()</c>. La ruta conserva cada segmento: ["Console", "ReadLine"].
/// </summary>
public sealed class LlamadaAST : NodoExpresionAST
{
    public LlamadaAST(int linea, IReadOnlyList<string> ruta, IReadOnlyList<NodoExpresionAST> argumentos) : base(linea)
    {
        Ruta = ruta; Argumentos = argumentos;
    }
    public IReadOnlyList<string> Ruta { get; }
    public IReadOnlyList<NodoExpresionAST> Argumentos { get; }
    /// <summary>Nombre calificado completo, por ejemplo "Console.ReadLine".</summary>
    public string NombreCompleto => string.Join('.', Ruta);
    public override TipoDato Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

/// <summary>Varias sentencias en el mismo ámbito (sin abrir uno nuevo): <c>int a, b = 2;</c>.</summary>
public sealed class SecuenciaAST : NodoSentenciaAST
{
    public SecuenciaAST(int linea, IReadOnlyList<NodoSentenciaAST> sentencias) : base(linea) => Sentencias = sentencias;
    public IReadOnlyList<NodoSentenciaAST> Sentencias { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

/// <summary>Llamada usada como sentencia: <c>Console.ReadLine();</c></summary>
public sealed class SentenciaExpresionAST : NodoSentenciaAST
{
    public SentenciaExpresionAST(int linea, LlamadaAST llamada) : base(linea) => Llamada = llamada;
    public LlamadaAST Llamada { get; }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

/// <summary><c>break;</c></summary>
public sealed class RomperAST : NodoSentenciaAST
{
    public RomperAST(int linea) : base(linea) { }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}

/// <summary><c>continue;</c></summary>
public sealed class ContinuarAST : NodoSentenciaAST
{
    public ContinuarAST(int linea) : base(linea) { }
    public override void Aceptar(IVisitanteAST visitante) => visitante.Visitar(this);
}
