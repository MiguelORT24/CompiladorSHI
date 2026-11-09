using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Compilador.IR;

namespace Compilador.UI;

public sealed class FormGFG : Form
{
    private readonly TabControl tabControlVistas = new();
    private readonly TabPage tabVistaTabla = new();
    private readonly TabPage tabVistaGrafica = new();
    private readonly DataGridView dgvTabla = new();
    private readonly PictureBox picGrafoGFG = new();
    private IReadOnlyList<FilaGfg> filasOriginales = [];
    private IReadOnlyList<FilaGfg> filasOptimizadas = [];
    private bool mostrarOptimizado;

    public FormGFG()
    {
        Text = "Grafo de Control (CFG)";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(850, 550);
        Size = new Size(1100, 750);

        ConfigurarTabla();
        ConfigurarGrafica();

        tabVistaTabla.Text = "Vista Tabla";
        tabVistaTabla.Padding = new Padding(3);
        tabVistaTabla.Controls.Add(dgvTabla);
        tabVistaGrafica.Text = "Vista Gráfica";
        tabVistaGrafica.Padding = new Padding(3);
        tabVistaGrafica.AutoScroll = true;
        tabVistaGrafica.Controls.Add(picGrafoGFG);

        tabControlVistas.Dock = DockStyle.Fill;
        tabControlVistas.TabPages.Add(tabVistaTabla);
        tabControlVistas.TabPages.Add(tabVistaGrafica);
        Controls.Add(tabControlVistas);
    }

    public void CargarDatos(IReadOnlyList<FilaGfg> originales,
        IReadOnlyList<FilaGfg> optimizadas, bool mostrarVistaOptimizada)
    {
        filasOriginales = originales;
        filasOptimizadas = optimizadas;
        mostrarOptimizado = mostrarVistaOptimizada;
        CargarTabla();
        picGrafoGFG.Invalidate();
    }

    public void SeleccionarVista(bool grafica) => tabControlVistas.SelectedIndex = grafica ? 1 : 0;

    public void ExportarDiagramaPng(string rutaArchivo, bool vistaOptimizada)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rutaArchivo);

        mostrarOptimizado = vistaOptimizada;
        picGrafoGFG.Invalidate();
        picGrafoGFG.Update();

        using var bitmap = new Bitmap(picGrafoGFG.Width, picGrafoGFG.Height);
        picGrafoGFG.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
        bitmap.Save(rutaArchivo, ImageFormat.Png);
    }

    private void ConfigurarTabla()
    {
        dgvTabla.Dock = DockStyle.Fill;
        dgvTabla.AllowUserToAddRows = false;
        dgvTabla.ReadOnly = true;
        dgvTabla.RowHeadersVisible = false;
        dgvTabla.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvTabla.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        dgvTabla.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        dgvTabla.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        dgvTabla.Columns.Add("BloqueBasico", "Bloque Básico");
        dgvTabla.Columns.Add("Instrucciones", "Instrucciones Comprendidas");
        dgvTabla.Columns.Add("Predecesores", "Predecesores");
        dgvTabla.Columns.Add("Sucesores", "Sucesores");
        dgvTabla.Columns.Add("Estado", "Estado / Comentario");
        dgvTabla.Columns["Instrucciones"]!.MinimumWidth = 260;
    }

    private void ConfigurarGrafica()
    {
        picGrafoGFG.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        picGrafoGFG.BackColor = Color.White;
        picGrafoGFG.BorderStyle = BorderStyle.FixedSingle;
        picGrafoGFG.Size = new Size(850, 800);
        picGrafoGFG.Paint += picGrafoGFG_Paint;
    }

    private void CargarTabla()
    {
        dgvTabla.Rows.Clear();
        AgregarFilas(filasOriginales, "GFG original");
        dgvTabla.Rows.Add("", "=== GFG OPTIMIZADO ===", "", "", "");
        AgregarFilas(filasOptimizadas, "GFG optimizado");
    }

    private void AgregarFilas(IReadOnlyList<FilaGfg> filas, string comentario)
    {
        if (filas.Count == 0)
        {
            dgvTabla.Rows.Add("Entry", "Inicio del programa", "-", "Exit", comentario);
            return;
        }

        dgvTabla.Rows.Add("Entry", "Inicio del programa", "-", filas[0].BloqueBasico, comentario);
        for (var indice = 0; indice < filas.Count; indice++)
        {
            var fila = filas[indice];
            var predecesores = indice == 0 ? "Entry" : fila.Predecesores;
            dgvTabla.Rows.Add(fila.BloqueBasico, fila.InstruccionesComprendidas,
                predecesores, fila.Sucesores, $"{comentario}: {fila.EstadoComentario}");
        }

        var predecesoresSalida = string.Join(", ", filas
            .Where(fila => fila.Sucesores == "Exit")
            .Select(fila => fila.BloqueBasico));
        dgvTabla.Rows.Add("Exit", "Fin de función",
            string.IsNullOrEmpty(predecesoresSalida) ? "-" : predecesoresSalida, "-", "Nodo de Salida");
    }

    private void picGrafoGFG_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.White);

        var filas = mostrarOptimizado ? filasOptimizadas : filasOriginales;
        if (filas.Count == 0)
        {
            using var pincelVacio = new SolidBrush(Color.Gray);
            g.DrawString("Ejecute Código Intermedio u Optimizar IR para visualizar el CFG.", Font, pincelVacio, 20, 20);
            return;
        }

        const int anchoNodo = 220;
        const int altoNodo = 60;
        const int separacionVertical = 90;
        const int margen = 30;
        var filasPorNombre = filas.ToDictionary(fila => fila.BloqueBasico, fila => fila);
        var sucesores = filas.ToDictionary(fila => fila.BloqueBasico,
            fila => ObtenerNombres(fila.Sucesores).ToList());
        var nombres = filas.Select(fila => fila.BloqueBasico).ToList();
        var entrada = nombres.Count > 0 ? nombres[0] : "Exit";
        var sucesoresEntrada = new Dictionary<string, List<string>> { ["Entry"] = [entrada] };
        foreach (var (nombre, destinos) in sucesores)
            sucesoresEntrada[nombre] = destinos;

        var niveles = new Dictionary<string, int> { ["Entry"] = 0 };
        var pendientes = new Queue<string>(["Entry"]);
        var visitados = new HashSet<string>();
        while (pendientes.Count > 0)
        {
            var actual = pendientes.Dequeue();
            if (!visitados.Add(actual)) continue;
            foreach (var destino in sucesoresEntrada.GetValueOrDefault(actual, []))
            {
                var nivelDestino = niveles[actual] + 1;
                if (!niveles.ContainsKey(destino))
                {
                    niveles[destino] = nivelDestino;
                    pendientes.Enqueue(destino);
                }
            }
        }

        var predecesoresExit = filas.Where(fila => ObtenerNombres(fila.Sucesores).Contains("Exit"))
            .Select(fila => fila.BloqueBasico).ToList();
        var nivelExit = niveles.TryGetValue("Exit", out var nivelCalculado) ? nivelCalculado :
            predecesoresExit.Count == 0 ? niveles.Values.DefaultIfEmpty(0).Max() + 1 :
            predecesoresExit.Max(nivel => niveles.GetValueOrDefault(nivel, 0)) + 1;
        niveles["Exit"] = nivelExit;
        sucesoresEntrada["Exit"] = [];

        var inalcanzables = nombres.Where(nombre => !niveles.ContainsKey(nombre)).ToList();
        var posiciones = new Dictionary<string, Rectangle>();
        var gruposPorNivel = niveles.Where(par => par.Key != "Exit" && !inalcanzables.Contains(par.Key))
            .GroupBy(par => par.Value).OrderBy(grupo => grupo.Key).ToList();
        var cantidadMaximaPorNivel = gruposPorNivel.Select(grupo => grupo.Count()).DefaultIfEmpty(1).Max();
        var anchoFlujo = Math.Max(620, cantidadMaximaPorNivel * (anchoNodo + 30));
        var anchoLienzo = anchoFlujo + 270;

        foreach (var grupo in gruposPorNivel)
        {
            var elementos = grupo.Select(par => par.Key).ToList();
            for (var indice = 0; indice < elementos.Count; indice++)
            {
                var centroX = (indice + 1) * anchoFlujo / (elementos.Count + 1);
                var x = Math.Max(margen, centroX - anchoNodo / 2);
                posiciones[elementos[indice]] = new Rectangle(x,
                    margen + grupo.Key * separacionVertical, anchoNodo, altoNodo);
            }
        }

        posiciones["Exit"] = new Rectangle((anchoFlujo - anchoNodo) / 2,
            margen + nivelExit * separacionVertical, anchoNodo, altoNodo);
        for (var indice = 0; indice < inalcanzables.Count; indice++)
            posiciones[inalcanzables[indice]] = new Rectangle(anchoFlujo + 20,
                margen + indice * separacionVertical, anchoNodo, altoNodo);

        using var fuenteTitulo = new Font("Segoe UI", 9, FontStyle.Bold);
        using var fuenteTexto = new Font("Segoe UI", 8, FontStyle.Regular);
        using var lapizBorde = new Pen(Color.Navy, 2);
        using var lapizInalcanzable = new Pen(Color.IndianRed, 2) { DashStyle = DashStyle.Dash };
        using var lapizFlecha = new Pen(Color.Black, 2);
        using var puntaFlecha = new AdjustableArrowCap(4, 4);
        lapizFlecha.CustomEndCap = puntaFlecha;

        foreach (var (origenNombre, destinos) in sucesoresEntrada)
        {
            if (!posiciones.TryGetValue(origenNombre, out var origen)) continue;
            for (var indiceDestino = 0; indiceDestino < destinos.Count; indiceDestino++)
            {
                var destinoNombre = destinos[indiceDestino];
                if (!posiciones.TryGetValue(destinoNombre, out var destino)) continue;
                g.DrawLine(lapizFlecha, origen.Left + origen.Width / 2, origen.Bottom,
                    destino.Left + destino.Width / 2, destino.Top);

                if (destinos.Count > 1)
                {
                    var etiqueta = indiceDestino == 0 ? "True" : indiceDestino == 1 ? "False" : $"Rama {indiceDestino + 1}";
                    var color = indiceDestino == 0 ? Brushes.Green : indiceDestino == 1 ? Brushes.Red : Brushes.DarkSlateGray;
                    var puntoX = (origen.Left + origen.Width / 2 + destino.Left + destino.Width / 2) / 2;
                    var puntoY = (origen.Bottom + destino.Top) / 2 - 12;
                    g.DrawString(etiqueta, fuenteTexto, color, puntoX, puntoY);
                }
            }
        }

        foreach (var nombre in posiciones.Keys)
        {
            var esInalcanzable = inalcanzables.Contains(nombre);
            var fila = filasPorNombre.GetValueOrDefault(nombre);
            var instrucciones = fila?.InstruccionesComprendidas ??
                (nombre == "Entry" ? "Inicio del flujo" : "Fin de función");
            var fondo = nombre == "Entry" || nombre == "Exit" ? Brushes.LightGray :
                esInalcanzable ? Brushes.MistyRose : Brushes.LightSkyBlue;
            DibujarNodo(g, posiciones[nombre], nombre, instrucciones, fondo,
                esInalcanzable ? lapizInalcanzable : lapizBorde, fuenteTitulo, fuenteTexto);
        }

        var anchoNecesario = Math.Max(anchoLienzo, posiciones.Values.Max(rectangulo => rectangulo.Right) + margen);
        var altoNecesario = posiciones.Values.Max(rectangulo => rectangulo.Bottom) + margen;
        if (picGrafoGFG.Width != anchoNecesario || picGrafoGFG.Height != altoNecesario)
            picGrafoGFG.Size = new Size(anchoNecesario, altoNecesario);
    }

    private static IEnumerable<string> ObtenerNombres(string texto) =>
        texto.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private static void DibujarNodo(Graphics g, Rectangle rectangulo, string titulo, string contenido,
        Brush fondo, Pen borde, Font fuenteTitulo, Font fuenteContenido)
    {
        g.FillRectangle(fondo, rectangulo);
        g.DrawRectangle(borde, rectangulo);
        using var formatoTitulo = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Near,
            Trimming = StringTrimming.EllipsisCharacter
        };
        using var formatoContenido = new StringFormat
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Near,
            FormatFlags = StringFormatFlags.LineLimit,
            Trimming = StringTrimming.EllipsisCharacter
        };
        var areaTitulo = new RectangleF(rectangulo.X + 6, rectangulo.Y + 4, rectangulo.Width - 12, 18);
        var areaContenido = new RectangleF(rectangulo.X + 6, rectangulo.Y + 22,
            rectangulo.Width - 12, rectangulo.Height - 26);
        g.DrawString(titulo, fuenteTitulo, Brushes.DarkBlue, areaTitulo, formatoTitulo);
        g.DrawString(contenido, fuenteContenido, Brushes.Black, areaContenido, formatoContenido);
    }
}
