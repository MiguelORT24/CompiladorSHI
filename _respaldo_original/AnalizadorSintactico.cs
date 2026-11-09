namespace Compilador.Core;
public sealed class AnalizadorSintactico
{
    private readonly List<ErrorCompilador> errores = [];
    private List<Token> tokens = [];
    private int actual;
    public IReadOnlyList<ErrorCompilador> Errores => errores;
    public ProgramaAST? Arbol { get; private set; }
    public void Analizar(List<Token> tokensEntrada)
    {
        ArgumentNullException.ThrowIfNull(tokensEntrada);
        tokens = tokensEntrada; actual = 0; errores.Clear();
        var sentencias = new List<NodoSentenciaAST>();
        while (!EsFinDeTexto())
        {
            try { sentencias.Add(AnalizarInstruccion()); }
            catch (ExcepcionSintactica) { Sincronizar(); }
        }
        Arbol = new ProgramaAST(sentencias);
    }

    private NodoSentenciaAST AnalizarInstruccion()
    {
        if (Coincide(TipoToken.DelimitadorPuntoYComa)) return new BloqueAST(Anterior().Linea, []);
        if (EsTipoDato(Mirar())) return AnalizarDeclaracion();
        if (CoincidePalabra("if")) return AnalizarIf(Anterior().Linea);
        if (CoincidePalabra("while")) return AnalizarWhile(Anterior().Linea);
        if (CoincidePalabra("for")) return AnalizarFor(Anterior().Linea);
        if (CoincidePalabra("return"))
        {
            var linea = Anterior().Linea; var expresion = Comprobar(TipoToken.DelimitadorPuntoYComa) ? null : AnalizarExpresion();
            Consumir(TipoToken.DelimitadorPuntoYComa, "Se esperaba ';' después de return.");
            return new RetornoAST(linea, expresion);
        }
        if (CoincidePalabra("leer"))
        {
            var linea = Anterior().Linea;
            Consumir(TipoToken.DelimitadorParentesisAbierto, "Se esperaba '(' después de leer.");
            var nombre = Consumir(TipoToken.Identificador, "Se esperaba el nombre de una variable dentro de leer.");
            Consumir(TipoToken.DelimitadorParentesisCerrado, "Se esperaba ')' después de la variable de leer.");
            ConsumirFinDeInstruccion("Se esperaba ';' después de leer.");
            return new LecturaAST(linea, nombre.Lexema);
        }
        if (CoincidePalabra("escribir"))
        {
            var linea = Anterior().Linea;
            Consumir(TipoToken.DelimitadorParentesisAbierto, "Se esperaba '(' después de escribir.");
            var expresion = AnalizarExpresion();
            Consumir(TipoToken.DelimitadorParentesisCerrado, "Se esperaba ')' después de la expresión de escribir.");
            ConsumirFinDeInstruccion("Se esperaba ';' después de escribir.");
            return new EscrituraAST(linea, expresion);
        }
        if (Comprobar(TipoToken.Identificador) && ComprobarSiguiente(TipoToken.OperadorAsignacion)) return AnalizarAsignacion(true);
        AgregarError(Mirar(), "Se esperaba una declaración, asignación o estructura de control."); throw new ExcepcionSintactica();
    }

    private DeclaracionAST AnalizarDeclaracion()
    {
        var tipoToken = Avanzar(); var tipo = ConvertirTipo(tipoToken.Lexema);
        var nombre = Consumir(TipoToken.Identificador, "Se esperaba un identificador después del tipo.");
        var inicializador = Coincide(TipoToken.OperadorAsignacion) ? AnalizarExpresion() : null;
        ConsumirFinDeInstruccion("Se esperaba ';' al final de la declaración.");
        return new DeclaracionAST(tipoToken.Linea, nombre.Lexema, tipo, inicializador);
    }

    private AsignacionAST AnalizarAsignacion(bool exigePuntoYComa)
    {
        var nombre = Consumir(TipoToken.Identificador, "Se esperaba un identificador en la asignación.");
        Consumir(TipoToken.OperadorAsignacion, "Se esperaba '=' en la asignación.");
        var expresion = AnalizarExpresion();
        if (exigePuntoYComa) ConsumirFinDeInstruccion("Se esperaba ';' después de la asignación.");
        return new AsignacionAST(nombre.Linea, nombre.Lexema, expresion);
    }

    private CondicionalAST AnalizarIf(int linea)
    {
        Consumir(TipoToken.DelimitadorParentesisAbierto, "Se esperaba '(' después de if."); var condicion = AnalizarExpresion();
        ConsumirCierreDeCabecera("Se esperaba ')' para cerrar la condición."); var entonces = AnalizarBloque();
        return new CondicionalAST(linea, condicion, entonces, CoincidePalabra("else") ? AnalizarBloque() : null);
    }

    private BucleMientrasAST AnalizarWhile(int linea)
    {
        Consumir(TipoToken.DelimitadorParentesisAbierto, "Se esperaba '(' después de while."); var condicion = AnalizarExpresion();
        ConsumirCierreDeCabecera("Se esperaba ')' para cerrar la condición.");
        return new BucleMientrasAST(linea, condicion, AnalizarBloque());
    }
    private BucleParaAST AnalizarFor(int linea)
    {
        Consumir(TipoToken.DelimitadorParentesisAbierto, "Se esperaba '(' después de for.");
        NodoSentenciaAST? inicializacion = null;
        if (EsTipoDato(Mirar())) inicializacion = AnalizarDeclaracion();
        else if (!Comprobar(TipoToken.DelimitadorPuntoYComa)) { inicializacion = AnalizarAsignacion(false); Consumir(TipoToken.DelimitadorPuntoYComa, "Se esperaba ';' después de la inicialización del for."); }
        else Avanzar();
        NodoExpresionAST? condicion = Comprobar(TipoToken.DelimitadorPuntoYComa) ? null : AnalizarExpresion();
        Consumir(TipoToken.DelimitadorPuntoYComa, "Se esperaba ';' después de la condición del for.");
        NodoSentenciaAST? incremento = null;
        if (!Comprobar(TipoToken.DelimitadorParentesisCerrado)) incremento = ComprobarIncremento() ? AnalizarIncremento() : AnalizarAsignacion(false);
        ConsumirCierreDeCabecera("Se esperaba ')' para cerrar el encabezado del for.");
        return new BucleParaAST(linea, inicializacion, condicion, incremento, AnalizarBloque());
    }

    private bool ComprobarIncremento() => Comprobar(TipoToken.Identificador) && ComprobarSiguiente(TipoToken.OperadorSuma) && ComprobarDosAdelante(TipoToken.OperadorSuma);
    private AsignacionAST AnalizarIncremento() { var nombre = Avanzar(); Avanzar(); Avanzar(); return new AsignacionAST(nombre.Linea, nombre.Lexema, new ExpresionBinariaAST(nombre.Linea, new VariableAST(nombre.Linea, nombre.Lexema), TipoToken.OperadorSuma, new LiteralAST(nombre.Linea, TipoDato.Entero, "1"))); }

    private BloqueAST AnalizarBloque()
    {
        var llave = Consumir(TipoToken.DelimitadorLlaveAbierta, "Se esperaba '{' para iniciar el bloque."); var sentencias = new List<NodoSentenciaAST>();
        while (!Comprobar(TipoToken.DelimitadorLlaveCerrada) && !EsFinDeTexto()) try { sentencias.Add(AnalizarInstruccion()); } catch (ExcepcionSintactica) { Sincronizar(); }
        ConsumirCierreDeBloque(); return new BloqueAST(llave.Linea, sentencias);
    }

    private NodoExpresionAST AnalizarExpresion() => AnalizarOr();
    private NodoExpresionAST AnalizarOr() { var e = AnalizarAnd(); while (Coincide(TipoToken.OperadorOr)) e = Binario(e, Anterior(), AnalizarAnd()); return e; }
    private NodoExpresionAST AnalizarAnd() { var e = AnalizarIgualdad(); while (Coincide(TipoToken.OperadorAnd)) e = Binario(e, Anterior(), AnalizarIgualdad()); return e; }
    private NodoExpresionAST AnalizarIgualdad() { var e = AnalizarComparacion(); while (Coincide(TipoToken.OperadorIgualdad, TipoToken.OperadorDiferencia)) e = Binario(e, Anterior(), AnalizarComparacion()); return e; }
    private NodoExpresionAST AnalizarComparacion() { var e = AnalizarTermino(); while (Coincide(TipoToken.OperadorMenor, TipoToken.OperadorMenorOIgual, TipoToken.OperadorMayor, TipoToken.OperadorMayorOIgual)) e = Binario(e, Anterior(), AnalizarTermino()); return e; }
    private NodoExpresionAST AnalizarTermino() { var e = AnalizarFactor(); while (Coincide(TipoToken.OperadorSuma, TipoToken.OperadorResta)) e = Binario(e, Anterior(), AnalizarFactor()); return e; }
    private NodoExpresionAST AnalizarFactor() { var e = AnalizarUnario(); while (Coincide(TipoToken.OperadorMultiplicacion, TipoToken.OperadorDivision, TipoToken.OperadorModulo)) e = Binario(e, Anterior(), AnalizarUnario()); return e; }
    private NodoExpresionAST Binario(NodoExpresionAST izquierda, Token operador, NodoExpresionAST derecha) => new ExpresionBinariaAST(operador.Linea, izquierda, operador.Tipo, derecha);
    private NodoExpresionAST AnalizarUnario() { if (Coincide(TipoToken.OperadorNot, TipoToken.OperadorResta, TipoToken.OperadorSuma)) return new ExpresionUnariaAST(Anterior().Linea, Anterior().Tipo, AnalizarUnario()); return AnalizarPrimario(); }
    private NodoExpresionAST AnalizarPrimario()
    {
        if (Coincide(TipoToken.Identificador)) return new VariableAST(Anterior().Linea, Anterior().Lexema);
        if (Coincide(TipoToken.CadenaNoCerrada))
        {
            AgregarError(Anterior(), "Se esperaba cierre de cadena literal '\"' antes de finalizar la instrucción.");
            throw new ExcepcionSintactica();
        }
        if (Coincide(TipoToken.LiteralEntero, TipoToken.LiteralDecimal, TipoToken.LiteralTexto, TipoToken.LiteralBooleano)) return new LiteralAST(Anterior().Linea, ConvertirTipoLiteral(Anterior().Tipo), Anterior().Lexema);
        if (Coincide(TipoToken.DelimitadorParentesisAbierto)) { var e = AnalizarExpresion(); Consumir(TipoToken.DelimitadorParentesisCerrado, "Se esperaba ')' después de la expresión."); return e; }
        AgregarError(Mirar(), "Se esperaba una expresión."); throw new ExcepcionSintactica();
    }

    private Token Consumir(TipoToken tipo, string mensaje) { if (Comprobar(tipo)) return Avanzar(); AgregarError(Mirar(), mensaje); throw new ExcepcionSintactica(); }
    private Token ConsumirFinDeInstruccion(string mensaje) { if (Comprobar(TipoToken.DelimitadorPuntoYComa)) return Avanzar(); AgregarError(Anterior(), mensaje); throw new ExcepcionSintactica(); }
    private Token ConsumirCierreDeCabecera(string mensaje) { if (Comprobar(TipoToken.DelimitadorParentesisCerrado)) return Avanzar(); AgregarError(Anterior(), mensaje); throw new ExcepcionSintactica(); }
    private Token ConsumirCierreDeBloque() { if (Comprobar(TipoToken.DelimitadorLlaveCerrada)) return Avanzar(); AgregarError(Anterior(), "Se esperaba '}' para cerrar el bloque de código."); throw new ExcepcionSintactica(); }
    private bool CoincidePalabra(string palabra) => ComprobarPalabra(palabra) && Avanzar() is not null;
    private bool ComprobarPalabra(string palabra) => Comprobar(TipoToken.PalabraReservada) && Mirar().Lexema == palabra;
    private bool EsTipoDato(Token token) => token.Tipo == TipoToken.PalabraReservada && token.Lexema is "int" or "float" or "string" or "bool";
    private bool Coincide(params TipoToken[] tipos) { foreach (var tipo in tipos) if (Comprobar(tipo)) { Avanzar(); return true; } return false; }
    private bool Comprobar(TipoToken tipo) => !EsFinDeTexto() && Mirar().Tipo == tipo;
    private bool ComprobarSiguiente(TipoToken tipo) => actual + 1 < tokens.Count && tokens[actual + 1].Tipo == tipo;
    private bool ComprobarDosAdelante(TipoToken tipo) => actual + 2 < tokens.Count && tokens[actual + 2].Tipo == tipo;
    private Token Avanzar() { if (actual < tokens.Count) actual++; return Anterior(); }
    private bool EsFinDeTexto() => actual >= tokens.Count || tokens[actual].Tipo == TipoToken.FinDeArchivo;
    private Token Mirar() => tokens.Count == 0 ? new Token(TipoToken.FinDeArchivo, string.Empty, 1, 1) : tokens[Math.Min(actual, tokens.Count - 1)];
    private Token Anterior() => tokens[Math.Max(0, actual - 1)];
    private void AgregarError(Token token, string mensaje) => errores.Add(new ErrorCompilador(TipoErrorCompilador.Sintactico, token.Linea, token.Columna, mensaje));
    //private void Sincronizar()
    //{
    //    if (!EsFinDeTexto()) Avanzar();
    //    while (!EsFinDeTexto())
    //    {
    //        if (Anterior().Tipo == TipoToken.DelimitadorPuntoYComa || Comprobar(TipoToken.DelimitadorLlaveCerrada) || EsInicio(Mirar())) return;
    //        if (Comprobar(TipoToken.DelimitadorLlaveAbierta))
    //        {
    //            SaltarBloque();
    //            return;
    //        }
    //        Avanzar();
    //    }
    //}
    private void Sincronizar()
    {
        // Si ya estamos parados en el inicio de otra sentencia (ej. 'string', 'int', 'while'), no descartar nada
        if (EsInicio(Mirar())) return;

        if (!EsFinDeTexto()) Avanzar();

        while (!EsFinDeTexto())
        {
            // Si el token anterior fue ';' o estamos en el inicio de una nueva sentencia, detener sincronización
            if (Anterior().Tipo == TipoToken.DelimitadorPuntoYComa ||
                Comprobar(TipoToken.DelimitadorLlaveCerrada) ||
                EsInicio(Mirar()))
            {
                return;
            }

            if (Comprobar(TipoToken.DelimitadorLlaveAbierta))
            {
                SaltarBloque();
                return;
            }

            Avanzar();
        }
    }
    private void SaltarBloque()
    {
        var profundidad = 0;
        while (!EsFinDeTexto())
        {
            if (Comprobar(TipoToken.DelimitadorLlaveAbierta)) profundidad++;
            else if (Comprobar(TipoToken.DelimitadorLlaveCerrada))
            {
                profundidad--;
                Avanzar();
                if (profundidad == 0) return;
                continue;
            }
            Avanzar();
        }
    }
    private static bool EsInicio(Token t) => t.Tipo == TipoToken.PalabraReservada && t.Lexema is "int" or "float" or "string" or "bool" or "if" or "while" or "for" or "return" or "leer" or "escribir";
    private static TipoDato ConvertirTipo(string tipo) => tipo switch { "int" => TipoDato.Entero, "float" => TipoDato.Decimal, "bool" => TipoDato.Booleano, "string" => TipoDato.Texto, _ => TipoDato.Desconocido };
    private static TipoDato ConvertirTipoLiteral(TipoToken tipo) => tipo switch { TipoToken.LiteralEntero => TipoDato.Entero, TipoToken.LiteralDecimal => TipoDato.Decimal, TipoToken.LiteralBooleano => TipoDato.Booleano, TipoToken.LiteralTexto => TipoDato.Texto, _ => TipoDato.Desconocido };
    private sealed class ExcepcionSintactica : Exception;
}


