namespace Compilador.Core;
public enum TipoToken
{
    Desconocido,
    FinDeArchivo,
    PalabraReservada,
    Identificador,
    LiteralEntero,
    LiteralDecimal,
    LiteralTexto,
    CadenaNoCerrada,
    LiteralBooleano,
    PalabraReservadaLeer,
    PalabraReservadaEscribir,
    OperadorSuma,
    OperadorResta,
    OperadorMultiplicacion,
    OperadorDivision,
    OperadorModulo,
    OperadorAsignacion,
    OperadorIgualdad,
    OperadorDiferencia,
    OperadorMenor,
    OperadorMayor,
    OperadorMenorOIgual,
    OperadorMayorOIgual,
    OperadorAnd,
    OperadorOr,
    OperadorNot,
    DelimitadorPuntoYComa,
    DelimitadorComa,
    DelimitadorParentesisAbierto,
    DelimitadorParentesisCerrado,
    DelimitadorLlaveAbierta,
    DelimitadorLlaveCerrada,
    DelimitadorCorcheteAbierto,
    DelimitadorCorcheteCerrado,
    /// <summary>Punto '.', usado en nombres calificados: Console.ReadLine, int.Parse, System.Collections...</summary>
    DelimitadorPunto
}



