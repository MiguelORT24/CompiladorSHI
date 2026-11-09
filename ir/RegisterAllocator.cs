using System.Globalization;

namespace Compilador.IR;

/// <summary>
/// Gestiona la asignación LRU de valores del IR a los registros de 16 bits AX, BX, CX y DX.
/// </summary>
public sealed class RegisterAllocator
{
    private static readonly string[] RegistrosDisponibles = ["AX", "BX", "CX", "DX"];
    private readonly Dictionary<string, string> registroPorValor = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> valorPorRegistro = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> ultimoUso = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> usosRestantes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> historial = new(StringComparer.Ordinal);
    private readonly HashSet<string> temporalesEnMemoria = new(StringComparer.Ordinal);
    private long reloj;

    /// <summary>Obtiene el historial de registros usados por cada valor del programa.</summary>
    public IReadOnlyDictionary<string, List<string>> TablaAsignacion => historial.ToDictionary(
        par => par.Key,
        par => new List<string>(par.Value),
        StringComparer.Ordinal);

    /// <summary>Obtiene los temporales que necesitan una copia en memoria.</summary>
    public IReadOnlySet<string> TemporalesEnMemoria => temporalesEnMemoria;

    /// <summary>Obtiene las asociaciones residentes, expresadas como valor a registro.</summary>
    public IReadOnlyDictionary<string, string> AsignacionesActuales =>
        new Dictionary<string, string>(registroPorValor, StringComparer.Ordinal);

    /// <summary>Cuenta los usos de operandos para detectar valores que siguen vivos.</summary>
    public void InicializarUsos(IEnumerable<Cuadrupla> instrucciones)
    {
        ArgumentNullException.ThrowIfNull(instrucciones);
        usosRestantes.Clear();
        foreach (var instruccion in instrucciones)
        {
            ContarUso(instruccion.Argumento1);
            ContarUso(instruccion.Argumento2);
        }
    }

    /// <summary>Busca el registro actual de un valor, si permanece residente.</summary>
    public string? ObtenerRegistro(string valor)
    {
        if (!registroPorValor.TryGetValue(valor, out var registro)) return null;
        ultimoUso[registro] = ++reloj;
        return registro;
    }

    /// <summary>Asigna un registro libre o desaloja el valor menos recientemente usado.</summary>
    public AsignacionRegistro Asignar(string valor, IEnumerable<string>? operandosProtegidos = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(valor);
        if (registroPorValor.TryGetValue(valor, out var existente))
        {
            ultimoUso[existente] = ++reloj;
            return new AsignacionRegistro(existente, null, false);
        }

        var protegidos = operandosProtegidos?.ToHashSet(StringComparer.Ordinal) ?? [];
        var registro = RegistrosDisponibles.FirstOrDefault(r => !valorPorRegistro.ContainsKey(r));
        if (registro is not null)
        {
            Asociar(valor, registro);
            return new AsignacionRegistro(registro, null, false);
        }

        registro = RegistrosDisponibles
            .Where(r => !protegidos.Contains(valorPorRegistro[r]))
            .OrderBy(r => ultimoUso[r])
            .FirstOrDefault();
        if (registro is null)
            throw new InvalidOperationException("No hay un registro disponible que no contenga un operando protegido.");

        var desalojado = valorPorRegistro[registro];
        var guardar = EsTemporal(desalojado) && usosRestantes.GetValueOrDefault(desalojado) > 0;
        if (guardar) temporalesEnMemoria.Add(desalojado);
        registroPorValor.Remove(desalojado);
        Asociar(valor, registro);
        return new AsignacionRegistro(registro, desalojado, guardar);
    }

    /// <summary>Indica si el valor tiene un único uso restante en esta instrucción.</summary>
    public bool PuedeReutilizarRegistro(string valor, int usosEnInstruccion) =>
        usosEnInstruccion > 0 && usosRestantes.GetValueOrDefault(valor) == usosEnInstruccion && registroPorValor.ContainsKey(valor);

    /// <summary>Obtiene el número de lecturas de un valor que aún quedan en el IR.</summary>
    public int ObtenerUsosRestantes(string valor) => usosRestantes.GetValueOrDefault(valor);

    /// <summary>Transfiere un registro a un resultado y libera la asociación anterior.</summary>
    public void AsignarResultado(string resultado, string registro)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resultado);
        if (!RegistrosDisponibles.Contains(registro, StringComparer.Ordinal))
            throw new ArgumentException($"Registro no admitido: {registro}.", nameof(registro));
        if (registroPorValor.TryGetValue(resultado, out var anterior) && anterior != registro)
            valorPorRegistro.Remove(anterior);
        if (valorPorRegistro.TryGetValue(registro, out var ocupante)) registroPorValor.Remove(ocupante);
        Asociar(resultado, registro);
    }

    /// <summary>Consume una lectura de un operando y libera su registro tras el último uso.</summary>
    public void ConsumirUso(string valor)
    {
        if (!usosRestantes.TryGetValue(valor, out var restantes)) return;
        if (restantes <= 1)
        {
            usosRestantes.Remove(valor);
            Liberar(valor);
            return;
        }
        usosRestantes[valor] = restantes - 1;
    }

    /// <summary>Marca que el valor tiene una copia válida en memoria principal.</summary>
    public void MarcarEnMemoria(string valor)
    {
        if (EsTemporal(valor)) temporalesEnMemoria.Add(valor);
    }

    /// <summary>Libera todas las asignaciones al cruzar un bloque o una etiqueta.</summary>
    public void ReiniciarAsignaciones()
    {
        registroPorValor.Clear();
        valorPorRegistro.Clear();
        ultimoUso.Clear();
    }

    private void ContarUso(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor) || int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out _) ||
            valor is "true" or "false" || EsEtiqueta(valor)) return;
        usosRestantes[valor] = usosRestantes.GetValueOrDefault(valor) + 1;
    }

    private void Asociar(string valor, string registro)
    {
        registroPorValor[valor] = registro;
        valorPorRegistro[registro] = valor;
        ultimoUso[registro] = ++reloj;
        if (!historial.TryGetValue(valor, out var registros)) historial[valor] = registros = [];
        if (!registros.Contains(registro, StringComparer.Ordinal)) registros.Add(registro);
    }

    private void Liberar(string valor)
    {
        if (!registroPorValor.Remove(valor, out var registro)) return;
        valorPorRegistro.Remove(registro);
        ultimoUso.Remove(registro);
    }

    private static bool EsTemporal(string valor) => valor.Length > 1 && valor[0] == 't' && valor[1..].All(char.IsDigit);
    private static bool EsEtiqueta(string valor) => valor.Length > 1 && valor[0] == 'L' && valor[1..].All(char.IsDigit);
}

/// <summary>Describe el registro asignado y el valor que fue desalojado, si lo hubo.</summary>
public sealed record AsignacionRegistro(string Registro, string? ValorDesalojado, bool DebeGuardar);
