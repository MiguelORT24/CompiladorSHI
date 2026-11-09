namespace Compilador.Core;
public sealed class AnalizadorSemantico : IVisitanteAST
{
    private readonly List<string> errores = [];
    // Contexto del método que se está analizando (para validar 'return'). Fuera de un método no se valida el retorno.
    private bool dentroDeMetodo;
    private TipoDato? tipoRetornoActual; // null = void
    private int profundidadBucle;        // para validar break / continue
    public TablaSimbolos TablaSimbolos { get; private set; } = new();
    public IReadOnlyList<string> Errores => errores;
    public void Analizar(ProgramaAST arbol)
    {
        ArgumentNullException.ThrowIfNull(arbol);
        errores.Clear();
        dentroDeMetodo = false;
        tipoRetornoActual = null;
        profundidadBucle = 0;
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

    // 'tN' (temporales) y 'LN' (etiquetas) los usa el código intermedio: una variable con ese nombre chocaría con ellos.
    private static bool EsNombreReservado(string nombre) =>
        nombre.Length > 1 && (nombre[0] == 't' || nombre[0] == 'L') && nombre[1..].All(char.IsDigit);

    private void ValidarNombreVariable(string nombre, int linea)
    {
        if (EsNombreReservado(nombre))
            AgregarError(linea, $"El identificador '{nombre}' está reservado por el compilador (temporales tN y etiquetas LN del código intermedio); use otro nombre.");
    }

    public void Visitar(DeclaracionAST nodo)
    {
        ValidarNombreVariable(nodo.Nombre, nodo.Linea);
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
        profundidadBucle++;
        try { nodo.Cuerpo.Aceptar(this); } finally { profundidadBucle--; }
    }

    public void Visitar(BucleParaAST nodo)
    {
        TablaSimbolos.EntrarAmbito("For");
        try
        {
            nodo.Inicializacion?.Aceptar(this);
            if (nodo.Condicion is not null) ComprobarCondicion(nodo.Condicion, nodo.Linea, "for");
            nodo.Incremento?.Aceptar(this);
            profundidadBucle++;
            try { nodo.Cuerpo.Aceptar(this); } finally { profundidadBucle--; }
        }
        finally { TablaSimbolos.SalirAmbito(); }
    }

    public void Visitar(RetornoAST nodo)
    {
        var tipo = nodo.Expresion?.Aceptar(this);
        if (!dentroDeMetodo) return; // 'return' suelto (programas sin clase): no hay tipo de retorno que validar

        if (tipoRetornoActual is null)
        {
            if (nodo.Expresion is not null) AgregarError(nodo.Linea, "Un método void no puede devolver un valor.");
        }
        else if (nodo.Expresion is null)
            AgregarError(nodo.Linea, $"El método debe devolver un valor de tipo {tipoRetornoActual}.");
        else if (tipo != TipoDato.Desconocido && tipo != tipoRetornoActual)
            AgregarError(nodo.Linea, $"Tipo de retorno incompatible: se esperaba {tipoRetornoActual} y se recibió {tipo}.");
    }

    public void Visitar(SecuenciaAST nodo) { foreach (var sentencia in nodo.Sentencias) sentencia.Aceptar(this); }

    public void Visitar(SentenciaExpresionAST nodo) => nodo.Llamada.Aceptar(this);

    public void Visitar(RomperAST nodo)
    {
        if (profundidadBucle == 0) AgregarError(nodo.Linea, "'break' solo puede usarse dentro de un ciclo (while o for).");
    }

    public void Visitar(ContinuarAST nodo)
    {
        if (profundidadBucle == 0) AgregarError(nodo.Linea, "'continue' solo puede usarse dentro de un ciclo (while o for).");
    }

    // 'using System;' solo documenta dependencias; no introduce símbolos ni genera código.
    public void Visitar(UsingAST nodo) { }

    public void Visitar(ClaseAST nodo)
    {
        var nombres = new HashSet<string>(StringComparer.Ordinal);
        foreach (var metodo in nodo.Metodos)
        {
            if (!nombres.Add(metodo.Nombre))
                AgregarError(metodo.Linea, $"El método '{metodo.Nombre}' ya está definido en la clase '{nodo.Nombre}' (no se admite sobrecarga).");
            metodo.Aceptar(this);
        }
    }

    public void Visitar(MetodoAST nodo)
    {
        var enMetodoAnterior = dentroDeMetodo;
        var retornoAnterior = tipoRetornoActual;
        dentroDeMetodo = true;
        tipoRetornoActual = nodo.TipoRetorno;
        TablaSimbolos.EntrarAmbito($"Método {nodo.Nombre}");
        try
        {
            foreach (var parametro in nodo.Parametros)
                ValidarNombreVariable(parametro.Nombre, parametro.Linea);
            foreach (var parametro in nodo.Parametros)
                if (!TablaSimbolos.Declarar(parametro.Nombre, parametro.Tipo, parametro.Linea))
                    AgregarError(parametro.Linea, $"El parámetro '{parametro.Nombre}' está repetido en el método '{nodo.Nombre}'.");
            nodo.Cuerpo.Aceptar(this);
        }
        finally
        {
            TablaSimbolos.SalirAmbito();
            dentroDeMetodo = enMetodoAnterior;
            tipoRetornoActual = retornoAnterior;
        }
    }

    /// <summary>
    /// Catálogo de llamadas que el compilador sabe traducir:
    ///   Console.ReadLine()  : string  (se traduce a una lectura READ)
    ///   int.Parse(string)   : int     (conversión identidad: la lectura del backend ya es numérica)
    /// </summary>
    public TipoDato Visitar(LlamadaAST nodo)
    {
        var tipos = nodo.Argumentos.Select(argumento => argumento.Aceptar(this)).ToList();
        switch (nodo.NombreCompleto)
        {
            case "Console.ReadLine":
                if (tipos.Count != 0) AgregarError(nodo.Linea, "'Console.ReadLine' no recibe argumentos.");
                return TipoDato.Texto;

            case "ReadLine": // forma corta del lenguaje: lee un entero directamente (int a = ReadLine();)
                if (tipos.Count != 0) AgregarError(nodo.Linea, "'ReadLine' no recibe argumentos.");
                return TipoDato.Entero;

            case "int.Parse":
                if (tipos.Count != 1) AgregarError(nodo.Linea, "'int.Parse' requiere exactamente un argumento.");
                else if (nodo.Argumentos[0] is LlamadaAST { NombreCompleto: "ReadLine" }) { } // int.Parse(ReadLine()) también es válido
                else if (tipos[0] != TipoDato.Texto && tipos[0] != TipoDato.Desconocido)
                    AgregarError(nodo.Linea, $"'int.Parse' espera un argumento string y recibió {tipos[0]}.");
                return TipoDato.Entero;

            default:
                AgregarError(nodo.Linea, $"El método '{nodo.NombreCompleto}' no está soportado por este compilador.");
                return TipoDato.Desconocido;
        }
    }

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



