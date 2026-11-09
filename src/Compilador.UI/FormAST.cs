namespace Compilador.UI;

public sealed class FormAST : Form
{
    private readonly TextBox txtBuscar = new();
    private readonly TreeView tvArbol = new();
    private readonly Button btnExpandir = new();
    private readonly Button btnContraer = new();
    private TreeNode? arbolOriginal;

    public FormAST()
    {
        Text = "Árbol de Sintaxis Abstracta (AST)";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(700, 450);
        Size = new Size(900, 650);

        var panelHerramientas = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(8),
            WrapContents = false
        };
        panelHerramientas.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "Buscar:",
            Padding = new Padding(0, 5, 4, 0)
        });
        txtBuscar.Width = 280;
        txtBuscar.PlaceholderText = "Texto del nodo...";
        txtBuscar.TextChanged += txtBuscar_TextChanged;
        panelHerramientas.Controls.Add(txtBuscar);

        btnExpandir.AutoSize = true;
        btnExpandir.Text = "Expandir todo";
        btnExpandir.Click += (_, _) => tvArbol.ExpandAll();
        panelHerramientas.Controls.Add(btnExpandir);

        btnContraer.AutoSize = true;
        btnContraer.Text = "Contraer todo";
        btnContraer.Click += (_, _) => tvArbol.CollapseAll();
        panelHerramientas.Controls.Add(btnContraer);

        tvArbol.Dock = DockStyle.Fill;
        tvArbol.HideSelection = false;
        tvArbol.ShowLines = true;
        tvArbol.ShowNodeToolTips = true;

        Controls.Add(tvArbol);
        Controls.Add(panelHerramientas);
    }

    public void MostrarArbol(TreeNode raiz)
    {
        arbolOriginal = (TreeNode)raiz.Clone();
        txtBuscar.Clear();
        ActualizarArbol();
    }

    private void txtBuscar_TextChanged(object? sender, EventArgs e) => ActualizarArbol();

    private void ActualizarArbol()
    {
        if (arbolOriginal is null) return;

        tvArbol.BeginUpdate();
        tvArbol.Nodes.Clear();
        var raiz = FiltrarNodo(arbolOriginal, txtBuscar.Text.Trim());
        if (raiz is not null)
        {
            tvArbol.Nodes.Add(raiz);
            raiz.ExpandAll();
        }
        tvArbol.EndUpdate();
    }

    private static TreeNode? FiltrarNodo(TreeNode nodo, string texto)
    {
        var coincide = string.IsNullOrWhiteSpace(texto) ||
            nodo.Text.Contains(texto, StringComparison.CurrentCultureIgnoreCase);
        var resultado = new TreeNode(nodo.Text) { ToolTipText = nodo.ToolTipText };
        foreach (TreeNode hijo in nodo.Nodes)
        {
            var filtrado = FiltrarNodo(hijo, texto);
            if (filtrado is not null) resultado.Nodes.Add(filtrado);
        }

        return coincide || resultado.Nodes.Count > 0 ? resultado : null;
    }
}
