using Compilador.Core;

namespace Compilador.UI;
public static class AdaptadorArbolSintactico
{
    public static TreeNode Convertir(ProgramaAST programa)
    {
        var raiz = new TreeNode("Programa");
        foreach (var sentencia in programa.Sentencias)
        {
            raiz.Nodes.Add(ConvertirSentencia(sentencia));
        }

        return raiz;
    }

    private static TreeNode ConvertirSentencia(NodoSentenciaAST sentencia) => sentencia switch
    {
        DeclaracionAST declaracion => ConvertirDeclaracion(declaracion),
        AsignacionAST asignacion => ConvertirAsignacion(asignacion),
        CondicionalAST condicional => ConvertirCondicional(condicional),
        BucleMientrasAST mientras => ConvertirMientras(mientras),
        BucleParaAST para => ConvertirPara(para),
        RetornoAST retorno => ConvertirRetorno(retorno),
        LecturaAST lectura => new TreeNode($"Leer: {lectura.Nombre}"),
        EscrituraAST escritura => ConvertirEscritura(escritura),
        BloqueAST bloque => ConvertirBloque(bloque, "Bloque"),
        SecuenciaAST secuencia => ConvertirSecuencia(secuencia),
        SentenciaExpresionAST llamada => ConvertirLlamada(llamada.Llamada),
        RomperAST => new TreeNode("Break"),
        ContinuarAST => new TreeNode("Continue"),
        UsingAST directiva => new TreeNode($"Using: {directiva.EspacioNombres}"),
        ClaseAST clase => ConvertirClase(clase),
        MetodoAST metodo => ConvertirMetodo(metodo),
        _ => new TreeNode($"Sentencia desconocida (línea {sentencia.Linea})")
    };

    private static TreeNode ConvertirSecuencia(SecuenciaAST secuencia)
    {
        var nodo = new TreeNode("Declaraciones");
        foreach (var sentencia in secuencia.Sentencias) nodo.Nodes.Add(ConvertirSentencia(sentencia));
        return nodo;
    }

    private static TreeNode ConvertirClase(ClaseAST clase)
    {
        var nodo = new TreeNode($"Clase: {string.Join(' ', clase.Modificadores.Append(clase.Nombre))}");
        foreach (var metodo in clase.Metodos) nodo.Nodes.Add(ConvertirMetodo(metodo));
        return nodo;
    }

    private static TreeNode ConvertirMetodo(MetodoAST metodo)
    {
        var retorno = metodo.TipoRetorno?.ToString() ?? "void";
        var parametros = string.Join(", ", metodo.Parametros.Select(p => $"{p.Tipo} {p.Nombre}"));
        var nodo = new TreeNode($"Método: {string.Join(' ', metodo.Modificadores.Append(retorno).Append(metodo.Nombre))}({parametros})");
        nodo.Nodes.Add(ConvertirBloque(metodo.Cuerpo, "Cuerpo"));
        return nodo;
    }

    private static TreeNode ConvertirDeclaracion(DeclaracionAST declaracion)
    {
        var nodo = new TreeNode($"Declaración: {declaracion.Tipo} {declaracion.Nombre}");
        if (declaracion.Inicializador is not null)
        {
            nodo.Nodes.Add(new TreeNode("Valor inicial") { Nodes = { ConvertirExpresion(declaracion.Inicializador) } });
        }

        return nodo;
    }

    private static TreeNode ConvertirEscritura(EscrituraAST escritura)
    {
        var nodo = new TreeNode("Escribir");
        nodo.Nodes.Add(ConvertirExpresion(escritura.Expresion));
        return nodo;
    }

    private static TreeNode ConvertirAsignacion(AsignacionAST asignacion)
    {
        var nodo = new TreeNode($"Asignación: {asignacion.Nombre} =");
        nodo.Nodes.Add(ConvertirExpresion(asignacion.Expresion));
        return nodo;
    }

    private static TreeNode ConvertirCondicional(CondicionalAST condicional)
    {
        var nodo = new TreeNode("Sentencia IF");
        nodo.Nodes.Add(CrearRama("Condición", condicional.Condicion));
        nodo.Nodes.Add(CrearRama("Cuerpo Entonces", condicional.Entonces));
        if (condicional.SiNo is not null)
        {
            nodo.Nodes.Add(CrearRama("Cuerpo SiNo", condicional.SiNo));
        }

        return nodo;
    }

    private static TreeNode ConvertirMientras(BucleMientrasAST mientras)
    {
        var nodo = new TreeNode("Sentencia WHILE");
        nodo.Nodes.Add(CrearRama("Condición", mientras.Condicion));
        nodo.Nodes.Add(CrearRama("Cuerpo", mientras.Cuerpo));
        return nodo;
    }

    private static TreeNode ConvertirPara(BucleParaAST para)
    {
        var nodo = new TreeNode("Sentencia FOR");
        var inicializacion = new TreeNode("Inicialización");
        if (para.Inicializacion is not null)
        {
            inicializacion.Nodes.Add(ConvertirSentencia(para.Inicializacion));
        }

        var condicion = new TreeNode("Condición");
        if (para.Condicion is not null)
        {
            condicion.Nodes.Add(ConvertirExpresion(para.Condicion));
        }

        var incremento = new TreeNode("Incremento");
        if (para.Incremento is not null)
        {
            incremento.Nodes.Add(ConvertirSentencia(para.Incremento));
        }

        nodo.Nodes.Add(inicializacion);
        nodo.Nodes.Add(condicion);
        nodo.Nodes.Add(incremento);
        nodo.Nodes.Add(CrearRama("Cuerpo", para.Cuerpo));
        return nodo;
    }

    private static TreeNode ConvertirRetorno(RetornoAST retorno)
    {
        var nodo = new TreeNode("Return");
        if (retorno.Expresion is not null)
        {
            nodo.Nodes.Add(ConvertirExpresion(retorno.Expresion));
        }

        return nodo;
    }

    private static TreeNode ConvertirBloque(BloqueAST bloque, string nombre)
    {
        var nodo = new TreeNode(nombre);
        foreach (var sentencia in bloque.Sentencias)
        {
            nodo.Nodes.Add(ConvertirSentencia(sentencia));
        }

        return nodo;
    }

    private static TreeNode CrearRama(string nombre, NodoExpresionAST expresion)
    {
        var rama = new TreeNode(nombre);
        rama.Nodes.Add(ConvertirExpresion(expresion));
        return rama;
    }

    private static TreeNode CrearRama(string nombre, BloqueAST bloque) => ConvertirBloque(bloque, nombre);

    private static TreeNode ConvertirExpresion(NodoExpresionAST expresion) => expresion switch
    {
        ExpresionBinariaAST binaria => ConvertirBinaria(binaria),
        ExpresionUnariaAST unaria => ConvertirUnaria(unaria),
        LiteralAST literal => ConvertirLiteral(literal),
        VariableAST variable => new TreeNode($"Identificador: {variable.Nombre}"),
        LlamadaAST llamada => ConvertirLlamada(llamada),
        _ => new TreeNode("Expresión desconocida")
    };

    private static TreeNode ConvertirLlamada(LlamadaAST llamada)
    {
        var nodo = new TreeNode($"Llamada: {llamada.NombreCompleto}()");
        foreach (var argumento in llamada.Argumentos) nodo.Nodes.Add(ConvertirExpresion(argumento));
        return nodo;
    }

    private static TreeNode ConvertirBinaria(ExpresionBinariaAST binaria)
    {
        var operador = TextoOperador(binaria.Operador);
        var etiqueta = EsComparacion(binaria.Operador) ? $"Comparación ({operador})" : $"Operación ({operador})";
        var nodo = new TreeNode(etiqueta);
        nodo.Nodes.Add(ConvertirExpresion(binaria.Izquierda));
        nodo.Nodes.Add(ConvertirExpresion(binaria.Derecha));
        return nodo;
    }

    private static TreeNode ConvertirUnaria(ExpresionUnariaAST unaria)
    {
        var nodo = new TreeNode($"Operación unaria ({TextoOperador(unaria.Operador)})");
        nodo.Nodes.Add(ConvertirExpresion(unaria.Expresion));
        return nodo;
    }

    private static TreeNode ConvertirLiteral(LiteralAST literal)
    {
        var valor = literal.Tipo == TipoDato.Texto ? $"\"{literal.Valor}\"" : literal.Valor;
        var etiqueta = literal.Tipo switch
        {
            TipoDato.Entero => "Número",
            TipoDato.Decimal => "Número decimal",
            TipoDato.Booleano => "Booleano",
            TipoDato.Texto => "Cadena",
            _ => "Literal"
        };
        return new TreeNode($"{etiqueta}: {valor}");
    }

    private static bool EsComparacion(TipoToken operador) => operador is
        TipoToken.OperadorIgualdad or TipoToken.OperadorDiferencia or
        TipoToken.OperadorMenor or TipoToken.OperadorMenorOIgual or
        TipoToken.OperadorMayor or TipoToken.OperadorMayorOIgual;

    private static string TextoOperador(TipoToken operador) => operador switch
    {
        TipoToken.OperadorSuma => "+",
        TipoToken.OperadorResta => "-",
        TipoToken.OperadorMultiplicacion => "*",
        TipoToken.OperadorDivision => "/",
        TipoToken.OperadorModulo => "%",
        TipoToken.OperadorAsignacion => "=",
        TipoToken.OperadorIgualdad => "==",
        TipoToken.OperadorDiferencia => "!=",
        TipoToken.OperadorMenor => "<",
        TipoToken.OperadorMenorOIgual => "<=",
        TipoToken.OperadorMayor => ">",
        TipoToken.OperadorMayorOIgual => ">=",
        TipoToken.OperadorAnd => "&&",
        TipoToken.OperadorOr => "||",
        TipoToken.OperadorNot => "!",
        _ => operador.ToString()
    };
}



