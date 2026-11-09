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
            var inicio = actual;
            try { sentencias.Add(AnalizarElementoDeUnidad()); }
            catch (ExcepcionSintactica)
            {
                Sincronizar();
                if (actual == inicio) Avanzar(); // garantiza progreso: nunca se queda en el mismo token
            }
        }
        Arbol = new ProgramaAST(sentencias);
    }

    // ======================================================================================
    //  Unidad de compilación:  CompilationUnit -> ( UsingDirective | ClassDecl | Sentencia )*
    //  Se conservan las sentencias sueltas para que los ejemplos anteriores (sin clase) sigan funcionando.
    // ======================================================================================
    private NodoSentenciaAST AnalizarElementoDeUnidad()
    {
        var inicio = actual;
        if (ComprobarPalabra("using"))
        {
            try { return AnalizarUsing(); }
            catch (ExcepcionSintactica) { RecuperarDirectiva(); return new BloqueAST(Mirar().Linea, []); } // el error ya está registrado
        }
        if (EsModificador(Mirar()) || ComprobarPalabra("class"))
        {
            try { return AnalizarClase(); }
            catch (ExcepcionSintactica) { SincronizarMiembro(inicio); return new BloqueAST(Mirar().Linea, []); } // el error ya está registrado
        }
        return AnalizarInstruccion();
    }

    /// <summary>Tras un error en 'using', descarta hasta el ';' o hasta el inicio del siguiente elemento (using, clase, modificador).</summary>
    private void RecuperarDirectiva()
    {
        while (!EsFinDeTexto() && Anterior().Tipo != TipoToken.DelimitadorPuntoYComa &&
               !EsModificador(Mirar()) && !ComprobarPalabra("class") && !ComprobarPalabra("using"))
            Avanzar();
    }

    /// <summary>UsingDirective -> 'using' Identificador ( '.' Identificador )* ';'</summary>
    private UsingAST AnalizarUsing()
    {
        var palabra = Avanzar(); // 'using'
        var partes = new List<string>
        {
            Consumir(TipoToken.Identificador, "Se esperaba el nombre del espacio de nombres después de 'using'.").Lexema
        };
        while (Coincide(TipoToken.DelimitadorPunto))
            partes.Add(Consumir(TipoToken.Identificador, "Se esperaba un identificador después de '.' en el espacio de nombres.").Lexema);
        ConsumirFinDeInstruccion("Se esperaba ';' después de la directiva using.");
        return new UsingAST(palabra.Linea, string.Join('.', partes));
    }

    /// <summary>ClassDecl -> Modificadores 'class' Identificador '{' MethodDecl* '}'</summary>
    private ClaseAST AnalizarClase()
    {
        var linea = Mirar().Linea;
        var modificadores = AnalizarModificadores();
        ConsumirPalabra("class", "Se esperaba la palabra reservada 'class' (los métodos deben declararse dentro de una clase).");
        var nombre = Consumir(TipoToken.Identificador, "Se esperaba el nombre de la clase.");
        Consumir(TipoToken.DelimitadorLlaveAbierta, "Se esperaba '{' después del nombre de la clase.");

        var metodos = new List<MetodoAST>();
        while (!Comprobar(TipoToken.DelimitadorLlaveCerrada) && !EsFinDeTexto())
        {
            var inicio = actual;
            try { metodos.Add(AnalizarMetodo()); }
            catch (ExcepcionSintactica) { SincronizarMiembro(inicio); }
        }
        Consumir(TipoToken.DelimitadorLlaveCerrada, "Se esperaba '}' para cerrar la clase.");
        return new ClaseAST(linea, modificadores, nombre.Lexema, metodos);
    }

    /// <summary>MethodDecl -> Modificadores ( Tipo | 'void' ) Identificador '(' Parametros? ')' Bloque</summary>
    private MetodoAST AnalizarMetodo()
    {
        var linea = Mirar().Linea;
        var modificadores = AnalizarModificadores();

        TipoDato? tipoRetorno; // null = void
        if (CoincidePalabra("void")) tipoRetorno = null;
        else if (EsTipoDato(Mirar())) tipoRetorno = ConvertirTipo(Avanzar().Lexema);
        else
        {
            AgregarError(Mirar(), "Se esperaba un tipo de retorno (int, float, string, bool o void) en la declaración del método.");
            throw new ExcepcionSintactica();
        }

        var nombre = Consumir(TipoToken.Identificador, "Se esperaba el nombre del método.");
        if (!Comprobar(TipoToken.DelimitadorParentesisAbierto))
        {
            AgregarError(Mirar(), $"Se esperaba '(' después de '{nombre.Lexema}': dentro de una clase solo se admiten métodos, no campos.");
            throw new ExcepcionSintactica();
        }
        Avanzar(); // '('
        var parametros = AnalizarParametros();
        ConsumirCierreDeCabecera("Se esperaba ')' al final de los parámetros del método.");
        var cuerpo = AnalizarBloque();
        return new MetodoAST(linea, modificadores, tipoRetorno, nombre.Lexema, parametros, cuerpo);
    }

    /// <summary>Parametros -> Tipo Identificador ( ',' Tipo Identificador )*   (la lista puede estar vacía)</summary>
    private List<ParametroAST> AnalizarParametros()
    {
        var parametros = new List<ParametroAST>();
        if (Comprobar(TipoToken.DelimitadorParentesisCerrado)) return parametros;
        do
        {
            if (!EsTipoDato(Mirar()))
            {
                AgregarError(Mirar(), "Se esperaba el tipo de un parámetro (int, float, string o bool).");
                throw new ExcepcionSintactica();
            }
            var tipo = Avanzar();
            if (Coincide(TipoToken.DelimitadorCorcheteAbierto)) Consumir(TipoToken.DelimitadorCorcheteCerrado, "Se esperaba ']' en el tipo del parámetro."); // string[] args
            var nombre = Consumir(TipoToken.Identificador, "Se esperaba el nombre del parámetro.");
            parametros.Add(new ParametroAST(nombre.Lexema, ConvertirTipo(tipo.Lexema), nombre.Linea));
        } while (Coincide(TipoToken.DelimitadorComa));
        return parametros;
    }

    /// <summary>Modificadores -> ( 'public' | 'private' | 'protected' | 'internal' | 'static' )*</summary>
    private List<string> AnalizarModificadores()
    {
        var modificadores = new List<string>();
        while (EsModificador(Mirar()))
        {
            var token = Avanzar();
            if (modificadores.Contains(token.Lexema)) AgregarError(token, $"El modificador '{token.Lexema}' está repetido."); // no fatal
            else modificadores.Add(token.Lexema);
        }
        return modificadores;
    }

    /// <summary>Recuperación de errores dentro de una clase: salta al siguiente miembro o al '}' de la clase.</summary>
    private void SincronizarMiembro(int inicio)
    {
        if (actual == inicio && !EsFinDeTexto()) Avanzar(); // garantiza progreso
        while (!EsFinDeTexto())
        {
            if (Anterior().Tipo == TipoToken.DelimitadorPuntoYComa || Comprobar(TipoToken.DelimitadorLlaveCerrada)) return;
            if (Comprobar(TipoToken.DelimitadorLlaveAbierta)) { SaltarBloque(); return; }
            Avanzar();
        }
    }

    private NodoSentenciaAST AnalizarInstruccion()
    {
        if (Coincide(TipoToken.DelimitadorPuntoYComa)) return new BloqueAST(Anterior().Linea, []);
        if (EsTipoDato(Mirar())) return AnalizarDeclaracion();
        if (CoincidePalabra("break")) { var l = Anterior().Linea; ConsumirFinDeInstruccion("Se esperaba ';' después de break."); return new RomperAST(l); }
        if (CoincidePalabra("continue")) { var l = Anterior().Linea; ConsumirFinDeInstruccion("Se esperaba ';' después de continue."); return new ContinuarAST(l); }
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
        if (EsInicioAsignacion()) return AnalizarAsignacion(true);
        if (Comprobar(TipoToken.Identificador) && (ComprobarSiguiente(TipoToken.DelimitadorPunto) || ComprobarSiguiente(TipoToken.DelimitadorParentesisAbierto))) return AnalizarSentenciaDeLlamada();
        AgregarError(Mirar(), "Se esperaba una declaración, asignación o estructura de control."); throw new ExcepcionSintactica();
    }

    /// <summary>Declaration -> Tipo Declarador ( ',' Declarador )* ';'    Declarador -> Identificador ( '=' Expresion )?</summary>
    private NodoSentenciaAST AnalizarDeclaracion()
    {
        var tipoToken = Avanzar(); var tipo = ConvertirTipo(tipoToken.Lexema);
        var declaraciones = new List<NodoSentenciaAST>();
        do
        {
            var nombre = Consumir(TipoToken.Identificador, "Se esperaba un identificador después del tipo.");
            var inicializador = Coincide(TipoToken.OperadorAsignacion) ? AnalizarExpresion() : null;
            declaraciones.Add(new DeclaracionAST(tipoToken.Linea, nombre.Lexema, tipo, inicializador));
        } while (Coincide(TipoToken.DelimitadorComa));
        ConsumirFinDeInstruccion("Se esperaba ';' al final de la declaración.");
        return declaraciones.Count == 1 ? declaraciones[0] : new SecuenciaAST(tipoToken.Linea, declaraciones);
    }

    // ---- Asignaciones: x = e;  x += e;  x++;  --x;  (también válidas en la cabecera del for) -------------------
    private static bool EsOperadorAritmetico(Token t) => t.Tipo is TipoToken.OperadorSuma or TipoToken.OperadorResta or TipoToken.OperadorMultiplicacion or TipoToken.OperadorDivision or TipoToken.OperadorModulo;
    private bool EsIncrementoDoble(int desplazamiento, TipoToken operador) => actual + desplazamiento + 1 < tokens.Count && tokens[actual + desplazamiento].Tipo == operador && tokens[actual + desplazamiento + 1].Tipo == operador;
    private bool EsInicioAsignacion()
    {
        if ((EsIncrementoDoble(0, TipoToken.OperadorSuma) || EsIncrementoDoble(0, TipoToken.OperadorResta)) && actual + 2 < tokens.Count && tokens[actual + 2].Tipo == TipoToken.Identificador) return true; // ++x / --x
        if (!Comprobar(TipoToken.Identificador)) return false;
        if (ComprobarSiguiente(TipoToken.OperadorAsignacion)) return true;                                                      // x = e
        if (actual + 1 < tokens.Count && EsOperadorAritmetico(tokens[actual + 1]) && ComprobarDosAdelante(TipoToken.OperadorAsignacion)) return true; // x += e
        return EsIncrementoDoble(1, TipoToken.OperadorSuma) || EsIncrementoDoble(1, TipoToken.OperadorResta);                  // x++ / x--
    }

    private AsignacionAST AnalizarAsignacion(bool exigePuntoYComa)
    {
        Token nombre; NodoExpresionAST valor;
        if (EsIncrementoDoble(0, TipoToken.OperadorSuma) || EsIncrementoDoble(0, TipoToken.OperadorResta))
        {
            var operador = Avanzar(); Avanzar();                                     // ++x / --x
            nombre = Consumir(TipoToken.Identificador, "Se esperaba un identificador después de '++' o '--'.");
            valor = Binario(new VariableAST(nombre.Linea, nombre.Lexema), operador, new LiteralAST(nombre.Linea, TipoDato.Entero, "1"));
        }
        else
        {
            nombre = Consumir(TipoToken.Identificador, "Se esperaba un identificador en la asignación.");
            if (Coincide(TipoToken.OperadorAsignacion)) valor = AnalizarExpresion();
            else if (EsOperadorAritmetico(Mirar()) && ComprobarSiguiente(TipoToken.OperadorAsignacion))
            {
                var operador = Avanzar(); Avanzar();                                 // x += e  =>  x = x + (e)
                valor = Binario(new VariableAST(nombre.Linea, nombre.Lexema), operador, AnalizarExpresion());
            }
            else if (EsIncrementoDoble(0, TipoToken.OperadorSuma) || EsIncrementoDoble(0, TipoToken.OperadorResta))
            {
                var operador = Avanzar(); Avanzar();                                 // x++ / x--
                valor = Binario(new VariableAST(nombre.Linea, nombre.Lexema), operador, new LiteralAST(nombre.Linea, TipoDato.Entero, "1"));
            }
            else { AgregarError(Mirar(), "Se esperaba '=' en la asignación."); throw new ExcepcionSintactica(); }
        }
        if (exigePuntoYComa) ConsumirFinDeInstruccion("Se esperaba ';' después de la asignación.");
        return new AsignacionAST(nombre.Linea, nombre.Lexema, valor);
    }

    /// <summary>
    /// Llamada usada como sentencia. Console.WriteLine(e) / Console.Write(e) se convierten en la sentencia de
    /// escritura del lenguaje (PRINT); el resto se conserva como llamada para que la semántica la valide.
    /// </summary>
    private NodoSentenciaAST AnalizarSentenciaDeLlamada()
    {
        var inicio = Mirar();
        var expresion = AnalizarNombreOLlamada();
        ConsumirFinDeInstruccion("Se esperaba ';' después de la llamada.");
        if (expresion is not LlamadaAST llamada) { AgregarError(inicio, "Se esperaba una llamada a método."); throw new ExcepcionSintactica(); }
        if (llamada.NombreCompleto is "Console.WriteLine" or "Console.Write" or "print" or "println" or "Print" or "Println" or "WriteLine" or "Write")
        {
            if (llamada.Argumentos.Count != 1)
            {
                AgregarError(inicio, $"'{llamada.NombreCompleto}' requiere exactamente un argumento (solo se imprimen enteros).");
                throw new ExcepcionSintactica();
            }
            return new EscrituraAST(inicio.Linea, llamada.Argumentos[0]);
        }
        return new SentenciaExpresionAST(inicio.Linea, llamada);
    }

    /// <summary>Cuerpo de if/else/while/for: un bloque con llaves o una sola sentencia sin llaves.</summary>
    private BloqueAST AnalizarCuerpo()
    {
        if (Comprobar(TipoToken.DelimitadorLlaveAbierta)) return AnalizarBloque();
        var linea = Mirar().Linea;
        return new BloqueAST(linea, [AnalizarInstruccion()]);
    }

    private CondicionalAST AnalizarIf(int linea)
    {
        Consumir(TipoToken.DelimitadorParentesisAbierto, "Se esperaba '(' después de if."); var condicion = AnalizarExpresion();
        ConsumirCierreDeCabecera("Se esperaba ')' para cerrar la condición."); var entonces = AnalizarCuerpo();
        BloqueAST? siNo = null;
        if (CoincidePalabra("else"))
        {
            if (CoincidePalabra("if")) { var l = Anterior().Linea; siNo = new BloqueAST(l, [AnalizarIf(l)]); } // else if
            else siNo = AnalizarCuerpo();
        }
        return new CondicionalAST(linea, condicion, entonces, siNo);
    }

    private BucleMientrasAST AnalizarWhile(int linea)
    {
        Consumir(TipoToken.DelimitadorParentesisAbierto, "Se esperaba '(' después de while."); var condicion = AnalizarExpresion();
        ConsumirCierreDeCabecera("Se esperaba ')' para cerrar la condición.");
        return new BucleMientrasAST(linea, condicion, AnalizarCuerpo());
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
        if (!Comprobar(TipoToken.DelimitadorParentesisCerrado)) incremento = AnalizarAsignacion(false);
        ConsumirCierreDeCabecera("Se esperaba ')' para cerrar el encabezado del for.");
        return new BucleParaAST(linea, inicializacion, condicion, incremento, AnalizarCuerpo());
    }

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
        // Identificador, nombre calificado (Console.ReadLine) o tipo primitivo calificado (int.Parse).
        if (Comprobar(TipoToken.Identificador) || (EsTipoDato(Mirar()) && ComprobarSiguiente(TipoToken.DelimitadorPunto)))
            return AnalizarNombreOLlamada();
        if (Coincide(TipoToken.CadenaNoCerrada))
        {
            AgregarError(Anterior(), "Se esperaba cierre de cadena literal '\"' antes de finalizar la instrucción.");
            throw new ExcepcionSintactica();
        }
        if (Coincide(TipoToken.LiteralEntero, TipoToken.LiteralDecimal, TipoToken.LiteralTexto, TipoToken.LiteralBooleano)) return new LiteralAST(Anterior().Linea, ConvertirTipoLiteral(Anterior().Tipo), Anterior().Lexema);
        if (Coincide(TipoToken.DelimitadorParentesisAbierto)) { var e = AnalizarExpresion(); Consumir(TipoToken.DelimitadorParentesisCerrado, "Se esperaba ')' después de la expresión."); return e; }
        AgregarError(Mirar(), "Se esperaba una expresión."); throw new ExcepcionSintactica();
    }

    /// <summary>
    /// Primario -> ( Identificador | TipoPrimitivo ) ( '.' Identificador )* ( '(' Argumentos? ')' )?
    /// Sin puntos ni paréntesis es una variable; con paréntesis es una llamada (posiblemente calificada).
    /// Un nombre con puntos sin paréntesis (acceso a miembro) todavía no se admite.
    /// </summary>
    private NodoExpresionAST AnalizarNombreOLlamada()
    {
        var primero = Avanzar();
        var ruta = new List<string> { primero.Lexema };
        while (Coincide(TipoToken.DelimitadorPunto))
            ruta.Add(Consumir(TipoToken.Identificador, "Se esperaba un identificador después de '.'.").Lexema);

        if (Coincide(TipoToken.DelimitadorParentesisAbierto))
        {
            var argumentos = new List<NodoExpresionAST>();
            if (!Comprobar(TipoToken.DelimitadorParentesisCerrado))
                do { argumentos.Add(AnalizarExpresion()); } while (Coincide(TipoToken.DelimitadorComa));
            Consumir(TipoToken.DelimitadorParentesisCerrado, "Se esperaba ')' después de los argumentos de la llamada.");
            return new LlamadaAST(primero.Linea, ruta, argumentos);
        }

        if (ruta.Count > 1)
        {
            AgregarError(Mirar(), $"Se esperaba '(' después de '{string.Join('.', ruta)}': solo se admiten llamadas a métodos, no acceso a miembros.");
            throw new ExcepcionSintactica();
        }
        return new VariableAST(primero.Linea, primero.Lexema);
    }

    private Token Consumir(TipoToken tipo, string mensaje) { if (Comprobar(tipo)) return Avanzar(); AgregarError(Mirar(), mensaje); throw new ExcepcionSintactica(); }
    private Token ConsumirFinDeInstruccion(string mensaje) { if (Comprobar(TipoToken.DelimitadorPuntoYComa)) return Avanzar(); AgregarError(Anterior(), mensaje); throw new ExcepcionSintactica(); }
    private Token ConsumirCierreDeCabecera(string mensaje) { if (Comprobar(TipoToken.DelimitadorParentesisCerrado)) return Avanzar(); AgregarError(Anterior(), mensaje); throw new ExcepcionSintactica(); }
    private Token ConsumirCierreDeBloque() { if (Comprobar(TipoToken.DelimitadorLlaveCerrada)) return Avanzar(); AgregarError(Anterior(), "Se esperaba '}' para cerrar el bloque de código."); throw new ExcepcionSintactica(); }
    private Token ConsumirPalabra(string palabra, string mensaje) { if (ComprobarPalabra(palabra)) return Avanzar(); AgregarError(Mirar(), mensaje); throw new ExcepcionSintactica(); }
    private static bool EsModificador(Token token) => token.Tipo == TipoToken.PalabraReservada && token.Lexema is "public" or "private" or "protected" or "internal" or "static";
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
    private static bool EsInicio(Token t) => t.Tipo == TipoToken.PalabraReservada && t.Lexema is "int" or "float" or "string" or "bool" or "if" or "while" or "for" or "return" or "leer" or "escribir" or "break" or "continue";
    private static TipoDato ConvertirTipo(string tipo) => tipo switch { "int" => TipoDato.Entero, "float" => TipoDato.Decimal, "bool" => TipoDato.Booleano, "string" => TipoDato.Texto, _ => TipoDato.Desconocido };
    private static TipoDato ConvertirTipoLiteral(TipoToken tipo) => tipo switch { TipoToken.LiteralEntero => TipoDato.Entero, TipoToken.LiteralDecimal => TipoDato.Decimal, TipoToken.LiteralBooleano => TipoDato.Booleano, TipoToken.LiteralTexto => TipoDato.Texto, _ => TipoDato.Desconocido };
    private sealed class ExcepcionSintactica : Exception;
}


