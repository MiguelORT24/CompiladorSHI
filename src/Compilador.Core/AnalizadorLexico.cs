using System.Text;

namespace Compilador.Core;
public sealed class AnalizadorLexico
{
    private static readonly IReadOnlyDictionary<string, TipoToken> PalabrasReservadas =
        new Dictionary<string, TipoToken>(StringComparer.Ordinal)
        {
            ["int"] = TipoToken.PalabraReservada,
            ["float"] = TipoToken.PalabraReservada,
            ["string"] = TipoToken.PalabraReservada,
            ["bool"] = TipoToken.PalabraReservada,
            ["if"] = TipoToken.PalabraReservada,
            ["else"] = TipoToken.PalabraReservada,
            ["while"] = TipoToken.PalabraReservada,
            ["for"] = TipoToken.PalabraReservada,
            ["return"] = TipoToken.PalabraReservada,
            // Estructura envolvente estilo C#: using / clase / método.
            ["using"] = TipoToken.PalabraReservada,
            ["public"] = TipoToken.PalabraReservada,
            ["private"] = TipoToken.PalabraReservada,
            ["protected"] = TipoToken.PalabraReservada,
            ["internal"] = TipoToken.PalabraReservada,
            ["static"] = TipoToken.PalabraReservada,
            ["class"] = TipoToken.PalabraReservada,
            ["void"] = TipoToken.PalabraReservada,
            ["break"] = TipoToken.PalabraReservada,
            ["continue"] = TipoToken.PalabraReservada,
            ["leer"] = TipoToken.PalabraReservada,
            ["escribir"] = TipoToken.PalabraReservada,
            ["true"] = TipoToken.LiteralBooleano,
            ["false"] = TipoToken.LiteralBooleano
        };

    private readonly List<ErrorCompilador> errores = [];
    private string texto = string.Empty;
    private int posicion;
    private int linea;
    private int columna;

    public IReadOnlyList<ErrorCompilador> Errores => errores;
    public List<Token> Analizar(string textoFuente)
    {
        ArgumentNullException.ThrowIfNull(textoFuente);
        texto = textoFuente;
        posicion = 0;
        linea = 1;
        columna = 1;
        errores.Clear();
        var tokens = new List<Token>();

        while (!EsFinDeTexto())
        {
            if (char.IsWhiteSpace(CaracterActual)) { Avanzar(); continue; }
            if (CaracterActual == '/' && Mirar() == '/') { OmitirComentarioLinea(); continue; }
            if (CaracterActual == '/' && Mirar() == '*') { OmitirComentarioBloque(); continue; }

            var lineaToken = linea;
            var columnaToken = columna;
            if (char.IsLetter(CaracterActual) || CaracterActual == '_')
                tokens.Add(LeerIdentificadorOPalabra(lineaToken, columnaToken));
            else if (char.IsDigit(CaracterActual))
                tokens.Add(LeerNumero(lineaToken, columnaToken));
            else if (CaracterActual == '"')
                tokens.Add(LeerTexto(lineaToken, columnaToken));
            else
                tokens.Add(LeerSimbolo(lineaToken, columnaToken));
        }

        tokens.Add(new Token(TipoToken.FinDeArchivo, string.Empty, linea, columna));
        return tokens;
    }

    private bool EsFinDeTexto() => posicion >= texto.Length;
    private char CaracterActual => EsFinDeTexto() ? '\0' : texto[posicion];
    private char Mirar(int desplazamiento = 1)
    {
        var indice = posicion + desplazamiento;
        return indice >= texto.Length ? '\0' : texto[indice];
    }
    private char Avanzar()
    {
        var caracter = CaracterActual;
        if (EsFinDeTexto()) return caracter;
        posicion++;
        if (caracter == '\n') { linea++; columna = 1; } else columna++;
        return caracter;
    }

    private Token LeerIdentificadorOPalabra(int lineaToken, int columnaToken)
    {
        var inicio = posicion;
        while (char.IsLetterOrDigit(CaracterActual) || CaracterActual == '_') Avanzar();
        var lexema = texto[inicio..posicion];
        var tipo = PalabrasReservadas.TryGetValue(lexema, out var tipoPalabra) ? tipoPalabra : TipoToken.Identificador;
        return new Token(tipo, lexema, lineaToken, columnaToken);
    }

    private Token LeerNumero(int lineaToken, int columnaToken)
    {
        var inicio = posicion;
        while (char.IsDigit(CaracterActual)) Avanzar();
        var tipo = TipoToken.LiteralEntero;
        if (CaracterActual == '.' && char.IsDigit(Mirar()))
        {
            tipo = TipoToken.LiteralDecimal;
            Avanzar();
            while (char.IsDigit(CaracterActual)) Avanzar();
        }
        if (CaracterActual == '.')
        {
            while (char.IsDigit(CaracterActual) || CaracterActual == '.') Avanzar();
        }
        return new Token(tipo, texto[inicio..posicion], lineaToken, columnaToken);
    }

    private Token LeerTexto(int lineaToken, int columnaToken)
    {
        Avanzar();
        var valor = new StringBuilder();
        var cerrado = false;
        while (!EsFinDeTexto())
        {
            if (CaracterActual == '"') { Avanzar(); cerrado = true; break; }
            if (CaracterActual is '\n' or '\r') break;
            if (CaracterActual == '\\')
            {
                Avanzar();
                if (EsFinDeTexto()) break;
                var escapado = Avanzar();
                valor.Append(escapado switch
                {
                    'n' => '\n', 'r' => '\r', 't' => '\t', '"' => '"', '\\' => '\\',
                    _ => escapado
                });
            }
            else valor.Append(Avanzar());
        }
        return new Token(cerrado ? TipoToken.LiteralTexto : TipoToken.CadenaNoCerrada, valor.ToString(), lineaToken, columnaToken);
    }

    private Token LeerSimbolo(int lineaToken, int columnaToken)
    {
        var primero = Avanzar();
        var tipo = primero switch
        {
            '+' => TipoToken.OperadorSuma,
            '-' => TipoToken.OperadorResta,
            '*' => TipoToken.OperadorMultiplicacion,
            '/' => TipoToken.OperadorDivision,
            '%' => TipoToken.OperadorModulo,
            '=' when Coincide('=') => TipoToken.OperadorIgualdad,
            '=' => TipoToken.OperadorAsignacion,
            '!' when Coincide('=') => TipoToken.OperadorDiferencia,
            '!' => TipoToken.OperadorNot,
            '<' when Coincide('=') => TipoToken.OperadorMenorOIgual,
            '<' => TipoToken.OperadorMenor,
            '>' when Coincide('=') => TipoToken.OperadorMayorOIgual,
            '>' => TipoToken.OperadorMayor,
            '&' when Coincide('&') => TipoToken.OperadorAnd,
            '|' when Coincide('|') => TipoToken.OperadorOr,
            ';' => TipoToken.DelimitadorPuntoYComa,
            ',' => TipoToken.DelimitadorComa,
            // El punto de un número decimal (3.14) ya se consume en LeerNumero; aquí solo llega el punto "suelto".
            '.' => TipoToken.DelimitadorPunto,
            '('=> TipoToken.DelimitadorParentesisAbierto,
            ')' => TipoToken.DelimitadorParentesisCerrado,
            '{' => TipoToken.DelimitadorLlaveAbierta,
            '}' => TipoToken.DelimitadorLlaveCerrada,
            '[' => TipoToken.DelimitadorCorcheteAbierto,
            ']' => TipoToken.DelimitadorCorcheteCerrado,
            _ => TipoToken.Desconocido
        };
        var longitud = EsSegundoCaracterDeOperador(primero) ? 2 : 1;
        if (tipo == TipoToken.Desconocido) AgregarError(lineaToken, columnaToken, $"Carácter no válido: '{primero}'.");
        return new Token(tipo, texto[(posicion - longitud)..posicion], lineaToken, columnaToken);
    }

    private bool EsSegundoCaracterDeOperador(char primero) =>
        primero is '=' or '!' or '<' or '>' or '&' or '|' && posicion > 0 && texto[posicion - 1] == primero;

    private bool Coincide(char esperado)
    {
        if (CaracterActual != esperado) return false;
        Avanzar();
        return true;
    }

    private void OmitirComentarioLinea()
    {
        Avanzar(); Avanzar();
        while (!EsFinDeTexto() && CaracterActual != '\n') Avanzar();
    }

    private void OmitirComentarioBloque()
    {
        var lineaInicio = linea;
        var columnaInicio = columna;
        Avanzar(); Avanzar();
        while (!EsFinDeTexto() && !(CaracterActual == '*' && Mirar() == '/')) Avanzar();
        if (EsFinDeTexto()) { AgregarError(lineaInicio, columnaInicio, "Comentario de bloque sin cerrar."); return; }
        Avanzar(); Avanzar();
    }

    private void AgregarError(int lineaError, int columnaError, string mensaje) =>
        errores.Add(new ErrorCompilador(TipoErrorCompilador.Lexico, lineaError, columnaError, mensaje));
}



