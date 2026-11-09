namespace Compilador.UI
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;
        private RichTextBox txtEditor;
        private Button btnLexico;
        private Button btnSintactico;
        private Button btnSemantico;
        private Button btnCodigoIntermedio;
        private Button btnOptimizar;
        private Button btnCodigoObjeto;
        private DataGridView dgvTokens;
        private TextBox txtOutput;
        private Label lblEditor;
        private Label lblTokens;
        private Label lblOutput;
        private TableLayoutPanel tablaPanelIzquierdo;
        private FlowLayoutPanel flowLayoutPanelBotones;
        private Button btnGuardarEjemplo;
        private Button btnVerAST;
        private Button btnGrafo;
        private ContextMenuStrip menuGrafo;
        private ToolStripMenuItem menuVistaGrafica;
        private ToolStripMenuItem menuVistaTabla;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            txtEditor = new RichTextBox();
            btnLexico = new Button();
            btnSintactico = new Button();
            btnSemantico = new Button();
            btnCodigoIntermedio = new Button();
            btnOptimizar = new Button();
            btnCodigoObjeto = new Button();
            dgvTokens = new DataGridView();
            txtOutput = new TextBox();
            lblEditor = new Label();
            lblTokens = new Label();
            lblOutput = new Label();
            tablaPanelIzquierdo = new TableLayoutPanel();
            flowLayoutPanelBotones = new FlowLayoutPanel();
            btnGuardarEjemplo = new Button();
            btnVerAST = new Button();
            btnGrafo = new Button();
            menuGrafo = new ContextMenuStrip(components);
            menuVistaGrafica = new ToolStripMenuItem();
            menuVistaTabla = new ToolStripMenuItem();
            ((System.ComponentModel.ISupportInitialize)dgvTokens).BeginInit();
            SuspendLayout();

            tablaPanelIzquierdo.ColumnCount = 1;
            tablaPanelIzquierdo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tablaPanelIzquierdo.Dock = DockStyle.Fill;
            tablaPanelIzquierdo.RowCount = 7;
            tablaPanelIzquierdo.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));
            tablaPanelIzquierdo.RowStyles.Add(new RowStyle(SizeType.Percent, 28F));
            tablaPanelIzquierdo.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            tablaPanelIzquierdo.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));
            tablaPanelIzquierdo.RowStyles.Add(new RowStyle(SizeType.Percent, 37F));
            tablaPanelIzquierdo.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));
            tablaPanelIzquierdo.RowStyles.Add(new RowStyle(SizeType.Percent, 35F));
            tablaPanelIzquierdo.Padding = new Padding(8);
            tablaPanelIzquierdo.TabIndex = 0;

            lblEditor.AutoSize = true;
            lblEditor.Dock = DockStyle.Fill;
            lblEditor.Padding = new Padding(0, 4, 0, 0);
            lblEditor.Text = "Código fuente";

            txtEditor.Dock = DockStyle.Fill;
            txtEditor.Font = new Font("Consolas", 10F);
            txtEditor.Margin = new Padding(0);
            txtEditor.MinimumSize = new Size(0, 80);
            txtEditor.TabIndex = 1;

            btnLexico.Size = new Size(150, 30);
            btnLexico.Text = "Análisis Léxico";
            btnLexico.UseVisualStyleBackColor = true;
            btnLexico.Click += btnLexico_Click;

            btnSintactico.Size = new Size(165, 30);
            btnSintactico.Text = "Análisis Sintáctico";
            btnSintactico.UseVisualStyleBackColor = true;
            btnSintactico.Click += btnSintactico_Click;

            btnSemantico.Size = new Size(175, 30);
            btnSemantico.Text = "Análisis Semántico";
            btnSemantico.UseVisualStyleBackColor = true;
            btnSemantico.Click += btnSemantico_Click;

            btnCodigoIntermedio.Size = new Size(190, 30);
            btnCodigoIntermedio.Text = "Código Intermedio (IR)";
            btnCodigoIntermedio.UseVisualStyleBackColor = true;
            btnCodigoIntermedio.Click += btnCodigoIntermedio_Click;

            btnOptimizar.Size = new Size(150, 30);
            btnOptimizar.Text = "Optimizar IR";
            btnOptimizar.UseVisualStyleBackColor = true;
            btnOptimizar.Click += btnOptimizar_Click;

            btnCodigoObjeto.Size = new Size(220, 30);
            btnCodigoObjeto.Text = "Generar Código Objeto (.asm)";
            btnCodigoObjeto.UseVisualStyleBackColor = true;
            btnCodigoObjeto.Click += btnCodigoObjeto_Click;

            lblTokens.AutoSize = true;
            lblTokens.Dock = DockStyle.Fill;
            lblTokens.Padding = new Padding(0, 4, 0, 0);
            lblTokens.Text = "Tokens";

            dgvTokens.Dock = DockStyle.Fill;
            dgvTokens.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvTokens.AllowUserToAddRows = false;
            dgvTokens.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvTokens.Margin = new Padding(0);
            dgvTokens.ReadOnly = true;
            dgvTokens.RowHeadersVisible = false;


            //dgvTokens.Columns.Add("Lexema", "Lexema");
            //dgvTokens.Columns.Add("Categoria", "Categoría");
            //dgvTokens.Columns.Add("Token", "Token");
            //dgvTokens.Columns.Add("Linea", "Línea");
            //dgvTokens.Columns.Add("Columna", "Columna");

            dgvTokens.Columns.Add("Lexema", "Lexema");
            dgvTokens.Columns.Add("CategoriaToken", "Categoría / Token");
            dgvTokens.Columns.Add("Linea", "Línea");
            dgvTokens.Columns.Add("Columna", "Columna");



            lblOutput.AutoSize = true;
            lblOutput.Dock = DockStyle.Fill;
            lblOutput.Padding = new Padding(0, 4, 0, 0);
            lblOutput.Text = "Salida";

            txtOutput.Dock = DockStyle.Fill;
            txtOutput.Margin = new Padding(0);
            txtOutput.Multiline = true;
            txtOutput.ScrollBars = ScrollBars.Both;
            txtOutput.ReadOnly = true;
            txtOutput.Font = new Font("Consolas", 9F);
            txtOutput.TabIndex = 6;

            flowLayoutPanelBotones.AutoScroll = true;
            flowLayoutPanelBotones.Dock = DockStyle.Fill;
            flowLayoutPanelBotones.FlowDirection = FlowDirection.LeftToRight;
            flowLayoutPanelBotones.Height = 50;
            flowLayoutPanelBotones.Margin = new Padding(0);
            flowLayoutPanelBotones.Padding = new Padding(3, 3, 3, 3);
            flowLayoutPanelBotones.WrapContents = false;
            flowLayoutPanelBotones.Controls.Add(btnLexico);
            flowLayoutPanelBotones.Controls.Add(btnSintactico);
            flowLayoutPanelBotones.Controls.Add(btnSemantico);
            flowLayoutPanelBotones.Controls.Add(btnCodigoIntermedio);
            flowLayoutPanelBotones.Controls.Add(btnOptimizar);
            flowLayoutPanelBotones.Controls.Add(btnCodigoObjeto);
            flowLayoutPanelBotones.Controls.Add(btnVerAST);
            flowLayoutPanelBotones.Controls.Add(btnGrafo);

            tablaPanelIzquierdo.Controls.Add(lblEditor, 0, 0);
            tablaPanelIzquierdo.Controls.Add(txtEditor, 0, 1);
            tablaPanelIzquierdo.Controls.Add(flowLayoutPanelBotones, 0, 2);
            tablaPanelIzquierdo.Controls.Add(lblTokens, 0, 3);
            tablaPanelIzquierdo.Controls.Add(dgvTokens, 0, 4);
            tablaPanelIzquierdo.Controls.Add(lblOutput, 0, 5);
            tablaPanelIzquierdo.Controls.Add(txtOutput, 0, 6);
            menuVistaGrafica.Text = "Vista Gráfica (Diagrama)";
            menuVistaGrafica.Click += menuVistaGrafica_Click;
            menuVistaTabla.Text = "Vista Tabla (Predecesores / Sucesores)";
            menuVistaTabla.Click += menuVistaTabla_Click;
            menuGrafo.Items.AddRange(new ToolStripItem[] { menuVistaGrafica, menuVistaTabla });

            btnVerAST.AutoSize = true;
            btnVerAST.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnVerAST.AutoSize = false;
            btnVerAST.Height = 32;
            btnVerAST.Margin = new Padding(3, 2, 3, 2);
            btnVerAST.Size = new Size(215, 32);
            btnVerAST.Text = "Ver Árbol de Sintaxis (AST)";
            btnVerAST.TextAlign = ContentAlignment.MiddleCenter;
            btnVerAST.UseVisualStyleBackColor = true;
            btnVerAST.Click += btnVerAST_Click;

            btnGrafo.AutoSize = true;
            btnGrafo.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnGrafo.AutoSize = false;
            btnGrafo.Height = 32;
            btnGrafo.Margin = new Padding(3, 2, 3, 2);
            btnGrafo.Size = new Size(190, 32);
            btnGrafo.Text = "Grafo de Control (CFG) ▾";
            btnGrafo.TextAlign = ContentAlignment.MiddleCenter;
            btnGrafo.UseVisualStyleBackColor = true;
            btnGrafo.ContextMenuStrip = menuGrafo;
            btnGrafo.Click += btnGrafo_Click;

            btnGuardarEjemplo.AutoSize = true;
            btnGuardarEjemplo.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnGuardarEjemplo.AutoSize = false;
            btnGuardarEjemplo.Height = 32;
            btnGuardarEjemplo.Margin = new Padding(3, 2, 3, 2);
            btnGuardarEjemplo.Size = new Size(150, 32);
            btnGuardarEjemplo.Text = "Guardar Ejemplo";
            btnGuardarEjemplo.TextAlign = ContentAlignment.MiddleCenter;
            btnGuardarEjemplo.UseVisualStyleBackColor = true;
            btnGuardarEjemplo.Click += btnGuardarEjemplo_Click;
            flowLayoutPanelBotones.Controls.Add(btnGuardarEjemplo);

            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1200, 700);
            Controls.Add(tablaPanelIzquierdo);
            MinimumSize = new Size(1000, 650);
            Text = "Analizador de lenguaje estructurado";
            ((System.ComponentModel.ISupportInitialize)dgvTokens).EndInit();
            ResumeLayout(false);
        }
    }
}

