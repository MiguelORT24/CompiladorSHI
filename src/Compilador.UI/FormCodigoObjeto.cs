namespace Compilador.UI;

/// <summary>
/// Formulario modal que muestra el código ensamblador (.asm) generado
/// y la tabla de asignación de registros (Unidad 4 – Generación de Código Objeto).
/// </summary>
public sealed class FormCodigoObjeto : Form
{
    private readonly TabControl tabs = new();
    private readonly TabPage tabAsm = new();
    private readonly TabPage tabRegistros = new();
    private readonly TextBox txtAsm = new();
    private readonly DataGridView dgvRegistros = new();
    private readonly Panel panelBotones = new();
    private readonly Button btnGuardarASM = new();
    private readonly Button btnCerrar = new();

    public FormCodigoObjeto()
    {
        Text = "Código Objeto (.asm) — Generación de Código";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(700, 500);
        Size = new Size(950, 650);

        // --- Pestaña ASM (código ensamblador de solo lectura, fuente monoespaciada) ---
        txtAsm.Multiline = true;
        txtAsm.ReadOnly = true;
        txtAsm.ScrollBars = ScrollBars.Both;
        txtAsm.WordWrap = false;
        txtAsm.Font = new Font("Consolas", 10F);
        txtAsm.Dock = DockStyle.Fill;

        tabAsm.Text = "Archivo .ASM";
        tabAsm.Controls.Add(txtAsm);

        // --- Pestaña Tabla de Asignación de Registros (DataGridView) ---
        ConfigurarTablaRegistros();
        tabRegistros.Text = "Tabla de Asignación de Registros";
        tabRegistros.Controls.Add(dgvRegistros);

        tabs.Dock = DockStyle.Fill;
        tabs.TabPages.Add(tabAsm);
        tabs.TabPages.Add(tabRegistros);

        // --- Barra de botones inferior ---
        ConfigurarBotones();

        Controls.Add(tabs);
        Controls.Add(panelBotones);   // se agrega después para que quede al fondo (DockStyle.Bottom)
    }

    private void ConfigurarTablaRegistros()
    {
        dgvRegistros.Dock = DockStyle.Fill;
        dgvRegistros.AllowUserToAddRows = false;
        dgvRegistros.ReadOnly = true;
        dgvRegistros.RowHeadersVisible = false;
        dgvRegistros.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvRegistros.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        dgvRegistros.Font = new Font("Consolas", 10F);
        dgvRegistros.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvRegistros.Columns.Add("Simbolo", "Símbolo / Variable");
        dgvRegistros.Columns.Add("Registro", "Registro Asignado (EAX, EBX…)");
    }

    private void ConfigurarBotones()
    {
        // Botón "Guardar como .asm"
        btnGuardarASM.Text = "💾  Guardar como .asm";
        btnGuardarASM.Size = new Size(185, 32);
        btnGuardarASM.Margin = new Padding(4, 6, 4, 6);
        btnGuardarASM.UseVisualStyleBackColor = true;
        btnGuardarASM.Click += btnGuardarASM_Click;

        // Botón "Cerrar"
        btnCerrar.Text = "Cerrar";
        btnCerrar.Size = new Size(90, 32);
        btnCerrar.Margin = new Padding(4, 6, 4, 6);
        btnCerrar.UseVisualStyleBackColor = true;
        btnCerrar.Click += (_, _) => Close();

        // Panel inferior con los botones alineados a la derecha
        panelBotones.Dock = DockStyle.Bottom;
        panelBotones.Height = 44;
        panelBotones.Padding = new Padding(4, 0, 4, 0);

        // FlowLayoutPanel alineado a la derecha dentro del panel
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0)
        };
        flow.Controls.Add(btnGuardarASM);
        flow.Controls.Add(btnCerrar);

        panelBotones.Controls.Add(flow);
    }

    /// <summary>
    /// Abre un <see cref="SaveFileDialog"/> para que el usuario elija dónde guardar el
    /// código ensamblador generado y escribe el archivo en la ruta seleccionada.
    /// </summary>
    private void btnGuardarASM_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtAsm.Text))
        {
            MessageBox.Show(this,
                "No hay código ensamblador generado para guardar.\r\nEjecute primero «Generar Código Objeto (.asm)».",
                "Sin contenido",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        using var dialogo = new SaveFileDialog
        {
            Title = "Guardar Código Objeto en Ensamblador",
            Filter = "Archivos de Ensamblador (*.asm)|*.asm|Todos los archivos (*.*)|*.*",
            DefaultExt = "asm",
            FileName = "codigo_objeto.asm",
            OverwritePrompt = true
        };

        if (dialogo.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            // ASCII sin BOM: el BOM de UTF-8 al inicio del archivo puede confundir a TASM.
            File.WriteAllText(dialogo.FileName, txtAsm.Text, System.Text.Encoding.ASCII);

            MessageBox.Show(this,
                $"Archivo guardado correctamente en:\r\n{dialogo.FileName}",
                "Archivo guardado",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                $"No se pudo guardar el archivo:\r\n{ex.Message}",
                "Error al guardar",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Carga el código ASM generado y la tabla de asignación de registros en el formulario.
    /// </summary>
    public void CargarContenido(string asm, IReadOnlyDictionary<string, string> tablaRegistros)
    {
        txtAsm.Text = asm;

        dgvRegistros.Rows.Clear();
        if (tablaRegistros.Count == 0)
        {
            dgvRegistros.Rows.Add("(sin asignaciones)", "—");
        }
        else
        {
            foreach (var item in tablaRegistros.OrderBy(item => item.Key, StringComparer.Ordinal))
                dgvRegistros.Rows.Add(item.Key, item.Value);
        }

        tabs.SelectedIndex = 0;
    }
}
