namespace Compilador.Core;
public interface IVisitanteAST
{
    void Visitar(ProgramaAST nodo);
    void Visitar(BloqueAST nodo);
    void Visitar(DeclaracionAST nodo);
    void Visitar(AsignacionAST nodo);
    void Visitar(CondicionalAST nodo);
    void Visitar(BucleMientrasAST nodo);
    void Visitar(BucleParaAST nodo);
    void Visitar(RetornoAST nodo);
    void Visitar(LecturaAST nodo);
    void Visitar(EscrituraAST nodo);
    void Visitar(UsingAST nodo);
    void Visitar(ClaseAST nodo);
    void Visitar(MetodoAST nodo);
    void Visitar(SecuenciaAST nodo);
    void Visitar(SentenciaExpresionAST nodo);
    void Visitar(RomperAST nodo);
    void Visitar(ContinuarAST nodo);
    TipoDato Visitar(LiteralAST nodo);
    TipoDato Visitar(VariableAST nodo);
    TipoDato Visitar(ExpresionBinariaAST nodo);
    TipoDato Visitar(ExpresionUnariaAST nodo);
    TipoDato Visitar(LlamadaAST nodo);
}
public abstract class NodoAST
{
    protected NodoAST(int linea) => Linea = linea;
    public int Linea { get; }
}

public abstract class NodoSentenciaAST : NodoAST
{
    protected NodoSentenciaAST(int linea) : base(linea) { }
    public abstract void Aceptar(IVisitanteAST visitante);
}

public abstract class NodoExpresionAST : NodoAST
{
    protected NodoExpresionAST(int linea) : base(linea) { }
    public abstract TipoDato Aceptar(IVisitanteAST visitante);
}



