using System.Globalization;
namespace Compilador.IR;

public sealed record FilaGfg(string BloqueBasico, string InstruccionesComprendidas, string Predecesores, string Sucesores, string EstadoComentario);

public sealed record PasoOptimizacion(string Tecnica, string IrAntes, string IrDespues)
{
    public int Paso { get; internal set; }
    public string BloqueBasico { get; internal set; } = "B1";
    public string Justificacion { get; internal set; } = "";
}

public sealed class OptimizadorIR
{
    private readonly List<PasoOptimizacion> bitacora = [];
    private readonly Dictionary<int, string> bloques = [];
    private readonly HashSet<string> VariablesLeidasOriginalmente = [];
    private readonly HashSet<string> VariablesDeSalida = [];
    private static readonly HashSet<string> Operadores = ["+", "-", "*", "/", "==", "!=", "<", "<=", ">", ">="];
    public IReadOnlyList<PasoOptimizacion> Bitacora => bitacora;

    public IReadOnlyList<FilaGfg> ConstruirTablaGfg(IEnumerable<InstruccionIR> instrucciones) => ConstruirBloques(instrucciones.ToList());

    public string FormatearBloquesBasicos(IEnumerable<InstruccionIR> instrucciones, bool mostrarRangos)
    {
        var lista = instrucciones.ToList();
        var delimitaciones = CalcularBloques(lista);
        var filas = ConstruirBloques(lista);
        var salida = new System.Text.StringBuilder();
        salida.AppendLine(mostrarRangos ? "=== BLOQUES BÁSICOS (IR ANTES) ===" : "=== BLOQUES BÁSICOS (IR DESPUÉS) ===");

        for (var indice = 0; indice < delimitaciones.Count; indice++)
        {
            var delimitacion = delimitaciones[indice];
            var fila = filas[indice];
            if (mostrarRangos)
            {
                var estado = fila.EstadoComentario.StartsWith("Inalcanzable", StringComparison.Ordinal)
                    ? " (Inalcanzable)"
                    : "";
                salida.AppendLine($"B{indice + 1}: #{lista[delimitacion.Inicio].Numero} a #{lista[delimitacion.Fin].Numero}{estado}");
            }
            else
            {
                var instruccionesDelimitadas = string.Join(" | ", lista
                    .Skip(delimitacion.Inicio)
                    .Take(delimitacion.Fin - delimitacion.Inicio + 1)
                    .Select(i => i.ToString()));
                salida.AppendLine($"B{indice + 1}: {instruccionesDelimitadas}");
            }
        }

        return salida.ToString().TrimEnd();
    }

    public List<InstruccionIR> Optimizar(List<InstruccionIR> instrucciones)
    {
        ArgumentNullException.ThrowIfNull(instrucciones); bitacora.Clear(); bloques.Clear(); VariablesLeidasOriginalmente.Clear(); VariablesDeSalida.Clear();
        foreach (var i in instrucciones)
        {
            if (!string.IsNullOrEmpty(i.Argumento1) && !Literal(i.Argumento1)) VariablesLeidasOriginalmente.Add(i.Argumento1);
            if (!string.IsNullOrEmpty(i.Argumento2) && !Literal(i.Argumento2)) VariablesLeidasOriginalmente.Add(i.Argumento2);
        }
        for (var n = instrucciones.Count - 1; n >= 0; n--)
        {
            var i = instrucciones[n];
            if (Es(i, "return"))
            {
                if (!string.IsNullOrEmpty(i.Argumento1) && !Literal(i.Argumento1)) VariablesDeSalida.Add(i.Argumento1);
                if (!string.IsNullOrEmpty(i.Argumento2) && !Literal(i.Argumento2)) VariablesDeSalida.Add(i.Argumento2);
            }
            else if (Asigna(i) && VariablesDeSalida.Contains(i.Resultado))
            {
                if (!string.IsNullOrEmpty(i.Argumento1) && !Literal(i.Argumento1)) VariablesDeSalida.Add(i.Argumento1);
                if (!string.IsNullOrEmpty(i.Argumento2) && !Literal(i.Argumento2)) VariablesDeSalida.Add(i.Argumento2);
            }
        }
        var b = 1; var nuevo = true;
        foreach (var i in instrucciones) { if (nuevo && bloques.Count > 0) b++; bloques[i.Numero] = $"B{b}"; nuevo = Fin(i); }
        var actual = Copiar(instrucciones); var cambio = true;
        while (cambio)
        {
            var anterior = Copiar(actual);
            actual = Alcanzables(actual); actual = Propagar(actual); actual = EliminarSubexpresionesComunes(actual); actual = Plegar(actual); actual = SimplificarSaltos(actual); actual = Alcanzables(actual); actual = LimpiarSaltosYEtiquetas(actual); actual = EliminarMuertas(actual); actual = Copiar(actual);
            cambio = !Iguales(anterior, actual);
        }
        return FiltrarSalidaFinal(actual);
    }

    public void ExportarArchivos(List<InstruccionIR> antes, List<InstruccionIR> despues, string? carpeta = null)
    {
        carpeta ??= Path.Combine(Environment.CurrentDirectory, "ejemplos"); Directory.CreateDirectory(carpeta);
        File.WriteAllLines(Path.Combine(carpeta, "before.txt"), ConBloques(antes)); File.WriteAllLines(Path.Combine(carpeta, "after.txt"), despues.Select(i => i.ToString()));
        var filas = new List<string> { "Trans # | Bloque Básico | Técnica Aplicada | Código Original | Código Optimizado | Justificación" };
        filas.AddRange(bitacora.Select(p => $"{p.Paso} | {p.BloqueBasico} | {p.Tecnica} | {p.IrAntes} | {p.IrDespues} | {p.Justificacion}"));
        File.WriteAllLines(Path.Combine(carpeta, "bitacora_optimizacion.txt"), filas);
        File.WriteAllLines(Path.Combine(carpeta, "gfg_control_flow.txt"), FormatearGfg(antes, despues));
    }

    private static IEnumerable<string> FormatearGfg(IReadOnlyList<InstruccionIR> antes, IReadOnlyList<InstruccionIR> despues)
    {
        yield return "=== GFG ORIGINAL ===";
        yield return EncabezadoGfg;
        foreach (var fila in ConstruirBloques(antes)) yield return FilaTexto(fila);
        yield return "";
        yield return "=== GFG SIMPLIFICADO ===";
        yield return EncabezadoGfg;
        foreach (var fila in ConstruirBloques(despues)) yield return FilaTexto(fila);
    }

    private const string EncabezadoGfg = "Bloque Básico | Instrucciones Comprendidas | Predecesores | Sucesores | Estado / Comentario";
    private static string FilaTexto(FilaGfg fila) => $"{fila.BloqueBasico} | {fila.InstruccionesComprendidas} | {fila.Predecesores} | {fila.Sucesores} | {fila.EstadoComentario}";

    private static IReadOnlyList<FilaGfg> ConstruirBloques(IReadOnlyList<InstruccionIR> instrucciones)
    {
        if (instrucciones.Count == 0) return [];
        var bloques = CalcularBloques(instrucciones);
        var etiquetas = instrucciones.Select((i, n) => (i, n)).Where(x => Es(x.i, "label")).ToDictionary(x => x.i.Resultado, x => x.n, StringComparer.Ordinal);
        var porInstruccion = new Dictionary<int, int>();
        for (var n = 0; n < bloques.Count; n++) for (var i = bloques[n].Inicio; i <= bloques[n].Fin; i++) porInstruccion[i] = n;
        var sucesores = Enumerable.Range(0, bloques.Count).ToDictionary(n => n, _ => new HashSet<int>());
        for (var n = 0; n < bloques.Count; n++)
        {
            var ultima = instrucciones[bloques[n].Fin];
            if (Es(ultima, "goto") && etiquetas.TryGetValue(ultima.Resultado, out var destinoGoto)) sucesores[n].Add(porInstruccion[destinoGoto]);
            else if (Salto(ultima))
            {
                if (etiquetas.TryGetValue(ultima.Resultado, out var destinoCondicional)) sucesores[n].Add(porInstruccion[destinoCondicional]);
                if (n + 1 < bloques.Count) sucesores[n].Add(n + 1);
            }
            else if (Es(ultima, "return")) { }
            else if (n + 1 < bloques.Count) sucesores[n].Add(n + 1);
        }
        var predecesores = Enumerable.Range(0, bloques.Count).ToDictionary(n => n, _ => new HashSet<int>());
        foreach (var par in sucesores) foreach (var destino in par.Value) predecesores[destino].Add(par.Key);
        var alcanzables = new HashSet<int>(); var pendientes = new Stack<int>(); pendientes.Push(0);
        while (pendientes.Count > 0) { var n = pendientes.Pop(); if (!alcanzables.Add(n)) continue; foreach (var siguiente in sucesores[n]) pendientes.Push(siguiente); }
        return bloques.Select((bloque, n) => new FilaGfg(
            $"B{n + 1}",
            string.Join(" ; ", instrucciones.Skip(bloque.Inicio).Take(bloque.Fin - bloque.Inicio + 1).Select(i => i.ToString())),
            predecesores[n].Count == 0 ? "—" : string.Join(", ", predecesores[n].Select(p => $"B{p + 1}")),
            sucesores[n].Count == 0 ? "Exit" : string.Join(", ", sucesores[n].Select(s => $"B{s + 1}")),
            alcanzables.Contains(n) ? "Alcanzable" : "Inalcanzable (sin predecesores)")).ToList();
    }

    private static List<(int Inicio, int Fin)> CalcularBloques(IReadOnlyList<InstruccionIR> instrucciones)
    {
        if (instrucciones.Count == 0) return [];
        var etiquetas = instrucciones.Select((i, n) => (i, n)).Where(x => Es(x.i, "label")).ToDictionary(x => x.i.Resultado, x => x.n, StringComparer.Ordinal);
        var lideres = new HashSet<int> { 0 };
        for (var n = 0; n < instrucciones.Count; n++)
        {
            var i = instrucciones[n];
            if (Es(i, "label")) lideres.Add(n);
            if ((Es(i, "goto") || Salto(i)) && etiquetas.TryGetValue(i.Resultado, out var destino)) lideres.Add(destino);
            if (Fin(i) && n + 1 < instrucciones.Count) lideres.Add(n + 1);
        }
        var inicios = lideres.OrderBy(n => n).ToList();
        var bloques = new List<(int Inicio, int Fin)>();
        for (var n = 0; n < inicios.Count; n++)
            bloques.Add((inicios[n], n + 1 < inicios.Count ? inicios[n + 1] - 1 : instrucciones.Count - 1));
        return bloques;
    }

    private void Registrar(string tecnica, InstruccionIR a, InstruccionIR? d, string motivo) => bitacora.Add(new PasoOptimizacion(tecnica, a.ToString(), d?.ToString() ?? "eliminada") { Paso = bitacora.Count + 1, BloqueBasico = bloques.GetValueOrDefault(a.Numero, "B1"), Justificacion = motivo });

    private List<InstruccionIR> Propagar(List<InstruccionIR> lista)
    {
        var r = new List<InstruccionIR>(); var c = new Dictionary<string, string>();
        foreach (var i in lista)
        {
            if (Es(i, "label")) { c.Clear(); r.Add(i); continue; }
            var n = Nuevo(i, c.GetValueOrDefault(i.Argumento1, i.Argumento1), c.GetValueOrDefault(i.Argumento2, i.Argumento2));
            if (!Iguales(i, n)) Registrar("Propagación de constantes", i, n, "Se sustituyó una variable por un literal conocido."); r.Add(n);
            if (!string.IsNullOrEmpty(n.Resultado))
            {
                Invalidar(n.Resultado, c);
                if (Es(n, "=") && !string.IsNullOrEmpty(n.Argumento1) && n.Argumento1 != n.Resultado)
                    c[n.Resultado] = n.Argumento1;
            }
            if (Fin(i)) c.Clear();
        }
        return r;
    }

    private List<InstruccionIR> EliminarSubexpresionesComunes(List<InstruccionIR> lista)
    {
        var resultado = new List<InstruccionIR>();
        var disponibles = new Dictionary<(string Operador, string Argumento1, string Argumento2), string>();
        foreach (var instruccion in lista)
        {
            if (Es(instruccion, "label"))
            {
                disponibles.Clear();
                resultado.Add(instruccion);
                continue;
            }

            var actual = instruccion;
            var registrarExpresion = false;
            var claveExpresion = (Operador: "", Argumento1: "", Argumento2: "");
            if (Operadores.Contains(instruccion.Operador))
            {
                claveExpresion = (instruccion.Operador, instruccion.Argumento1, instruccion.Argumento2);
                if (disponibles.TryGetValue(claveExpresion, out var valorComun) && valorComun != instruccion.Resultado)
                {
                    actual = new InstruccionIR(instruccion.Numero, "=", valorComun, "", instruccion.Resultado);
                    Registrar("Eliminación de subexpresiones comunes", instruccion, actual, "Se reutilizó el resultado de una expresión equivalente del mismo bloque.");
                }
                else if (!string.IsNullOrEmpty(instruccion.Resultado))
                {
                    registrarExpresion = true;
                }
            }

            if (!string.IsNullOrEmpty(actual.Resultado))
            {
                foreach (var clave in disponibles
                    .Where(par => par.Value == actual.Resultado || par.Key.Argumento1 == actual.Resultado || par.Key.Argumento2 == actual.Resultado)
                    .Select(par => par.Key)
                    .ToList())
                    disponibles.Remove(clave);
            }

            if (registrarExpresion && actual == instruccion && instruccion.Resultado != instruccion.Argumento1 && instruccion.Resultado != instruccion.Argumento2)
                disponibles[claveExpresion] = instruccion.Resultado;

            resultado.Add(actual);
            if (Fin(instruccion)) disponibles.Clear();
        }
        return resultado;
    }

    private static void Invalidar(string simbolo, IDictionary<string, string> estado)
    {
        var invalidados = new HashSet<string>(StringComparer.Ordinal) { simbolo };
        var cambio = true;
        while (cambio)
        {
            cambio = false;
            foreach (var par in estado)
                if (invalidados.Contains(par.Value) && invalidados.Add(par.Key)) cambio = true;
        }
        foreach (var nombre in invalidados) estado.Remove(nombre);
    }

    private List<InstruccionIR> EliminarMuertas(List<InstruccionIR> lista)
    {
        var r = new List<InstruccionIR>(); var vivos = new HashSet<string>();
        var vivosCfg = CalcularVivosAlSalir(lista);
        for (var n = lista.Count - 1; n >= 0; n--)
        {
            var i = lista[n];
            if (Asigna(i) && !Es(i, "READ") && !vivos.Contains(i.Resultado) && !VariablesLeidasOriginalmente.Contains(i.Resultado) && !vivosCfg[n].Contains(i.Resultado)) { Registrar("Eliminación estricta de variables no usadas", i, null, "La variable no se lee después ni participa en una salida."); continue; }
            if (!string.IsNullOrEmpty(i.Resultado)) vivos.Remove(i.Resultado);
            if (!string.IsNullOrEmpty(i.Argumento1) && !Literal(i.Argumento1)) vivos.Add(i.Argumento1);
            if (!string.IsNullOrEmpty(i.Argumento2) && !Literal(i.Argumento2)) vivos.Add(i.Argumento2); r.Add(i);
        }
        r.Reverse(); return r;
    }

    /// <summary>
    /// Análisis de variables vivas sobre el grafo de flujo de control (punto fijo iterativo).
    /// Devuelve, para cada instrucción, el conjunto de valores que siguen vivos justo después de ejecutarla,
    /// considerando saltos y ciclos. Evita borrar como "muerta" una asignación cuya lectura está ANTES en el
    /// código lineal pero se alcanza por un salto hacia atrás (p. ej. el incremento de un while/for).
    /// </summary>
    private static HashSet<string>[] CalcularVivosAlSalir(IReadOnlyList<InstruccionIR> lista)
    {
        var total = lista.Count;
        var etiquetas = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var n = 0; n < total; n++) if (Es(lista[n], "label")) etiquetas[lista[n].Resultado] = n;

        IEnumerable<int> Sucesores(int n)
        {
            var i = lista[n];
            if (Es(i, "return")) yield break;
            if (Es(i, "goto")) { if (etiquetas.TryGetValue(i.Resultado, out var destino)) yield return destino; yield break; }
            if (Salto(i) && etiquetas.TryGetValue(i.Resultado, out var salto)) yield return salto;
            if (n + 1 < total) yield return n + 1;
        }

        var entrada = new HashSet<string>[total];
        var salida = new HashSet<string>[total];
        for (var n = 0; n < total; n++) { entrada[n] = new HashSet<string>(StringComparer.Ordinal); salida[n] = new HashSet<string>(StringComparer.Ordinal); }

        bool cambio;
        do
        {
            cambio = false;
            for (var n = total - 1; n >= 0; n--)
            {
                var i = lista[n];
                var nuevaSalida = new HashSet<string>(StringComparer.Ordinal);
                foreach (var s in Sucesores(n)) nuevaSalida.UnionWith(entrada[s]);

                var nuevaEntrada = new HashSet<string>(nuevaSalida, StringComparer.Ordinal);
                if (Asigna(i)) nuevaEntrada.Remove(i.Resultado);
                if (!Es(i, "label") && !Es(i, "goto"))
                {
                    if (!string.IsNullOrEmpty(i.Argumento1) && !Literal(i.Argumento1)) nuevaEntrada.Add(i.Argumento1);
                    if (!string.IsNullOrEmpty(i.Argumento2) && !Literal(i.Argumento2)) nuevaEntrada.Add(i.Argumento2);
                }

                if (!nuevaSalida.SetEquals(salida[n])) { salida[n] = nuevaSalida; cambio = true; }
                if (!nuevaEntrada.SetEquals(entrada[n])) { entrada[n] = nuevaEntrada; cambio = true; }
            }
        } while (cambio);
        return salida;
    }

    private List<InstruccionIR> FiltrarSalidaFinal(List<InstruccionIR> lista)
    {
        var resultado = new List<InstruccionIR>();
        var vivos = new HashSet<string>();
        var vivosCfg = CalcularVivosAlSalir(lista);
        for (var n = lista.Count - 1; n >= 0; n--)
        {
            var instruccion = lista[n];
            var asignacionMuerta = Asigna(instruccion) && !Es(instruccion, "READ") && !vivos.Contains(instruccion.Resultado) && !VariablesDeSalida.Contains(instruccion.Resultado)
                && !vivosCfg[n].Contains(instruccion.Resultado);
            if (asignacionMuerta) continue;

            if (!string.IsNullOrEmpty(instruccion.Resultado)) vivos.Remove(instruccion.Resultado);
            if (!string.IsNullOrEmpty(instruccion.Argumento1) && !Literal(instruccion.Argumento1)) vivos.Add(instruccion.Argumento1);
            if (!string.IsNullOrEmpty(instruccion.Argumento2) && !Literal(instruccion.Argumento2)) vivos.Add(instruccion.Argumento2);
            resultado.Add(instruccion);
        }
        resultado.Reverse();
        return resultado;
    }

    private List<InstruccionIR> LimpiarSaltosYEtiquetas(List<InstruccionIR> lista)
    {
        var r = new List<InstruccionIR>();
        for (var n = 0; n < lista.Count; n++)
        {
            var i = lista[n];
            if (Es(i, "goto") && n + 1 < lista.Count && Es(lista[n + 1], "label") && i.Resultado == lista[n + 1].Resultado)
            {
                Registrar("Eliminación de salto redundante", i, null, "El salto ya llega directamente a su etiqueta destino.");
                continue;
            }
            r.Add(i);
        }
        var destinos = r.Where(i => Es(i, "goto") || Salto(i)).Select(i => i.Resultado).ToHashSet();
        r.RemoveAll(i => Es(i, "label") && !destinos.Contains(i.Resultado));
        return r;
    }

    private List<InstruccionIR> Alcanzables(List<InstruccionIR> lista)
    {
        if (lista.Count == 0) return lista;
        var etiquetas = lista.Select((i, n) => (i, n)).Where(x => Es(x.i, "label")).ToDictionary(x => x.i.Resultado, x => x.n);
        var vistos = new HashSet<int>(); var pendientes = new Stack<int>(); pendientes.Push(0);
        while (pendientes.Count > 0)
        {
            var n = pendientes.Pop(); if (n < 0 || n >= lista.Count || !vistos.Add(n)) continue; var i = lista[n];
            if (Es(i, "return")) continue;
            if (Es(i, "goto")) { if (etiquetas.TryGetValue(i.Resultado, out var d)) pendientes.Push(d); continue; }
            if (Salto(i) && etiquetas.TryGetValue(i.Resultado, out var dc)) pendientes.Push(dc); pendientes.Push(n + 1);
        }
        var r = new List<InstruccionIR>();
        for (var n = 0; n < lista.Count; n++) if (vistos.Contains(n)) r.Add(lista[n]); else Registrar("Eliminación de código inalcanzable", lista[n], null, "Está después de un retorno o salto sin flujo de caída.");
        return r;
    }

    private static IEnumerable<string> ConBloques(IReadOnlyList<InstruccionIR> lista)
    {
        var b = 1; var nuevo = true; foreach (var i in lista) { if (nuevo) { yield return $"B{b++}"; nuevo = false; } yield return i.ToString(); if (Fin(i)) nuevo = true; }
    }

    // Los operadores de control se comparan sin distinguir mayúsculas ni '_' (IF_FALSE == ifFalse), para aceptar el formato de la rúbrica.
    private static string Normalizar(string operador) => operador.Replace("_", "", StringComparison.Ordinal).ToUpperInvariant();
    private static bool Es(InstruccionIR i, string op) => Normalizar(i.Operador) == Normalizar(op);
    private static bool Salto(InstruccionIR i) => Es(i, "ifFalse") || Es(i, "ifTrue");
    private static bool Fin(InstruccionIR i) => Es(i, "goto") || Salto(i) || Es(i, "return");
    private static bool Asigna(InstruccionIR i) => !string.IsNullOrEmpty(i.Resultado) && !Es(i, "label") && !Es(i, "goto") && !Salto(i);
    private static bool Numero(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
    private static bool Literal(string s) => Numero(s) || s is "true" or "false";
    private static InstruccionIR Nuevo(InstruccionIR i, string a, string b) => new(i.Numero, i.Operador, a, b, i.Resultado);
    private static List<InstruccionIR> Copiar(IEnumerable<InstruccionIR> l) => l.Select((i, n) => new InstruccionIR(n + 1, i.Operador, i.Argumento1, i.Argumento2, i.Resultado)).ToList();
    private static bool Iguales(InstruccionIR a, InstruccionIR b) => a.Operador == b.Operador && a.Argumento1 == b.Argumento1 && a.Argumento2 == b.Argumento2 && a.Resultado == b.Resultado;
    private static bool Iguales(IReadOnlyList<InstruccionIR> a, IReadOnlyList<InstruccionIR> b) => a.Count == b.Count && a.Zip(b).All(x => Iguales(x.First, x.Second));
    private static bool Evaluar(string op, string a, string b, out string r)
    {
        r = ""; if (!double.TryParse(a, NumberStyles.Float, CultureInfo.InvariantCulture, out var x) || !double.TryParse(b, NumberStyles.Float, CultureInfo.InvariantCulture, out var y) || op == "/" && y == 0) return false;
        if (op is "==" or "!=" or "<" or "<=" or ">" or ">=") r = op switch { "==" => (x == y).ToString().ToLowerInvariant(), "!=" => (x != y).ToString().ToLowerInvariant(), "<" => (x < y).ToString().ToLowerInvariant(), "<=" => (x <= y).ToString().ToLowerInvariant(), ">" => (x > y).ToString().ToLowerInvariant(), ">=" => (x >= y).ToString().ToLowerInvariant(), _ => "" };
        else r = (op switch { "+" => x + y, "-" => x - y, "*" => x * y, "/" => x / y, _ => double.NaN }).ToString("G", CultureInfo.InvariantCulture); return r != "" && r != "NaN";
    }

    private List<InstruccionIR> Plegar(List<InstruccionIR> lista)
    {
        var r = new List<InstruccionIR>();
        foreach (var i in lista)
        {
            if (Operadores.Contains(i.Operador) && Numero(i.Argumento1) && Numero(i.Argumento2) && Evaluar(i.Operador, i.Argumento1, i.Argumento2, out var valor))
            { var n = new InstruccionIR(i.Numero, "=", valor, "", i.Resultado); Registrar("Plegado de constantes", i, n, "La operación se evaluó en tiempo de compilación."); r.Add(n); }
            else r.Add(i);
        }
        return r;
    }

    private List<InstruccionIR> SimplificarSaltos(List<InstruccionIR> lista)
    {
        var r = new List<InstruccionIR>();
        foreach (var i in lista)
        {
            if (!Salto(i) || !bool.TryParse(i.Argumento1, out var valor)) { r.Add(i); continue; }
            var salta = Es(i, "ifFalse") ? !valor : valor;
            if (salta) { var n = new InstruccionIR(i.Numero, "GOTO", "", "", i.Resultado); Registrar("Simplificación de salto constante", i, n, "La condición constante selecciona el bloque destino."); r.Add(n); }
            else Registrar("Eliminación de salto constante", i, null, "La condición constante permite continuar sin salto.");
        }
        return r;
    }

}
