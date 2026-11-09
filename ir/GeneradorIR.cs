using Compilador.Core;

namespace Compilador.IR;

public sealed class GeneradorIR : IVisitanteAST
{
    // Guarda las instrucciones generadas.
    private readonly List<InstruccionIR> instrucciones = [];
    // Controla los temporales y las etiquetas.
    private int siguienteTemporal = 1;
    private int siguienteEtiqueta = 1;

    // Método cuyo cuerpo se traduce a IR (ver BuscarPuntoDeEntrada).
    private MetodoAST? puntoDeEntrada;

    // Destinos de break / continue del ciclo que se está generando. 'Continuar' se crea solo si hace falta.
    private sealed class ContextoBucle { public string Romper = ""; public string? Continuar; }
    private readonly Stack<ContextoBucle> bucles = new();

    public IReadOnlyList<InstruccionIR> Instrucciones => instrucciones;

    public IReadOnlyList<InstruccionIR> Generar(ProgramaAST arbol)
    {
        ArgumentNullException.ThrowIfNull(arbol);
        instrucciones.Clear();
        siguienteTemporal = 1;
        siguienteEtiqueta = 1;
        bucles.Clear();
        puntoDeEntrada = BuscarPuntoDeEntrada(arbol);
        arbol.Aceptar(this);
        return instrucciones;
    }

    /// <summary>
    /// Punto de entrada del programa: el método 'Main' si existe; en otro caso, el primer método declarado.
    /// Como todavía no hay llamadas entre métodos, solo el punto de entrada puede ejecutarse; los demás
    /// se validan sintáctica y semánticamente pero no generan IR.
    /// </summary>
    private static MetodoAST? BuscarPuntoDeEntrada(ProgramaAST arbol)
    {
        var metodos = arbol.Sentencias.OfType<ClaseAST>().SelectMany(clase => clase.Metodos).ToList();
        return metodos.FirstOrDefault(metodo => metodo.Nombre == "Main") ?? metodos.FirstOrDefault();
    }

    public void Visitar(ProgramaAST nodo) { foreach (var sentencia in nodo.Sentencias) sentencia.Aceptar(this); }
    public void Visitar(BloqueAST nodo) { foreach (var sentencia in nodo.Sentencias) sentencia.Aceptar(this); }

    public void Visitar(DeclaracionAST nodo)
    {
        if (nodo.Inicializador is not null) EmitirAsignacion(nodo.Nombre, nodo.Inicializador);
    }

    public void Visitar(AsignacionAST nodo) => EmitirAsignacion(nodo.Nombre, nodo.Expresion);

    // using / clase / método: no producen instrucciones por sí mismos, solo organizan el programa.
    public void Visitar(UsingAST nodo) { }

    public void Visitar(SecuenciaAST nodo) { foreach (var sentencia in nodo.Sentencias) sentencia.Aceptar(this); }

    // Llamada usada como sentencia: se evalúa por sus efectos (p. ej. Console.ReadLine() → READ tN).
    public void Visitar(SentenciaExpresionAST nodo) => GenerarExpresion(nodo.Llamada);

    public void Visitar(RomperAST nodo) => Emitir("GOTO", resultado: bucles.Peek().Romper);

    public void Visitar(ContinuarAST nodo)
    {
        var contexto = bucles.Peek();
        contexto.Continuar ??= NuevaEtiqueta();
        Emitir("GOTO", resultado: contexto.Continuar);
    }

    public void Visitar(ClaseAST nodo) { foreach (var metodo in nodo.Metodos) metodo.Aceptar(this); }

    public void Visitar(MetodoAST nodo)
    {
        if (ReferenceEquals(nodo, puntoDeEntrada)) nodo.Cuerpo.Aceptar(this);
    }

    /// <summary>
    /// Emite 'destino = expresión'. Optimización de mirilla: si la expresión es solo una lectura
    /// (Console.ReadLine() o int.Parse(Console.ReadLine())) se emite directamente 'READ destino'
    /// en lugar de 'READ tN' seguido de '= tN, destino'.
    /// </summary>
    private void EmitirAsignacion(string destino, NodoExpresionAST expresion)
    {
        var antes = instrucciones.Count;
        var valor = GenerarExpresion(expresion);
        // Solo si esta misma expresión acaba de emitir 'READ tN' (y 'valor' es ese temporal, no una variable).
        if (instrucciones.Count > antes && EsTemporal(valor) && instrucciones[^1] is { Operador: "READ" } lectura && lectura.Resultado == valor)
        {
            instrucciones[^1] = new InstruccionIR(lectura.Numero, "READ", resultado: destino);
            if (valor == $"t{siguienteTemporal - 1}") siguienteTemporal--; // el temporal ya no se usa: se reutiliza su número
            return;
        }
        Emitir("=", valor, resultado: destino);
    }

    public void Visitar(CondicionalAST nodo)
    {
        // saltamos a la etiqueta falsa si la condición no se cumple
        var falsa = NuevaEtiqueta();
        Emitir("IF_FALSE", GenerarExpresion(nodo.Condicion), resultado: falsa);
        nodo.Entonces.Aceptar(this);
        if (nodo.SiNo is null) { Emitir("LABEL", resultado: falsa); return; }
        // creamos las etiquetas para separar el if, el else y el final
        var fin = NuevaEtiqueta();
        Emitir("GOTO", resultado: fin);
        Emitir("LABEL", resultado: falsa);
        nodo.SiNo.Aceptar(this);
        Emitir("LABEL", resultado: fin);
    }

    public void Visitar(BucleMientrasAST nodo)
    {
        var inicio = NuevaEtiqueta(); var fin = NuevaEtiqueta();
        Emitir("LABEL", resultado: inicio);
        Emitir("IF_FALSE", GenerarExpresion(nodo.Condicion), resultado: fin);
        bucles.Push(new ContextoBucle { Romper = fin, Continuar = inicio });
        nodo.Cuerpo.Aceptar(this);
        bucles.Pop();
        Emitir("GOTO", resultado: inicio);
        Emitir("LABEL", resultado: fin);
    }

    public void Visitar(BucleParaAST nodo)
    {
        nodo.Inicializacion?.Aceptar(this);
        var inicio = NuevaEtiqueta(); var fin = NuevaEtiqueta();
        Emitir("LABEL", resultado: inicio);
        if (nodo.Condicion is not null) Emitir("IF_FALSE", GenerarExpresion(nodo.Condicion), resultado: fin);
        var contexto = new ContextoBucle { Romper = fin };
        bucles.Push(contexto);
        nodo.Cuerpo.Aceptar(this);
        bucles.Pop();
        if (contexto.Continuar is not null) Emitir("LABEL", resultado: contexto.Continuar); // 'continue' salta al incremento
        nodo.Incremento?.Aceptar(this);
        Emitir("GOTO", resultado: inicio);
        Emitir("LABEL", resultado: fin);
    }

    public void Visitar(RetornoAST nodo)
    {
        if (nodo.Expresion is null) Emitir("RETURN");
        else Emitir("RETURN", GenerarExpresion(nodo.Expresion));
    }

    public void Visitar(LecturaAST nodo) => Emitir("READ", resultado: nodo.Nombre);

    public void Visitar(EscrituraAST nodo) => Emitir("PRINT", GenerarExpresion(nodo.Expresion));

    public TipoDato Visitar(LiteralAST nodo) => nodo.Tipo;
    public TipoDato Visitar(VariableAST nodo) => TipoDato.Desconocido;
    public TipoDato Visitar(ExpresionBinariaAST nodo) => TipoDato.Desconocido;
    public TipoDato Visitar(ExpresionUnariaAST nodo) => TipoDato.Desconocido;
    public TipoDato Visitar(LlamadaAST nodo) => TipoDato.Desconocido;

    private string GenerarExpresion(NodoExpresionAST expresion) => expresion switch
    {
        LiteralAST literal => FormatearLiteral(literal),
        VariableAST variable => variable.Nombre,
        ExpresionUnariaAST unaria => GenerarUnaria(unaria),
        ExpresionBinariaAST binaria => GenerarBinaria(binaria),
        LlamadaAST llamada => GenerarLlamada(llamada),
        _ => string.Empty
    };

    /// <summary>
    /// Traduce las llamadas conocidas:
    ///   Console.ReadLine()  →  READ tN          (el backend la convierte en INT 21H / AH=0Ah vía read_int)
    ///   int.Parse(x)        →  x                (identidad: la rutina read_int ya entrega un entero)
    /// </summary>
    private string GenerarLlamada(LlamadaAST llamada)
    {
        switch (llamada.NombreCompleto)
        {
            case "Console.ReadLine":
            case "ReadLine":
                var temporal = NuevoTemporal();
                Emitir("READ", resultado: temporal);
                return temporal;
            case "int.Parse":
                return GenerarExpresion(llamada.Argumentos[0]);
            default:
                throw new InvalidOperationException($"No hay traducción a IR para la llamada '{llamada.NombreCompleto}'.");
        }
    }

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
            case SecuenciaAST secuencia:
                foreach (var item in secuencia.Sentencias) RecorrerPostfijas(item, resultado);
                break;
            case ClaseAST clase:
                foreach (var metodo in clase.Metodos) RecorrerPostfijas(metodo, resultado);
                break;
            case MetodoAST metodo:
                RecorrerPostfijas(metodo.Cuerpo, resultado);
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
            case LlamadaAST llamada:
                foreach (var argumento in llamada.Argumentos) AgregarPostfija(argumento, partes);
                partes.Add(llamada.NombreCompleto);
                break;
            case ExpresionBinariaAST binaria: 
                AgregarPostfija(binaria.Izquierda, partes); 
                AgregarPostfija(binaria.Derecha, partes); 
                partes.Add(TextoOperador(binaria.Operador)); 
                break;
        }
    }

    private void Emitir(string operador, string argumento1 = "", string argumento2 = "", string resultado = "") => instrucciones.Add(new InstruccionIR(instrucciones.Count + 1, operador, argumento1, argumento2, resultado));
    private static bool EsTemporal(string valor) => valor.Length > 1 && valor[0] == 't' && valor[1..].All(char.IsDigit);
    private string NuevoTemporal() => $"t{siguienteTemporal++}";
    private string NuevaEtiqueta() => $"L{siguienteEtiqueta++}";
    private static string FormatearLiteral(LiteralAST literal) => literal.Tipo == TipoDato.Texto ? $"\"{literal.Valor}\"" : literal.Valor;
    private static string TextoOperador(TipoToken operador) => operador switch
    {
        TipoToken.OperadorSuma => "+", TipoToken.OperadorResta => "-", TipoToken.OperadorMultiplicacion => "*", TipoToken.OperadorDivision => "/", TipoToken.OperadorModulo => "%", TipoToken.OperadorIgualdad => "==", TipoToken.OperadorDiferencia => "!=", TipoToken.OperadorMenor => "<", TipoToken.OperadorMenorOIgual => "<=", TipoToken.OperadorMayor => ">", TipoToken.OperadorMayorOIgual => ">=", TipoToken.OperadorAnd => "&&", TipoToken.OperadorOr => "||", TipoToken.OperadorNot => "!", _ => operador.ToString()
    };
}



