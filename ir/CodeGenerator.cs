using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Compilador.Core;

namespace Compilador.IR;

/// <summary>Fila legible de la tabla de asignación de registros y residencia en memoria.</summary>
public sealed record FilaAsignacionRegistro(string Valor, string Tipo, string Registros, string Memoria);

/// <summary>Genera código ensamblador TASM de 16 bits a partir de cuádruplas optimizadas.</summary>
public sealed class CodeGenerator
{
    private static readonly IReadOnlyDictionary<string, string> SaltosInversos = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [">"] = "JLE", ["<"] = "JGE", [">="] = "JL", ["<="] = "JG", ["=="] = "JNE", ["!="] = "JE"
    };
    private static readonly IReadOnlyDictionary<string, string> SetCondiciones = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [">"] = "SETG", ["<"] = "SETL", [">="] = "SETGE", ["<="] = "SETLE", ["=="] = "SETE", ["!="] = "SETNE"
    };
    private readonly HashSet<string> variables = new(StringComparer.Ordinal);
    private readonly HashSet<string> variablesLeidas = new(StringComparer.Ordinal);
    private readonly List<string> codigo = [];
    private RegisterAllocator asignador = new();
    private int etiquetaInterna;
    private IReadOnlyList<FilaAsignacionRegistro> tablaRegistros = [];

    /// <summary>Tabla de asignación generada en la última traducción.</summary>
    public IReadOnlyList<FilaAsignacionRegistro> TablaRegistros => tablaRegistros;

    /// <summary>Genera el programa TASM usando IR optimizado y la tabla semántica.</summary>
    public string GenerarEnsamblador(IReadOnlyList<Cuadrupla> irOptimizado, TablaSimbolos tablaSimbolos)
    {
        ArgumentNullException.ThrowIfNull(irOptimizado);
        ArgumentNullException.ThrowIfNull(tablaSimbolos);
        Preparar(irOptimizado, tablaSimbolos);
        asignador.InicializarUsos(irOptimizado);

        for (var indice = 0; indice < irOptimizado.Count; indice++)
        {
            var instruccion = irOptimizado[indice];
            if (SaltosInversos.ContainsKey(instruccion.Operador) && indice + 1 < irOptimizado.Count &&
                Es(irOptimizado[indice + 1], "ifFalse") && irOptimizado[indice + 1].Argumento1 == instruccion.Resultado)
            {
                AgregarComentario(instruccion, indice);
                AgregarComentario(irOptimizado[indice + 1], indice + 1);
                TraducirSaltoComparacion(instruccion, irOptimizado[indice + 1]);
                indice++;
                continue;
            }

            AgregarComentario(instruccion, indice);
            switch (Normalizar(instruccion.Operador))
            {
                case "=": TraducirAsignacion(instruccion); break;
                case "+": TraducirAritmetica(instruccion, "ADD"); break;
                case "-":
                    if (string.IsNullOrEmpty(instruccion.Argumento2)) TraducirUnaria(instruccion);
                    else TraducirAritmetica(instruccion, "SUB");
                    break;
                case "*": TraducirAritmetica(instruccion, "IMUL"); break;
                case "/": TraducirDivision(instruccion, false); break;
                case "%": TraducirDivision(instruccion, true); break;
                case "<": case "<=": case ">": case ">=": case "==": case "!=": TraducirComparacionValor(instruccion); break;
                case "!": TraducirNegacion(instruccion); break;
                case "&&": case "||": TraducirLogica(instruccion); break;
                case "READ": TraducirLectura(instruccion); break;
                case "PRINT": TraducirImpresion(instruccion); break;
                case "IFFALSE": case "IFTRUE": TraducirSaltoCondicional(instruccion); break;
                case "GOTO": TraducirSalto(instruccion); break;
                case "LABEL": TraducirEtiqueta(instruccion); break;
                case "RETURN": TraducirRetorno(instruccion); break;
                default: throw new ArgumentException($"Operador de IR no admitido por TASM: '{instruccion.Operador}'.");
            }
        }

        codigo.Add("_U4_EXIT:");
        codigo.Add("    mov ax,4C00h");
        codigo.Add("    int 21h");
        tablaRegistros = ConstruirTabla(tablaSimbolos);
        return ConstruirPrograma(tablaSimbolos);
    }

    /// <summary>Genera ensamblador a partir del tipo de instrucción IR usado por el optimizador.</summary>
    public string GenerarEnsamblador(IReadOnlyList<InstruccionIR> irOptimizado, TablaSimbolos tablaSimbolos) =>
        GenerarEnsamblador(irOptimizado.Select(Cuadrupla.DesdeInstruccion).ToList(), tablaSimbolos);

    private void Preparar(IReadOnlyList<Cuadrupla> instrucciones, TablaSimbolos tablaSimbolos)
    {
        variables.Clear();
        variablesLeidas.Clear();
        codigo.Clear();
        etiquetaInterna = 0;
        asignador = new RegisterAllocator();

        var simbolos = tablaSimbolos.Simbolos.ToList();
        var nombres = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var declarados = new HashSet<string>(StringComparer.Ordinal);
        foreach (var simbolo in simbolos)
        {
            ValidarNombre(simbolo.Nombre);
            if (simbolo.TipoDato != TipoDato.Entero)
                throw new ArgumentException($"La variable '{simbolo.Nombre}' es de tipo {simbolo.TipoDato}; TASM de Unidad 4 solo admite int.");
            if (!declarados.Add(simbolo.Nombre))
                throw new ArgumentException($"La variable '{simbolo.Nombre}' está sombreada en varios ámbitos y no puede representarse con un único almacenamiento TASM.");
            if (nombres.TryGetValue(simbolo.Nombre, out var anterior) && anterior != simbolo.Nombre)
                throw new ArgumentException($"Las variables '{anterior}' y '{simbolo.Nombre}' solo difieren en mayúsculas; TASM no distingue mayúsculas.");
            nombres[simbolo.Nombre] = simbolo.Nombre;
            variables.Add(simbolo.Nombre);
        }

        ValidarEtiquetas(instrucciones);
        foreach (var instruccion in instrucciones)
        {
            ValidarRango(instruccion);
            if (Es(instruccion, "READ")) variablesLeidas.Add(instruccion.Resultado);
            AgregarVariable(instruccion.Argumento1, declarados, simbolos.Count > 0);
            AgregarVariable(instruccion.Argumento2, declarados, simbolos.Count > 0);
            if (Es(instruccion, "=") || Es(instruccion, "READ")) AgregarVariable(instruccion.Resultado, declarados, simbolos.Count > 0);
        }
        foreach (var nombre in variables) ValidarNombre(nombre);
        foreach (var nombre in variablesLeidas)
            if (nombre.Length > 24) throw new ArgumentException($"El nombre '{nombre}' es demasiado largo para la etiqueta de entrada de TASM (máximo 24 caracteres).");
    }

    private void AgregarVariable(string valor, ISet<string> declarados, bool validarDeclaracion)
    {
        if (string.IsNullOrWhiteSpace(valor) || EsLiteral(valor) || EsTemporal(valor) || EsEtiqueta(valor)) return;
        ValidarNombre(valor);
        if (EsTemporal(valor)) throw new ArgumentException($"El identificador '{valor}' coincide con el formato reservado de los temporales (t1, t2, ...).");
        if (validarDeclaracion && !declarados.Contains(valor))
            throw new ArgumentException($"La variable '{valor}' no aparece en la tabla de símbolos.");
        var existente = variables.FirstOrDefault(nombre => string.Equals(nombre, valor, StringComparison.OrdinalIgnoreCase));
        if (existente is not null && existente != valor)
            throw new ArgumentException($"Las variables '{existente}' y '{valor}' solo difieren en mayúsculas; TASM no distingue mayúsculas.");
        variables.Add(valor);
    }

    private static void ValidarNombre(string nombre)
    {
        if (!Regex.IsMatch(nombre, "^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.CultureInvariant))
            throw new ArgumentException($"El nombre '{nombre}' no es un identificador ASCII válido para TASM.");
        if (nombre.Length > 29)
            throw new ArgumentException($"El nombre '{nombre}' supera el límite de 31 caracteres de un identificador TASM al anteponer 'v_'.");
    }

    private static void ValidarEtiquetas(IReadOnlyList<Cuadrupla> instrucciones)
    {
        var definidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var instruccion in instrucciones.Where(i => Es(i, "LABEL")))
        {
            if (!Regex.IsMatch(instruccion.Resultado, "^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.CultureInvariant))
                throw new ArgumentException($"Etiqueta TASM no válida: '{instruccion.Resultado}'.");
            if (!definidas.Add(instruccion.Resultado))
                throw new ArgumentException($"La etiqueta '{instruccion.Resultado}' está definida más de una vez.");
        }
        foreach (var instruccion in instrucciones.Where(i => Es(i, "GOTO") || Es(i, "IFFALSE") || Es(i, "IFTRUE")))
            if (!definidas.Contains(instruccion.Resultado))
                throw new ArgumentException($"La etiqueta de destino '{instruccion.Resultado}' no está definida.");
    }

    private static void ValidarRango(Cuadrupla instruccion)
    {
        foreach (var operando in new[] { instruccion.Argumento1, instruccion.Argumento2 })
        {
            if (!int.TryParse(operando, NumberStyles.Integer, CultureInfo.InvariantCulture, out var valor)) continue;
            if (valor is >= short.MinValue and <= short.MaxValue) continue;
            if (Es(instruccion, "-") && string.IsNullOrEmpty(instruccion.Argumento2) && valor == 32768) continue;
            throw new ArgumentException($"El entero '{operando}' está fuera del rango de 16 bits (-32768..32767).");
        }
        if ((Es(instruccion, "/") || Es(instruccion, "%")) && int.TryParse(instruccion.Argumento2, NumberStyles.Integer, CultureInfo.InvariantCulture, out var divisor) && divisor == 0)
            throw new ArgumentException("No se permite dividir entre cero literal.");
    }

    private void TraducirAsignacion(Cuadrupla instruccion)
    {
        var destino = AsignarDestino(instruccion.Resultado, instruccion.Argumento1);
        Mover(destino.Registro, ResolverOperando(instruccion.Argumento1));
        EscribirVariable(instruccion.Resultado, destino.Registro);
        FinalizarDefinicion(instruccion, destino.Registro);
    }

    private void TraducirAritmetica(Cuadrupla instruccion, string operacion)
    {
        var destino = AsignarDestino(instruccion.Resultado, instruccion.Argumento1, instruccion.Argumento2);
        var izquierda = ResolverOperando(instruccion.Argumento1);
        var derecha = ResolverOperando(instruccion.Argumento2);
        Mover(destino.Registro, izquierda);
        codigo.Add($"    {operacion.ToLowerInvariant()} {destino.Registro},{derecha}");
        EscribirVariable(instruccion.Resultado, destino.Registro);
        FinalizarDefinicion(instruccion, destino.Registro);
    }

    private void TraducirUnaria(Cuadrupla instruccion)
    {
        if (instruccion.Operador == "-")
        {
            var destino = AsignarDestino(instruccion.Resultado, instruccion.Argumento1);
            Mover(destino.Registro, ResolverOperando(instruccion.Argumento1));
            codigo.Add($"    neg {destino.Registro}");
            EscribirVariable(instruccion.Resultado, destino.Registro);
            FinalizarDefinicion(instruccion, destino.Registro);
            return;
        }
        TraducirAsignacion(instruccion);
    }

    private void TraducirDivision(Cuadrupla instruccion, bool resto)
    {
        GuardarTemporalesVivos();
        var izquierda = ResolverOperando(instruccion.Argumento1);
        var derecha = ResolverOperando(instruccion.Argumento2);
        Mover("AX", izquierda);
        Mover("BX", derecha);
        if (!EsLiteral(instruccion.Argumento2))
        {
            codigo.Add("    cmp bx,0");
            codigo.Add("    je DIV_CERO");
        }
        codigo.Add("    cwd");
        codigo.Add("    idiv bx");
        var registro = resto ? "DX" : "AX";
        if (EsTemporal(instruccion.Resultado)) asignador.AsignarResultado(instruccion.Resultado, registro);
        EscribirVariable(instruccion.Resultado, registro);
        FinalizarDefinicion(instruccion, registro);
    }

    private void TraducirComparacionValor(Cuadrupla instruccion)
    {
        GuardarTemporalesVivos();
        Mover("AX", ResolverOperando(instruccion.Argumento1));
        codigo.Add($"    cmp ax,{ResolverOperando(instruccion.Argumento2)}");
        var asignacion = asignador.Asignar(instruccion.Resultado);
        GuardarDesalojado(asignacion);
        codigo.Add($"    mov {asignacion.Registro.ToLowerInvariant()},0");
        codigo.Add($"    {SetCondiciones[instruccion.Operador]} {RegistroByteBajo(asignacion.Registro)}");
        FinalizarDefinicion(instruccion, asignacion.Registro);
    }

    private void TraducirNegacion(Cuadrupla instruccion)
    {
        GuardarTemporalesVivos();
        Mover("AX", ResolverOperando(instruccion.Argumento1));
        codigo.Add("    cmp ax,0");
        var asignacion = asignador.Asignar(instruccion.Resultado);
        GuardarDesalojado(asignacion);
        codigo.Add($"    mov {asignacion.Registro.ToLowerInvariant()},0");
        codigo.Add($"    sete {RegistroByteBajo(asignacion.Registro)}");
        FinalizarDefinicion(instruccion, asignacion.Registro);
    }

    private void TraducirLogica(Cuadrupla instruccion)
    {
        GuardarTemporalesVivos();
        var asignacion = asignador.Asignar(instruccion.Resultado);
        GuardarDesalojado(asignacion);
        var verdadero = NuevaEtiqueta("BOOL_TRUE");
        var falso = NuevaEtiqueta("BOOL_FALSE");
        var fin = NuevaEtiqueta("BOOL_END");
        var esAnd = instruccion.Operador == "&&";
        Mover("AX", ResolverOperando(instruccion.Argumento1));
        codigo.Add("    cmp ax,0");
        codigo.Add($"    {(esAnd ? "je" : "jne")} {(esAnd ? falso : verdadero)}");
        Mover("AX", ResolverOperando(instruccion.Argumento2));
        codigo.Add("    cmp ax,0");
        codigo.Add($"    {(esAnd ? "je" : "jne")} {(esAnd ? falso : verdadero)}");
        codigo.Add($"    mov {asignacion.Registro.ToLowerInvariant()},{(esAnd ? "1" : "0")}");
        codigo.Add($"    jmp {fin}");
        codigo.Add($"{falso}:");
        codigo.Add($"    mov {asignacion.Registro.ToLowerInvariant()},{(esAnd ? "0" : "0")}");
        if (!esAnd)
        {
            codigo.Add($"    jmp {fin}");
            codigo.Add($"{verdadero}:");
            codigo.Add($"    mov {asignacion.Registro.ToLowerInvariant()},1");
        }
        codigo.Add($"{fin}:");
        FinalizarDefinicion(instruccion, asignacion.Registro);
    }

    private void TraducirSaltoComparacion(Cuadrupla comparacion, Cuadrupla salto)
    {
        GuardarTemporalesVivos();
        Mover("AX", ResolverOperando(comparacion.Argumento1));
        codigo.Add($"    cmp ax,{ResolverOperando(comparacion.Argumento2)}");
        codigo.Add($"    {SaltosInversos[comparacion.Operador].ToLowerInvariant()} {salto.Resultado}");
        asignador.ConsumirUso(comparacion.Argumento1);
        asignador.ConsumirUso(comparacion.Argumento2);
        asignador.ConsumirUso(salto.Argumento1);
    }

    private void TraducirSaltoCondicional(Cuadrupla instruccion)
    {
        GuardarTemporalesVivos();
        Mover("AX", ResolverOperando(instruccion.Argumento1));
        codigo.Add("    cmp ax,0");
        codigo.Add($"    {(Es(instruccion, "IFFALSE") ? "je" : "jne")} {instruccion.Resultado}");
        asignador.ConsumirUso(instruccion.Argumento1);
    }

    private void TraducirSalto(Cuadrupla instruccion)
    {
        GuardarTemporalesVivos();
        codigo.Add($"    jmp {instruccion.Resultado}");
    }

    private void TraducirEtiqueta(Cuadrupla instruccion)
    {
        GuardarTemporalesVivos();
        if (codigo.Count > 0 && codigo[^1].Equals($"    jmp {instruccion.Resultado}", StringComparison.OrdinalIgnoreCase))
            codigo.RemoveAt(codigo.Count - 1);
        codigo.Add($"{instruccion.Resultado}:");
    }

    private void TraducirLectura(Cuadrupla instruccion)
    {
        GuardarTemporalesVivos();
        codigo.Add($"    mov dx,OFFSET msg_in_{instruccion.Resultado}");
        codigo.Add("    call read_int");
        // read_int deja el entero leído en AX (usa INT 21H: AH=09h para el mensaje y AH=0Ah para el buffer).
        if (EsTemporal(instruccion.Resultado))
        {
            // 'READ tN' (p. ej. proveniente de Console.ReadLine() dentro de una expresión): el valor queda en AX como temporal.
            asignador.AsignarResultado(instruccion.Resultado, "AX");
            return;
        }
        codigo.Add($"    mov [v_{instruccion.Resultado}],AX");
    }

    private void TraducirImpresion(Cuadrupla instruccion)
    {
        var axOcupado = asignador.AsignacionesActuales.Any(par => par.Value == "AX");
        if (axOcupado) codigo.Add("    push ax");
        var valor = ResolverOperando(instruccion.Argumento1);
        Mover("AX", valor);
        codigo.Add("    call print_int");
        if (axOcupado) codigo.Add("    pop ax");
        asignador.ConsumirUso(instruccion.Argumento1);
    }

    private void TraducirRetorno(Cuadrupla instruccion)
    {
        GuardarTemporalesVivos();
        if (!string.IsNullOrWhiteSpace(instruccion.Argumento1))
        {
            Mover("AX", ResolverOperando(instruccion.Argumento1));
            codigo.Add("    call print_result");
            asignador.ConsumirUso(instruccion.Argumento1);
        }
        codigo.Add("    jmp _U4_EXIT");
    }

    private AsignacionRegistro AsignarDestino(string resultado, params string[] operandos)
    {
        var protegidos = operandos.Where(EsValor).ToHashSet(StringComparer.Ordinal);
        var asignacion = asignador.Asignar(resultado, protegidos);
        GuardarDesalojado(asignacion);
        return asignacion;
    }

    private void GuardarDesalojado(AsignacionRegistro asignacion)
    {
        if (asignacion.DebeGuardar && asignacion.ValorDesalojado is not null)
            codigo.Add($"    mov [{asignacion.ValorDesalojado}],{asignacion.Registro.ToLowerInvariant()}");
    }

    private void FinalizarDefinicion(Cuadrupla instruccion, string registro)
    {
        asignador.ConsumirUso(instruccion.Argumento1);
        asignador.ConsumirUso(instruccion.Argumento2);
        asignador.AsignarResultado(instruccion.Resultado, registro);
    }

    private void EscribirVariable(string resultado, string registro)
    {
        if (variables.Contains(resultado)) codigo.Add($"    mov [v_{resultado}],{registro}");
    }

    private string ResolverOperando(string valor)
    {
        if (EsLiteral(valor)) return NormalizarLiteral(valor);
        var registro = asignador.ObtenerRegistro(valor);
        if (registro is not null) return registro;
        if (variables.Contains(valor)) return $"[v_{valor}]";
        if (EsTemporal(valor) && asignador.TemporalesEnMemoria.Contains(valor)) return $"[{valor}]";
        if (EsTemporal(valor)) throw new InvalidOperationException($"El temporal '{valor}' no está en un registro ni tiene una copia válida en memoria.");
        throw new ArgumentException($"Operando de IR no reconocido: '{valor}'.");
    }

    private void GuardarTemporalesVivos()
    {
        foreach (var par in asignador.AsignacionesActuales)
        {
            if (!EsTemporal(par.Key) || asignador.ObtenerUsosRestantes(par.Key) <= 0) continue;
            codigo.Add($"    mov [{par.Key}],{par.Value.ToLowerInvariant()}");
            asignador.MarcarEnMemoria(par.Key);
        }
        asignador.ReiniciarAsignaciones();
    }

    private IReadOnlyList<FilaAsignacionRegistro> ConstruirTabla(TablaSimbolos tablaSimbolos)
    {
        var historial = asignador.TablaAsignacion;
        var valores = new HashSet<string>(variables, StringComparer.Ordinal);
        foreach (var instruccion in tablaSimbolos.Simbolos) valores.Add(instruccion.Nombre);
        foreach (var elemento in codigo)
        {
            var coincidencias = Regex.Matches(elemento, @"\bt\d+\b", RegexOptions.CultureInvariant);
            foreach (Match coincidencia in coincidencias) valores.Add(coincidencia.Value);
        }
        valores.UnionWith(historial.Keys);
        return valores.OrderBy(v => v, StringComparer.Ordinal).Select(valor => new FilaAsignacionRegistro(
            valor,
            EsTemporal(valor) ? "temporal" : "variable",
            historial.TryGetValue(valor, out var registros) && registros.Count > 0 ? string.Join(", ", registros) : "-",
            EsTemporal(valor) ? asignador.TemporalesEnMemoria.Contains(valor) ? "Si" : "No" : "Si")).ToList();
    }

    private string ConstruirPrograma(TablaSimbolos tablaSimbolos)
    {
        var salida = new StringBuilder();
        salida.AppendLine("; Asignacion de registros");
        salida.AppendLine("; Valor | Tipo variable/temporal | Registros | Memoria");
        foreach (var fila in tablaRegistros)
            salida.AppendLine($"; {fila.Valor} | {fila.Tipo} | {fila.Registros} | {fila.Memoria}");
        salida.AppendLine(".MODEL SMALL");
        salida.AppendLine(".386");
        salida.AppendLine(".STACK 100h");
        salida.AppendLine(".DATA");
        if (codigo.Any(l => l.Contains("call print_result", StringComparison.Ordinal))) salida.AppendLine("msg_res DB 'Resultado: $'");
        if (codigo.Any(l => l.Contains("DIV_CERO", StringComparison.Ordinal))) salida.AppendLine("msg_div DB 'Error: division entre cero$'");
        if (codigo.Any(l => l.Contains("call read_int", StringComparison.Ordinal))) salida.AppendLine("in_buf DB 7, 0, 7 DUP(0)");
        foreach (var variable in variables.OrderBy(v => v, StringComparer.Ordinal))
            salida.AppendLine($"v_{variable} DW 0");
        foreach (var variable in variablesLeidas.OrderBy(v => v, StringComparer.Ordinal))
            salida.AppendLine(EsTemporal(variable)
                ? $"msg_in_{variable} DB 'Ingrese un entero: $'"
                : $"msg_in_{variable} DB 'Ingrese {variable}: $'");
        foreach (var temporal in asignador.TemporalesEnMemoria.OrderBy(v => v, StringComparer.Ordinal))
            salida.AppendLine($"{temporal} DW 0");
        salida.AppendLine(".CODE");
        salida.AppendLine("main PROC");
        salida.AppendLine("    mov ax,@data");
        salida.AppendLine("    mov ds,ax");
        foreach (var linea in codigo) salida.AppendLine(linea);
        salida.AppendLine("main ENDP");
        AgregarRutinas(salida);
        salida.AppendLine("END main");
        var asm = salida.ToString().Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\r\n", StringComparison.Ordinal);
        if (asm.Any(caracter => caracter > 127)) throw new ArgumentException("El código TASM generado debe contener solo caracteres ASCII.");
        return asm;
    }

    /// <summary>
    /// Agrega solo las rutinas auxiliares que el programa realmente llama (se detectan en el codigo ya generado).
    /// print_result necesita a print_int, por lo que lo arrastra.
    /// </summary>
    private void AgregarRutinas(StringBuilder salida)
    {
        var usaPrintResult = codigo.Any(l => l.Contains("call print_result", StringComparison.Ordinal));
        var usaPrintInt = usaPrintResult || codigo.Any(l => l.Contains("call print_int", StringComparison.Ordinal));
        var usaReadInt = codigo.Any(l => l.Contains("call read_int", StringComparison.Ordinal));
        var usaDivCero = codigo.Any(l => l.Contains("DIV_CERO", StringComparison.Ordinal));
        if (usaPrintResult)
        {
            salida.AppendLine("print_result PROC NEAR");
            salida.AppendLine("    push ax");
            salida.AppendLine("    push dx");
            salida.AppendLine("    mov dx, OFFSET msg_res");
            salida.AppendLine("    mov ah, 09h");
            salida.AppendLine("    int 21h");
            salida.AppendLine("    pop dx");
            salida.AppendLine("    pop ax");
            salida.AppendLine("    call print_int");
            salida.AppendLine("    ret");
            salida.AppendLine("print_result ENDP");
        }
        if (usaPrintInt)
        {
            salida.AppendLine("print_int PROC NEAR");
            salida.AppendLine("    push ax");
            salida.AppendLine("    push bx");
            salida.AppendLine("    push cx");
            salida.AppendLine("    push dx");
            salida.AppendLine("    push si");
            salida.AppendLine("    mov si, ax");
            salida.AppendLine("    cmp ax, 0");
            salida.AppendLine("    jge PRINT_POSITIVE");
            salida.AppendLine("    mov dl, '-'");
            salida.AppendLine("    mov ah, 02h");
            salida.AppendLine("    int 21h");
            salida.AppendLine("    neg si");
            salida.AppendLine("PRINT_POSITIVE:");
            salida.AppendLine("    mov ax, si");
            salida.AppendLine("    xor cx, cx");
            salida.AppendLine("    mov bx, 10");
            salida.AppendLine("PRINT_CONVERT:");
            salida.AppendLine("    xor dx, dx");
            salida.AppendLine("    div bx");
            salida.AppendLine("    push dx");
            salida.AppendLine("    inc cx");
            salida.AppendLine("    cmp ax, 0");
            salida.AppendLine("    jne PRINT_CONVERT");
            salida.AppendLine("PRINT_DIGIT:");
            salida.AppendLine("    pop dx");
            salida.AppendLine("    add dl, '0'");
            salida.AppendLine("    mov ah, 02h");
            salida.AppendLine("    int 21h");
            salida.AppendLine("    loop PRINT_DIGIT");
            salida.AppendLine("    mov dl, 0Dh");
            salida.AppendLine("    mov ah, 02h");
            salida.AppendLine("    int 21h");
            salida.AppendLine("    mov dl, 0Ah");
            salida.AppendLine("    mov ah, 02h");
            salida.AppendLine("    int 21h");
            salida.AppendLine("    pop si");
            salida.AppendLine("    pop dx");
            salida.AppendLine("    pop cx");
            salida.AppendLine("    pop bx");
            salida.AppendLine("    pop ax");
            salida.AppendLine("    ret");
            salida.AppendLine("print_int ENDP");
        }
        if (usaReadInt)
        {
            salida.AppendLine("read_int PROC NEAR");
            salida.AppendLine("    push bx");
            salida.AppendLine("    push cx");
            salida.AppendLine("    push dx");
            salida.AppendLine("    push si");
            salida.AppendLine("    push di");
            salida.AppendLine("    mov ah, 09h");
            salida.AppendLine("    int 21h");
            salida.AppendLine("    mov dx, OFFSET in_buf");
            salida.AppendLine("    mov ah, 0Ah");
            salida.AppendLine("    int 21h");
            salida.AppendLine("    mov dl, 0Dh");
            salida.AppendLine("    mov ah, 02h");
            salida.AppendLine("    int 21h");
            salida.AppendLine("    mov dl, 0Ah");
            salida.AppendLine("    mov ah, 02h");
            salida.AppendLine("    int 21h");
            salida.AppendLine("    xor ax, ax");
            salida.AppendLine("    xor di, di");
            salida.AppendLine("    mov si, OFFSET in_buf + 2");
            salida.AppendLine("    mov cl, [in_buf + 1]");
            salida.AppendLine("    xor ch, ch");
            salida.AppendLine("    jcxz READ_END");
            salida.AppendLine("READ_DIGIT:");
            salida.AppendLine("    mov bl, [si]");
            salida.AppendLine("    cmp bl, '-'");
            salida.AppendLine("    jne READ_NOT_MINUS");
            salida.AppendLine("    mov di, 1");
            salida.AppendLine("    jmp READ_NEXT");
            salida.AppendLine("READ_NOT_MINUS:");
            salida.AppendLine("    cmp bl, '0'");
            salida.AppendLine("    jb READ_NEXT");
            salida.AppendLine("    cmp bl, '9'");
            salida.AppendLine("    ja READ_NEXT");
            salida.AppendLine("    sub bl, '0'");
            salida.AppendLine("    xor bh, bh");
            salida.AppendLine("    imul ax, ax, 10");
            salida.AppendLine("    add ax, bx");
            salida.AppendLine("READ_NEXT:");
            salida.AppendLine("    inc si");
            salida.AppendLine("    loop READ_DIGIT");
            salida.AppendLine("    cmp di, 0");
            salida.AppendLine("    je READ_END");
            salida.AppendLine("    neg ax");
            salida.AppendLine("READ_END:");
            salida.AppendLine("    pop di");
            salida.AppendLine("    pop si");
            salida.AppendLine("    pop dx");
            salida.AppendLine("    pop cx");
            salida.AppendLine("    pop bx");
            salida.AppendLine("    ret");
            salida.AppendLine("read_int ENDP");
        }
        if (usaDivCero)
        {
            salida.AppendLine("DIV_CERO PROC NEAR");
            salida.AppendLine("    mov dx, OFFSET msg_div");
            salida.AppendLine("    mov ah, 09h");
            salida.AppendLine("    int 21h");
            salida.AppendLine("    mov ax, 4C01h");
            salida.AppendLine("    int 21h");
            salida.AppendLine("DIV_CERO ENDP");
        }
    }

    private string NuevaEtiqueta(string prefijo) => $"_{prefijo}_{++etiquetaInterna}";
    private void AgregarComentario(Cuadrupla instruccion, int indice)
    {
        var numero = instruccion.Numero > 0 ? instruccion.Numero : indice + 1;
        codigo.Add($"; #{numero} ({instruccion.Operador}, {instruccion.Argumento1}, {instruccion.Argumento2}, {instruccion.Resultado})");
    }

    private static string RegistroByteBajo(string registro) => registro switch { "AX" => "al", "BX" => "bl", "CX" => "cl", "DX" => "dl", _ => throw new ArgumentException($"Registro no admitido: {registro}.") };
    private void Mover(string destino, string origen)
    {
        if (!destino.Equals(origen, StringComparison.OrdinalIgnoreCase)) codigo.Add($"    mov {destino.ToLowerInvariant()},{origen}");
    }
    private static bool EsLiteral(string valor) => int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out _) || valor is "true" or "false";
    private static string NormalizarLiteral(string valor) => valor switch { "true" => "1", "false" => "0", _ => valor };
    private static bool EsTemporal(string valor) => Regex.IsMatch(valor, "^t[0-9]+$", RegexOptions.CultureInvariant);
    private static bool EsEtiqueta(string valor) => Regex.IsMatch(valor, "^L[0-9]+$", RegexOptions.CultureInvariant);
    private static bool EsValor(string valor) => !string.IsNullOrWhiteSpace(valor) && !EsLiteral(valor) && !EsEtiqueta(valor);
    // Operadores de control sin distinguir mayúsculas ni '_' (IF_FALSE == ifFalse == IFFALSE).
    private static string Normalizar(string operador) => operador.Replace("_", "", StringComparison.Ordinal).ToUpperInvariant();
    private static bool Es(Cuadrupla instruccion, string operador) => Normalizar(instruccion.Operador) == Normalizar(operador);
}
