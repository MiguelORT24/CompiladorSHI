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



