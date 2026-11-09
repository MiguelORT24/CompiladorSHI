using System.Text;
using System.Drawing.Drawing2D;
using Compilador.Core;
using Compilador.IR;

namespace Compilador.UI
{
    public partial class Form1 : Form
    {
        private readonly AnalizadorLexico analizadorLexico = new();
        private List<Token> tokens = [];
        private List<InstruccionIR> ultimoIrAntes = [];
        private List<InstruccionIR> ultimoIrDespues = [];
        private OptimizadorIR? ultimoOptimizador;
        private IReadOnlyList<FilaGfg> bloquesOriginales = [];
        private IReadOnlyList<FilaGfg> bloquesOptimizados = [];
        private IReadOnlyList<FilaGfg> ultimoGfg = [];
        private string ultimoCodigoObjetoAsm = string.Empty;
        private IReadOnlyDictionary<string, string> ultimaTablaRegistros = new Dictionary<string, string>(StringComparer.Ordinal);
        private FormAST? formAST;
        private FormGFG? formGFG;
        private FormCodigoObjeto? formCodigoObjeto;

        public Form1()
        {
            InitializeComponent();
            txtEditor.Text = "int contador = 0;\r\nwhile (contador < 10) {\r\n    contador = contador + 1;\r\n}"; // modificable para pruebas
            GuardarEjemplos();
        }

        private void btnLexico_Click(object? sender, EventArgs e) => AnalizarLexico();

        private void btnSintactico_Click(object? sender, EventArgs e)
        {
            AnalizarLexico();
            var analizador = new AnalizadorSintactico();
            analizador.Analizar(tokens);
            var salida = new StringBuilder(txtOutput.Text);
            salida.AppendLine();
            salida.AppendLine("=== ANÁLISIS SINTÁCTICO ===");
            if (analizador.Errores.Count == 0 && analizador.Arbol is not null)
            {
                salida.AppendLine("Análisis sintáctico correcto.");
                CargarArbolSintactico(analizador.Arbol);
            }
            else
            {
                salida.AppendLine($"Errores sintácticos encontrados: {analizador.Errores.Count}");
                foreach (var error in analizador.Errores) salida.AppendLine(error.ToString());
                salida.AppendLine("No se pudo construir un AST válido para visualizar.");
            }
            txtOutput.Text = salida.ToString();
        }

        private void btnSemantico_Click(object? sender, EventArgs e)
        {
            AnalizarLexico();
            var sintactico = new AnalizadorSintactico();
            sintactico.Analizar(tokens);
            var salida = new StringBuilder(txtOutput.Text);
            salida.AppendLine();
            salida.AppendLine("=== ANÁLISIS SEMÁNTICO ===");

            if (sintactico.Errores.Count > 0 || sintactico.Arbol is null)
            {
                salida.AppendLine("No se ejecutó el análisis semántico porque existen errores sintácticos.");
            }
            else
            {
                var semantico = new AnalizadorSemantico();
                semantico.Analizar(sintactico.Arbol);
                if (semantico.Errores.Count == 0)
                {
                    salida.AppendLine("Análisis semántico exitoso.");
                }
                else
                {
                    salida.AppendLine($"Errores semánticos encontrados: {semantico.Errores.Count}");
                    foreach (var error in semantico.Errores) salida.AppendLine(error);
                }
            }

            if (sintactico.Arbol is not null)
                CargarArbolSintactico(sintactico.Arbol);

            txtOutput.Text = salida.ToString();
        }

        // ejecuta las fases previas y muestra el código intermedio
        private void btnCodigoIntermedio_Click(object? sender, EventArgs e)
        {
            AnalizarLexico();
            var salida = new StringBuilder();
            salida.AppendLine("=== CÓDIGO INTERMEDIO (IR) ===");
            salida.AppendLine();
            salida.AppendLine("=== ANÁLISIS LÉXICO ===");
            salida.AppendLine($"Tokens encontrados: {tokens.Count(token => token.Tipo != TipoToken.FinDeArchivo)}");

            if (analizadorLexico.Errores.Count > 0)
            {
                salida.AppendLine($"Errores léxicos encontrados: {analizadorLexico.Errores.Count}");
                foreach (var error in analizadorLexico.Errores) salida.AppendLine(error.ToString());
                salida.AppendLine("No se generó código intermedio.");
                txtOutput.Text = salida.ToString();
                return;
            }

            salida.AppendLine("No se encontraron errores léxicos.");
            var sintactico = new AnalizadorSintactico();
            sintactico.Analizar(tokens);
            salida.AppendLine();
            salida.AppendLine("=== ANÁLISIS SINTÁCTICO ===");

            if (sintactico.Errores.Count > 0 || sintactico.Arbol is null)
            {
                salida.AppendLine($"Errores sintácticos encontrados: {sintactico.Errores.Count}");
                foreach (var error in sintactico.Errores) salida.AppendLine(error.ToString());
                salida.AppendLine("No se generó código intermedio.");
                txtOutput.Text = salida.ToString();
                return;
            }

            salida.AppendLine("Análisis sintáctico correcto.");
            var semantico = new AnalizadorSemantico();
            semantico.Analizar(sintactico.Arbol);
            salida.AppendLine();
            salida.AppendLine("=== ANÁLISIS SEMÁNTICO ===");

            if (semantico.Errores.Count > 0)
            {
                salida.AppendLine($"Errores semánticos encontrados: {semantico.Errores.Count}");
                foreach (var error in semantico.Errores) salida.AppendLine(error);
                salida.AppendLine("No se generó código intermedio.");
                txtOutput.Text = salida.ToString();
                return;
            }

            salida.AppendLine("Análisis semántico exitoso.");
            CargarArbolSintactico(sintactico.Arbol);

            salida.AppendLine();
            salida.AppendLine("=== NOTACIÓN POSTFIJA ===");
            var postfijas = GeneradorIR.ObtenerPostfijas(sintactico.Arbol);
            if (postfijas.Count == 0)
                salida.AppendLine("No se encontraron expresiones.");
            else
                for (var indice = 0; indice < postfijas.Count; indice++)
                    salida.AppendLine($"#{indice + 1}: {postfijas[indice]}");

            salida.AppendLine();
            salida.AppendLine("===============================================");
            var instrucciones = new GeneradorIR().Generar(sintactico.Arbol);
            var optimizador = new OptimizadorIR();
            bloquesOriginales = optimizador.ConstruirTablaGfg(instrucciones);
            ultimoGfg = bloquesOriginales;
            ActualizarFormularioGfg(false);
            foreach (var instruccion in instrucciones) salida.AppendLine(instruccion.ToString());
            salida.AppendLine();
            salida.AppendLine(optimizador.FormatearBloquesBasicos(instrucciones, true));
            txtOutput.Text = salida.ToString();
        }

        private void btnOptimizar_Click(object? sender, EventArgs e)
        {
            AnalizarLexico();
            var salida = new StringBuilder("=== OPTIMIZACIÓN DE CÓDIGO INTERMEDIO (IR) ===\r\n\r\n");

            if (analizadorLexico.Errores.Count > 0)
            {
                salida.AppendLine("No se generó IR porque existen errores léxicos.");
                foreach (var error in analizadorLexico.Errores) salida.AppendLine(error.ToString());
                txtOutput.Text = salida.ToString();
                return;
            }

            var sintactico = new AnalizadorSintactico();
            sintactico.Analizar(tokens);
            if (sintactico.Errores.Count > 0 || sintactico.Arbol is null)
            {
                salida.AppendLine("No se generó IR porque existen errores sintácticos.");
                foreach (var error in sintactico.Errores) salida.AppendLine(error.ToString());
                txtOutput.Text = salida.ToString();
                return;
            }

            var semantico = new AnalizadorSemantico();
            semantico.Analizar(sintactico.Arbol);
            if (semantico.Errores.Count > 0)
            {
                salida.AppendLine("No se generó IR porque existen errores semánticos.");
                foreach (var error in semantico.Errores) salida.AppendLine(error);
                txtOutput.Text = salida.ToString();
                return;
            }

            CargarArbolSintactico(sintactico.Arbol);
            var antes = new GeneradorIR().Generar(sintactico.Arbol).ToList();
            var optimizador = new OptimizadorIR();
            var despues = optimizador.Optimizar(antes);
            optimizador.ExportarArchivos(antes, despues);
            ultimoIrAntes = antes;
            ultimoIrDespues = despues;
            ultimoOptimizador = optimizador;
            bloquesOriginales = optimizador.ConstruirTablaGfg(antes);
            bloquesOptimizados = optimizador.ConstruirTablaGfg(despues);
            ultimoGfg = bloquesOptimizados;
            ActualizarFormularioGfg(true);

            salida.AppendLine("=== IR ANTES ===");
            foreach (var instruccion in antes) salida.AppendLine(instruccion.ToString());
            salida.AppendLine();
            salida.AppendLine("=== IR DESPUÉS ===");
            if (despues.Count == 0)
            {
                salida.AppendLine("(No hay instrucciones optimizadas)");
            }
            else
            {
                for (var indice = 0; indice < despues.Count; indice++)
                {
                    var instruccion = despues[indice];
                    var renumerada = new InstruccionIR(indice + 1, instruccion.Operador,
                        instruccion.Argumento1, instruccion.Argumento2, instruccion.Resultado);
                    salida.AppendLine(renumerada.ToString());
                }
            }
            salida.AppendLine();
            salida.AppendLine(optimizador.FormatearBloquesBasicos(antes, true));
            salida.AppendLine();
            salida.AppendLine(optimizador.FormatearBloquesBasicos(despues, false));
            salida.AppendLine();
            salida.AppendLine("=== BITÁCORA DE PASOS ===");
            salida.AppendLine("Trans # | Bloque Básico | Técnica Aplicada | Código Original | Código Optimizado | Justificación");
            foreach (var paso in optimizador.Bitacora)
                salida.AppendLine($"{paso.Paso} | {paso.BloqueBasico} | {UnaLinea(paso.Tecnica)} | {UnaLinea(paso.IrAntes)} | {UnaLinea(paso.IrDespues)} | {UnaLinea(paso.Justificacion)}");
            salida.AppendLine();
            salida.AppendLine("Archivos exportados en la carpeta ejemplos.");
            txtOutput.Text = salida.ToString();
        }

        private void btnCodigoObjeto_Click(object? sender, EventArgs e)
        {
            if (!PrepararFaseObjeto(out var salidaProceso))
            {
                txtOutput.Text = salidaProceso;
                return;
            }

            MostrarCodigoObjetoEnModal();

            var salida = new StringBuilder(salidaProceso);
            salida.AppendLine();
            salida.AppendLine("=== CÓDIGO OBJETO (.ASM) ===");
            salida.AppendLine(ultimoCodigoObjetoAsm);
            salida.AppendLine();
            salida.AppendLine("=== TABLA DE ASIGNACIÓN DE REGISTROS ===");
            AppendTablaRegistros(salida);
            txtOutput.Text = salida.ToString();
        }

        private void btnGuardarEjemplo_Click(object? sender, EventArgs e)
        {
            if (!PrepararFaseObjeto(out var salidaProceso))
            {
                txtOutput.Text = salidaProceso;
                return;
            }

            var dirEjecutable = new DirectoryInfo(Application.StartupPath);
            var dirRaiz = dirEjecutable.Parent?.Parent?.Parent?.Parent ?? dirEjecutable;
            var carpetaEjemplos = Path.Combine(dirRaiz.FullName, "ejemplos");
            Directory.CreateDirectory(carpetaEjemplos);

            // Entregables requeridos por la rúbrica de la Unidad 4
            var rutaReporte = Path.Combine(carpetaEjemplos, "Reporte_Unidad4.txt");
            var rutaAsm = Path.Combine(carpetaEjemplos, "codigo_objeto.asm");
            var rutaCfg = Path.Combine(carpetaEjemplos, "gfg_diagrama.png");

            File.WriteAllText(rutaReporte, GenerarReporteUnidad4());
            File.WriteAllText(rutaAsm, ultimoCodigoObjetoAsm);
            ExportarDiagramaGfg(rutaCfg);

            var salida = new StringBuilder(salidaProceso);
            salida.AppendLine();
            salida.AppendLine("Entregables de Unidad 4 guardados en carpeta ejemplos:");
            salida.AppendLine($"  ✓ {rutaReporte}");
            salida.AppendLine($"  ✓ {rutaAsm}");
            salida.AppendLine($"  ✓ {rutaCfg}");
            txtOutput.Text = salida.ToString();

            MessageBox.Show(this,
                $"Entregables de Unidad 4 guardados correctamente en:\r\n{carpetaEjemplos}\r\n\r\n" +
                $"• Reporte_Unidad4.txt\r\n• codigo_objeto.asm\r\n• gfg_diagrama.png",
                "Unidad 4 – Archivos guardados",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        /// <summary>
        /// Genera el reporte consolidado de la Unidad 4 con bitácora, tabla de registros y código .asm.
        /// </summary>
        private string GenerarReporteUnidad4()
        {
            var reporte = new StringBuilder();
            reporte.AppendLine(new string('=', 80));
            reporte.AppendLine("REPORTE UNIDAD 4 – GENERACIÓN DE CÓDIGO OBJETO");
            reporte.AppendLine("Compilador de Lenguaje Estructurado");
            reporte.AppendLine(new string('=', 80));
            reporte.AppendLine();
            reporte.AppendLine("1. CÓDIGO FUENTE DE ENTRADA");
            reporte.AppendLine(new string('-', 80));
            reporte.AppendLine(txtEditor.Text);
            reporte.AppendLine();
            reporte.AppendLine("2. RESUMEN LÉXICO / SINTÁCTICO / SEMÁNTICO");
            reporte.AppendLine(new string('-', 80));
            reporte.AppendLine($"Tokens (sin EOF): {tokens.Count(token => token.Tipo != TipoToken.FinDeArchivo)}");
            reporte.AppendLine($"Errores léxicos:  {analizadorLexico.Errores.Count}");
            reporte.AppendLine($"IR antes de optimización: {ultimoIrAntes.Count} instrucciones");
            reporte.AppendLine($"IR optimizado:            {ultimoIrDespues.Count} instrucciones");
            reporte.AppendLine();
            reporte.AppendLine("3. CÓDIGO INTERMEDIO ANTES DE OPTIMIZAR (BEFORE)");
            reporte.AppendLine(new string('-', 80));
            foreach (var instruccion in ultimoIrAntes) reporte.AppendLine(instruccion.ToString());
            reporte.AppendLine();
            reporte.AppendLine("4. CÓDIGO INTERMEDIO OPTIMIZADO (AFTER)");
            reporte.AppendLine(new string('-', 80));
            foreach (var instruccion in ultimoIrDespues) reporte.AppendLine(instruccion.ToString());
            reporte.AppendLine();
            reporte.AppendLine("5. BITÁCORA DE TRANSFORMACIONES / PASOS");
            reporte.AppendLine(new string('-', 80));
            reporte.AppendLine("Trans # | Bloque Básico | Técnica Aplicada | Código Original | Código Optimizado | Justificación");
            if (ultimoOptimizador is not null)
                foreach (var paso in ultimoOptimizador.Bitacora)
                    reporte.AppendLine($"{paso.Paso} | {paso.BloqueBasico} | {UnaLinea(paso.Tecnica)} | {UnaLinea(paso.IrAntes)} | {UnaLinea(paso.IrDespues)} | {UnaLinea(paso.Justificacion)}");
            reporte.AppendLine();
            reporte.AppendLine("6. TABLA DEL GRAFO DE FLUJO DE CONTROL (GFG / CFG)");
            reporte.AppendLine(new string('-', 82));
            reporte.AppendLine(string.Format("{0,-10} | {1,-40} | {2,-15} | {3,-15}", "Bloque", "Instrucciones Comprendidas", "Predecesores", "Sucesores"));
            reporte.AppendLine(new string('-', 82));
            foreach (var fila in bloquesOriginales.Concat(bloquesOptimizados))
            {
                var inst = UnaLinea(fila.InstruccionesComprendidas);
                reporte.AppendLine(string.Format("{0,-10} | {1,-40} | {2,-15} | {3,-15}",
                    fila.BloqueBasico, inst, fila.Predecesores, fila.Sucesores));
            }
            reporte.AppendLine();
            reporte.AppendLine("7. TABLA DE ASIGNACIÓN DE REGISTROS");
            reporte.AppendLine(new string('-', 80));
            reporte.AppendLine(string.Format("{0,-20} | {1,-20}", "Símbolo / Variable", "Registro Asignado"));
            reporte.AppendLine(new string('-', 45));
            AppendTablaRegistros(reporte);
            reporte.AppendLine();
            reporte.AppendLine("8. CÓDIGO OBJETO GENERADO (.ASM)");
            reporte.AppendLine(new string('-', 80));
            reporte.AppendLine(ultimoCodigoObjetoAsm);
            reporte.AppendLine();
            AgregarAnalisisDeResultados(reporte);
            return reporte.ToString();
        }

        /// <summary>
        /// Sección 9 del reporte: análisis automático de lo que hizo el optimizador (técnicas, beneficios y aporte del GFG).
        /// </summary>
        private void AgregarAnalisisDeResultados(StringBuilder reporte)
        {
            var antes = ultimoIrAntes.Count;
            var despues = ultimoIrDespues.Count;
            var eliminadas = antes - despues;
            var porcentaje = antes == 0 ? 0 : eliminadas * 100.0 / antes;
            var pasos = ultimoOptimizador?.Bitacora.ToList() ?? [];

            reporte.AppendLine("9. ANÁLISIS DE RESULTADOS");
            reporte.AppendLine(new string('-', 80));
            reporte.AppendLine($"Instrucciones IR: {antes} antes -> {despues} después ({eliminadas} menos, {porcentaje:0.#}% de reducción).");
            reporte.AppendLine($"Bloques básicos / nodos del GFG: {bloquesOriginales.Count} originales, {bloquesOptimizados.Count} optimizados.");
            reporte.AppendLine($"Transformaciones registradas en la bitácora: {pasos.Count}.");
            if (pasos.Count == 0)
            {
                reporte.AppendLine("No se encontraron oportunidades de optimización: el código ya era mínimo para las técnicas implementadas.");
            }
            else
            {
                reporte.AppendLine("Técnicas aplicadas (veces):");
                foreach (var grupo in pasos.GroupBy(paso => UnaLinea(paso.Tecnica)).OrderByDescending(g => g.Count()))
                    reporte.AppendLine($"  - {grupo.Key}: {grupo.Count()}");
                reporte.AppendLine("Beneficio: menos instrucciones y temporales, por lo que el código objeto usa menos registros, menos accesos a memoria y menos saltos.");
            }
            reporte.AppendLine("Aporte del GFG: el análisis por bloques básicos limita cada transformación a su bloque (o a los caminos válidos del grafo), de modo que no se propagan valores a través de saltos ni se eliminan asignaciones que otro bloque (p. ej. un ciclo) todavía necesita.");
            reporte.AppendLine("Código objeto: se generó TASM de 16 bits (AX–DX, INT 21H) a partir del IR optimizado; la tabla de registros (sección 7) muestra la asignación.");
        }

        // Mantenemos el alias para compatibilidad interna
        private string GenerarReporteOptimizacion() => GenerarReporteUnidad4();

        private bool PrepararFaseObjeto(out string salidaProceso)
        {
            AnalizarLexico();
            var salida = new StringBuilder(txtOutput.Text);
            salida.AppendLine();
            salida.AppendLine("=== GENERACIÓN DE CÓDIGO OBJETO ===");

            if (analizadorLexico.Errores.Count > 0)
            {
                salida.AppendLine("No se generó código objeto porque existen errores léxicos.");
                salidaProceso = salida.ToString();
                return false;
            }

            var sintactico = new AnalizadorSintactico();
            sintactico.Analizar(tokens);
            if (sintactico.Errores.Count > 0 || sintactico.Arbol is null)
            {
                salida.AppendLine("No se generó código objeto porque existen errores sintácticos.");
                foreach (var error in sintactico.Errores) salida.AppendLine(error.ToString());
                salidaProceso = salida.ToString();
                return false;
            }

            var semantico = new AnalizadorSemantico();
            semantico.Analizar(sintactico.Arbol);
            if (semantico.Errores.Count > 0)
            {
                salida.AppendLine("No se generó código objeto porque existen errores semánticos.");
                foreach (var error in semantico.Errores) salida.AppendLine(error);
                salidaProceso = salida.ToString();
                return false;
            }

            CargarArbolSintactico(sintactico.Arbol);
            var antes = new GeneradorIR().Generar(sintactico.Arbol).ToList();
            var optimizador = new OptimizadorIR();
            var despues = optimizador.Optimizar(antes);

            ultimoIrAntes = antes;
            ultimoIrDespues = despues;
            ultimoOptimizador = optimizador;
            bloquesOriginales = optimizador.ConstruirTablaGfg(antes);
            bloquesOptimizados = optimizador.ConstruirTablaGfg(despues);
            ultimoGfg = bloquesOptimizados;
            ActualizarFormularioGfg(true);

            // Generación TASM (ir/CodeGenerator.cs). Lanza ArgumentException/InvalidOperationException si el programa
            // no se puede representar en TASM de 16 bits (variables que no sean int, enteros fuera de rango, nombres no ASCII...).
            try
            {
                var generadorObjeto = new CodeGenerator();
                ultimoCodigoObjetoAsm = generadorObjeto.GenerarEnsamblador(despues, semantico.TablaSimbolos);
                ultimaTablaRegistros = generadorObjeto.TablaRegistros.ToDictionary(
                    fila => fila.Valor,
                    fila => $"{fila.Tipo} | registros: {fila.Registros} | en memoria: {fila.Memoria}",
                    StringComparer.Ordinal);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                salida.AppendLine("No se generó código objeto: " + ex.Message);
                salidaProceso = salida.ToString();
                return false;
            }

            salida.AppendLine("Fase objeto generada correctamente.");
            salidaProceso = salida.ToString();
            return true;
        }

        private void MostrarCodigoObjetoEnModal()
        {
            if (formCodigoObjeto is null || formCodigoObjeto.IsDisposed)
                formCodigoObjeto = new FormCodigoObjeto();

            formCodigoObjeto.CargarContenido(ultimoCodigoObjetoAsm, ultimaTablaRegistros);
            formCodigoObjeto.ShowDialog(this);
        }

        private void AppendTablaRegistros(StringBuilder salida)
        {
            if (ultimaTablaRegistros.Count == 0)
            {
                salida.AppendLine("(Sin asignaciones de registros)");
                return;
            }

            foreach (var asignacion in ultimaTablaRegistros.OrderBy(item => item.Key, StringComparer.Ordinal))
                salida.AppendLine($"{asignacion.Key,-20} | {asignacion.Value}");
        }

        private void ExportarDiagramaGfg(string rutaArchivo)
        {
            if (formGFG is null || formGFG.IsDisposed)
            {
                formGFG = new FormGFG();
                formGFG.FormClosed += (_, _) => formGFG = null;
            }

            ActualizarFormularioGfg(bloquesOptimizados.Count > 0);
            formGFG.ExportarDiagramaPng(rutaArchivo, bloquesOptimizados.Count > 0);
        }

        private static string UnaLinea(string texto) =>
            texto.Replace("\r", " ").Replace("\n", " ").Trim();

        private void CargarArbolSintactico(ProgramaAST programa)
        {
            var raiz = AdaptadorArbolSintactico.Convertir(programa);
            raiz.ExpandAll();
            if (formAST is not null && !formAST.IsDisposed)
                formAST.MostrarArbol(raiz);
            ultimoArbolSintactico = raiz;
        }

        private TreeNode? ultimoArbolSintactico;

        private void btnVerAST_Click(object? sender, EventArgs e)
        {
            if (ultimoArbolSintactico is null)
            {
                MessageBox.Show(this, "Ejecute un análisis sintáctico, genere el IR u optimícelo para visualizar el AST.",
                    "AST no disponible", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (formAST is null || formAST.IsDisposed)
            {
                formAST = new FormAST();
                formAST.FormClosed += (_, _) => formAST = null;
            }

            formAST.MostrarArbol(ultimoArbolSintactico);
            formAST.ShowDialog(this);
        }

        private void btnGrafo_Click(object? sender, EventArgs e)
        {
            menuGrafo.Show(btnGrafo, 0, btnGrafo.Height);
        }

        private void menuVistaGrafica_Click(object? sender, EventArgs e)
        {
            AbrirFormularioGfg(true);
        }

        private void menuVistaTabla_Click(object? sender, EventArgs e)
        {
            AbrirFormularioGfg(false);
        }

        private void AbrirFormularioGfg(bool vistaGrafica)
        {
            if (formGFG is null || formGFG.IsDisposed)
            {
                formGFG = new FormGFG();
                formGFG.FormClosed += (_, _) => formGFG = null;
            }

            ActualizarFormularioGfg(ultimoGfg == bloquesOptimizados && bloquesOptimizados.Count > 0);
            formGFG.SeleccionarVista(vistaGrafica);
            formGFG.Show(this);
            formGFG.BringToFront();
        }

        private void ActualizarFormularioGfg(bool mostrarOptimizado)
        {
            ultimoGfg = mostrarOptimizado ? bloquesOptimizados : bloquesOriginales;
            if (formGFG is null || formGFG.IsDisposed) return;
            formGFG.CargarDatos(bloquesOriginales, bloquesOptimizados, mostrarOptimizado);
        }

        private void AnalizarLexico()
        {
            tokens = analizadorLexico.Analizar(txtEditor.Text);
            dgvTokens.Rows.Clear();
            foreach (var token in tokens.Where(token => token.Tipo != TipoToken.FinDeArchivo))
                //dgvTokens.Rows.Add(token.Lexema, ObtenerCategoria(token.Tipo), token.Tipo, token.Linea, token.Columna); 
                dgvTokens.Rows.Add(token.Lexema, token.Tipo, token.Linea, token.Columna);

            var salida = new StringBuilder();
            salida.AppendLine("=== ANÁLISIS LÉXICO ===");
            salida.AppendLine($"Tokens encontrados: {tokens.Count(token => token.Tipo != TipoToken.FinDeArchivo)}");
            if (analizadorLexico.Errores.Count == 0) salida.AppendLine("No se encontraron errores léxicos.");
            else
            {
                salida.AppendLine($"Errores léxicos encontrados: {analizadorLexico.Errores.Count}");
                foreach (var error in analizadorLexico.Errores) salida.AppendLine(error.ToString());
            }
            txtOutput.Text = salida.ToString();
        }

        private static string ObtenerCategoria(TipoToken tipo) => tipo switch
        {
            TipoToken.PalabraReservada => "Palabra reservada",
            TipoToken.Identificador => "Identificador",
            TipoToken.LiteralEntero => "Literal entero",
            TipoToken.LiteralDecimal => "Literal decimal",
            TipoToken.LiteralTexto => "Literal de texto",
            TipoToken.CadenaNoCerrada => "Cadena no cerrada",
            TipoToken.LiteralBooleano => "Literal booleano",
            TipoToken.Desconocido => "Desconocido",
            TipoToken.FinDeArchivo => "Fin de archivo",
            _ when tipo.ToString().StartsWith("Operador", StringComparison.Ordinal) => "Operador",
            _ => "Delimitador"
        };

        private static void GuardarEjemplos()
        {
            // guardamos los ejemplos en una carpeta común para poder revisarlos
            var carpeta = Path.Combine(Environment.CurrentDirectory, "ejemplos");
            Directory.CreateDirectory(carpeta);

            File.WriteAllLines(Path.Combine(carpeta, "aritmetica.txt"),
            [
                "Instrucción:",
                "int resultado = 4 * 2;",
                "",
                "Salida:",
                "#1 (*, 4, 2, t1)",
                "#2 (=, t1, , resultado)"
            ]);

            File.WriteAllLines(Path.Combine(carpeta, "if_else.txt"),
            [
                "Instrucción:",
                "int x = 4;",
                "if (x > 2) {",
                "    x = x + 1;",
                "} else {",
                "    x = x - 1;",
                "}",
                "",
                "Salida:",
                "#1 (=, 4, , x)",
                "#2 (>, x, 2, t1)",
                "#3 (IF_FALSE, t1, , L1)",
                "#4 (+, x, 1, t2)",
                "#5 (=, t2, , x)",
                "#6 (GOTO, , , L2)",
                "#7 (LABEL, , , L1)",
                "#8 (-, x, 1, t3)",
                "#9 (=, t3, , x)",
                "#10 (LABEL, , , L2)"
            ]);
        }
    }
}
