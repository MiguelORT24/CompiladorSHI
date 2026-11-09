namespace Compilador.Core;
public sealed class AnalizadorSemantico : IVisitanteAST
{
    private readonly List<string> errores = [];
    public TablaSimbolos TablaSimbolos { get; private set; } = new();
    public IReadOnlyList<string> Errores => errores;
    public void Analizar(ProgramaAST arbol)
    {
        ArgumentNullException.ThrowIfNull(arbol);
        errores.Clear();
        TablaSimbolos = new TablaSimbolos();
        arbol.Aceptar(this);
    }

    public void Visitar(ProgramaAST nodo) { foreach (var sentencia in nodo.Sentencias) sentencia.Aceptar(this); }
    public void Visitar(BloqueAST nodo)
    {
        TablaSimbolos.EntrarAmbito();
        try { foreach (var sentencia in nodo.Sentencias) sentencia.Aceptar(this); }
        finally { TablaSimbolos.SalirAmbito(); }
    }

    public void Visitar(DeclaracionAST nodo)
    {
        if (!TablaSimbolos.Declarar(nodo.Nombre, nodo.Tipo, nodo.Linea))
            AgregarError(nodo.Linea, $"La variable '{nodo.Nombre}' ya fue declarada en este ámbito.");
        if (nodo.Inicializador is not null) ComprobarAsignacion(nodo.Tipo, nodo.Inicializador.Aceptar(this), nodo.Linea, nodo.Nombre);
    }

    public void Visitar(AsignacionAST nodo)
    {
        var simbolo = TablaSimbolos.Buscar(nodo.Nombre);
        if (simbolo is null)
        {
            AgregarError(nodo.Linea, $"La variable '{nodo.Nombre}' no está declarada.");
            nodo.Expresion.Aceptar(this);
            return;
        }
        ComprobarAsignacion(simbolo.TipoDato, nodo.Expresion.Aceptar(this), nodo.Linea, nodo.Nombre);
    }

    public void Visitar(CondicionalAST nodo)
    {
        ComprobarCondicion(nodo.Condicion, nodo.Linea, "if");
        nodo.Entonces.Aceptar(this);
        nodo.SiNo?.Aceptar(this);
    }

    public void Visitar(BucleMientrasAST nodo)
    {
        ComprobarCondicion(nodo.Condicion, nodo.Linea, "while");
        nodo.Cuerpo.Aceptar(this);
    }

    public void Visitar(BucleParaAST nodo)
    {
        TablaSimbolos.EntrarAmbito("For");
        try
        {
            nodo.Inicializacion?.Aceptar(this);
            if (nodo.Condicion is not null) ComprobarCondicion(nodo.Condicion, nodo.Linea, "for");
            nodo.Incremento?.Aceptar(this);
            nodo.Cuerpo.Aceptar(this);
        }
        finally { TablaSimbolos.SalirAmbito(); }
    }

    public void Visitar(RetornoAST nodo) => nodo.Expresion?.Aceptar(this);

    public void Visitar(LecturaAST nodo)
    {
        var simbolo = TablaSimbolos.Buscar(nodo.Nombre);
        if (simbolo is null)
            AgregarError(nodo.Linea, $"La variable '{nodo.Nombre}' no está declarada.");
        else if (simbolo.TipoDato != TipoDato.Entero)
            AgregarError(nodo.Linea, $"La lectura solo admite variables int; '{nodo.Nombre}' es de tipo {simbolo.TipoDato}.");
    }

    public void Visitar(EscrituraAST nodo)
    {
        var tipo = nodo.Expresion.Aceptar(this);
        if (tipo != TipoDato.Entero && tipo != TipoDato.Desconocido)
            AgregarError(nodo.Linea, $"La impresión solo admite expresiones int; se recibió {tipo}.");
    }

    public TipoDato Visitar(LiteralAST nodo) => nodo.Tipo;

    public TipoDato Visitar(VariableAST nodo)
    {
        var simbolo = TablaSimbolos.Buscar(nodo.Nombre);
        if (simbolo is null)
        {
            AgregarError(nodo.Linea, $"La variable '{nodo.Nombre}' no está declarada.");
            return TipoDato.Desconocido;
        }
        return simbolo.TipoDato;
    }

    public TipoDato Visitar(ExpresionBinariaAST nodo)
    {
        var izquierda = nodo.Izquierda.Aceptar(this);
        var derecha = nodo.Derecha.Aceptar(this);
        if (izquierda == TipoDato.Desconocido || derecha == TipoDato.Desconocido) return TipoDato.Desconocido;

        if (nodo.Operador is TipoToken.OperadorSuma or TipoToken.OperadorResta or TipoToken.OperadorMultiplicacion or TipoToken.OperadorDivision or TipoToken.OperadorModulo)
        {
            if (!EsNumerico(izquierda) || !EsNumerico(derecha) || izquierda != derecha)
            {
                AgregarError(nodo.Linea, $"El operador '{TextoOperador(nodo.Operador)}' no es compatible con los tipos {izquierda} y {derecha}.");
                return TipoDato.Desconocido;
            }
            return izquierda;
        }

        if (nodo.Operador is TipoToken.OperadorMenor or TipoToken.OperadorMenorOIgual or TipoToken.OperadorMayor or TipoToken.OperadorMayorOIgual)
        {
            if (!EsNumerico(izquierda) || !EsNumerico(derecha) || izquierda != derecha)
                AgregarError(nodo.Linea, $"El operador relacional no es compatible con los tipos {izquierda} y {derecha}.");
            return TipoDato.Booleano;
        }

        if (nodo.Operador is TipoToken.OperadorIgualdad or TipoToken.OperadorDiferencia)
        {
            if (izquierda != derecha) AgregarError(nodo.Linea, $"El operador '{TextoOperador(nodo.Operador)}' requiere operandos del mismo tipo.");
            return TipoDato.Booleano;
        }

        if (nodo.Operador is TipoToken.OperadorAnd or TipoToken.OperadorOr)
        {
            if (izquierda != TipoDato.Booleano || derecha != TipoDato.Booleano)
                AgregarError(nodo.Linea, $"El operador lógico '{TextoOperador(nodo.Operador)}' solo acepta valores bool.");
            return TipoDato.Booleano;
        }
        return TipoDato.Desconocido;
    }

    public TipoDato Visitar(ExpresionUnariaAST nodo)
    {
        var tipo = nodo.Expresion.Aceptar(this);
        if (nodo.Operador == TipoToken.OperadorNot && tipo != TipoDato.Booleano)
            AgregarError(nodo.Linea, "El operador lógico '!' solo acepta valores bool.");
        else if (nodo.Operador is TipoToken.OperadorSuma or TipoToken.OperadorResta && !EsNumerico(tipo))
            AgregarError(nodo.Linea, "El operador unario solo acepta valores numéricos.");
        return nodo.Operador == TipoToken.OperadorNot ? TipoDato.Booleano : tipo;
    }

    private void ComprobarCondicion(NodoExpresionAST expresion, int linea, string estructura)
    {
        if (expresion.Aceptar(this) != TipoDato.Booleano) AgregarError(linea, $"La condición de '{estructura}' debe ser de tipo bool.");
    }

    private void ComprobarAsignacion(TipoDato esperado, TipoDato recibido, int linea, string nombre)
    {
        if (recibido != TipoDato.Desconocido && esperado != recibido)
            AgregarError(linea, $"Incompatibilidad de tipos en la asignación a '{nombre}': se esperaba {esperado} y se recibió {recibido}.");
    }

    private void AgregarError(int linea, string mensaje) => errores.Add($"Error semántico línea {linea}: {mensaje}");
    private static bool EsNumerico(TipoDato tipo) => tipo is TipoDato.Entero or TipoDato.Decimal;
    private static string TextoOperador(TipoToken tipo) => tipo switch
    {
        TipoToken.OperadorSuma => "+", TipoToken.OperadorResta => "-", TipoToken.OperadorMultiplicacion => "*", TipoToken.OperadorDivision => "/", TipoToken.OperadorModulo => "%",
        TipoToken.OperadorIgualdad => "==", TipoToken.OperadorDiferencia => "!=", TipoToken.OperadorAnd => "&&", TipoToken.OperadorOr => "||", _ => tipo.ToString()
    };
}



