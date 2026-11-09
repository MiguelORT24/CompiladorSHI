using Compilador.Core;

namespace Compilador.IR;

public sealed class GeneradorIR : IVisitanteAST
{
    // Guarda las instrucciones generadas.
    private readonly List<InstruccionIR> instrucciones = [];
    // Controla los temporales y las etiquetas.
    private int siguienteTemporal = 1;
    private int siguienteEtiqueta = 1;

    public IReadOnlyList<InstruccionIR> Instrucciones => instrucciones;

    public IReadOnlyList<InstruccionIR> Generar(ProgramaAST arbol)
    {
        ArgumentNullException.ThrowIfNull(arbol);
        instrucciones.Clear();
        siguienteTemporal = 1;
        siguienteEtiqueta = 1;
        arbol.Aceptar(this);
        return instrucciones;
    }

    public void Visitar(ProgramaAST nodo) { foreach (var sentencia in nodo.Sentencias) sentencia.Aceptar(this); }
    public void Visitar(BloqueAST nodo) { foreach (var sentencia in nodo.Sentencias) sentencia.Aceptar(this); }

    public void Visitar(DeclaracionAST nodo)
    {
        if (nodo.Inicializador is not null) Emitir("=", GenerarExpresion(nodo.Inicializador), resultado: nodo.Nombre);
    }

    public void Visitar(AsignacionAST nodo) => Emitir("=", GenerarExpresion(nodo.Expresion), resultado: nodo.Nombre);

    public void Visitar(CondicionalAST nodo)
    {
        // saltamos a la etiqueta falsa si la condición no se cumple
        var falsa = NuevaEtiqueta();
        Emitir("ifFalse", GenerarExpresion(nodo.Condicion), resultado: falsa);
        nodo.Entonces.Aceptar(this);
        if (nodo.SiNo is null) { Emitir("label", resultado: falsa); return; }
        // creamos las etiquetas para separar el if, el else y el final
        var fin = NuevaEtiqueta();
        Emitir("goto", resultado: fin);
        Emitir("label", resultado: falsa);
        nodo.SiNo.Aceptar(this);
        Emitir("label", resultado: fin);
    }

    public void Visitar(BucleMientrasAST nodo)
    {
        var inicio = NuevaEtiqueta(); var fin = NuevaEtiqueta();
        Emitir("label", resultado: inicio);
        Emitir("ifFalse", GenerarExpresion(nodo.Condicion), resultado: fin);
        nodo.Cuerpo.Aceptar(this);
        Emitir("goto", resultado: inicio);
        Emitir("label", resultado: fin);
    }

    public void Visitar(BucleParaAST nodo)
    {
        nodo.Inicializacion?.Aceptar(this);
        var inicio = NuevaEtiqueta(); var fin = NuevaEtiqueta();
        Emitir("label", resultado: inicio);
        if (nodo.Condicion is not null) Emitir("ifFalse", GenerarExpresion(nodo.Condicion), resultado: fin);
        nodo.Cuerpo.Aceptar(this);
        nodo.Incremento?.Aceptar(this);
        Emitir("goto", resultado: inicio);
        Emitir("label", resultado: fin);
    }

    public void Visitar(RetornoAST nodo)
    {
        if (nodo.Expresion is null) Emitir("return");
        else Emitir("return", GenerarExpresion(nodo.Expresion));
    }

    public void Visitar(LecturaAST nodo) => Emitir("READ", resultado: nodo.Nombre);

    public void Visitar(EscrituraAST nodo) => Emitir("PRINT", GenerarExpresion(nodo.Expresion));

    public TipoDato Visitar(LiteralAST nodo) => nodo.Tipo;
    public TipoDato Visitar(VariableAST nodo) => TipoDato.Desconocido;
    public TipoDato Visitar(ExpresionBinariaAST nodo) => TipoDato.Desconocido;
    public TipoDato Visitar(ExpresionUnariaAST nodo) => TipoDato.Desconocido;

    private string GenerarExpresion(NodoExpresionAST expresion) => expresion switch
    {
        LiteralAST literal => FormatearLiteral(literal),
        VariableAST variable => variable.Nombre,
        ExpresionUnariaAST unaria => GenerarUnaria(unaria),
        ExpresionBinariaAST binaria => GenerarBinaria(binaria),
        _ => string.Empty
    };

    private string GenerarBinaria(ExpresionBinariaAST expresion)
    {
        var izquierda = GenerarExpresion(expresion.Izquierda);
        var derecha = GenerarExpresion(expresion.Derecha);
        var temporal = NuevoTemporal();
        Emitir(TextoOperador(expresion.Operador), izquierda, derecha, temporal);
        return temporal;
    }

    private string GenerarUnaria(ExpresionUnariaAST expresion)
    {
        var temporal = NuevoTemporal();
        Emitir(TextoOperador(expresion.Operador), GenerarExpresion(expresion.Expresion), resultado: temporal);
        return temporal;
    }

    public static string GenerarPostfija(NodoExpresionAST expresion)
    {
        var partes = new List<string>();
        AgregarPostfija(expresion, partes);
        return string.Join(' ', partes);
    }

    public static IReadOnlyList<string> ObtenerPostfijas(ProgramaAST programa)
    {
        var resultado = new List<string>();
        RecorrerPostfijas(programa, resultado);
        return resultado;
    }

    private static void RecorrerPostfijas(NodoSentenciaAST sentencia, ICollection<string> resultado)
    {
        switch (sentencia)
        {
            case ProgramaAST programa: 
                foreach (var item in programa.Sentencias) RecorrerPostfijas(item, resultado); 
                break;
            case BloqueAST bloque: 
                foreach (var item in bloque.Sentencias) RecorrerPostfijas(item, resultado); 
                break;
            case DeclaracionAST declaracion when declaracion.Inicializador is not null: 
                resultado.Add(GenerarPostfija(declaracion.Inicializador)); 
                break;
            case AsignacionAST asignacion: 
                resultado.Add(GenerarPostfija(asignacion.Expresion));
                break;
            case CondicionalAST condicional:
                resultado.Add(GenerarPostfija(condicional.Condicion)); 
                RecorrerPostfijas(condicional.Entonces, resultado); 
                if (condicional.SiNo is not null) RecorrerPostfijas(condicional.SiNo, resultado); 
                break;
            case BucleMientrasAST mientras: 
                resultado.Add(GenerarPostfija(mientras.Condicion)); 
                RecorrerPostfijas(mientras.Cuerpo, resultado); 
                break;
            case BucleParaAST para:
                if (para.Condicion is not null) resultado.Add(GenerarPostfija(para.Condicion));
                if (para.Inicializacion is not null) RecorrerPostfijas(para.Inicializacion, resultado);
                if (para.Incremento is not null) RecorrerPostfijas(para.Incremento, resultado);
                RecorrerPostfijas(para.Cuerpo, resultado); 
                break;
            case RetornoAST retorno when retorno.Expresion is not null: 
                resultado.Add(GenerarPostfija(retorno.Expresion)); 
                break;
        }
    }

    private static void AgregarPostfija(NodoExpresionAST expresion, ICollection<string> partes)
    {
        switch (expresion)
        {
            case LiteralAST literal: 
                partes.Add(FormatearLiteral(literal)); 
                break;
            case VariableAST variable: 
                partes.Add(variable.Nombre); 
                break;
            case ExpresionUnariaAST unaria: 
                AgregarPostfija(unaria.Expresion, partes); 
                partes.Add(TextoOperador(unaria.Operador)); 
                break;
            case ExpresionBinariaAST binaria: 
                AgregarPostfija(binaria.Izquierda, partes); 
                AgregarPostfija(binaria.Derecha, partes); 
                partes.Add(TextoOperador(binaria.Operador)); 
                break;
        }
    }

    private void Emitir(string operador, string argumento1 = "", string argumento2 = "", string resultado = "") => instrucciones.Add(new InstruccionIR(instrucciones.Count + 1, operador, argumento1, argumento2, resultado));
    private string NuevoTemporal() => $"t{siguienteTemporal++}";
    private string NuevaEtiqueta() => $"L{siguienteEtiqueta++}";
    private static string FormatearLiteral(LiteralAST literal) => literal.Tipo == TipoDato.Texto ? $"\"{literal.Valor}\"" : literal.Valor;
    private static string TextoOperador(TipoToken operador) => operador switch
    {
        TipoToken.OperadorSuma => "+", TipoToken.OperadorResta => "-", TipoToken.OperadorMultiplicacion => "*", TipoToken.OperadorDivision => "/", TipoToken.OperadorModulo => "%", TipoToken.OperadorIgualdad => "==", TipoToken.OperadorDiferencia => "!=", TipoToken.OperadorMenor => "<", TipoToken.OperadorMenorOIgual => "<=", TipoToken.OperadorMayor => ">", TipoToken.OperadorMayorOIgual => ">=", TipoToken.OperadorAnd => "&&", TipoToken.OperadorOr => "||", TipoToken.OperadorNot => "!", _ => operador.ToString()
    };
}



