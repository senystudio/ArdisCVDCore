using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ArdisCVDCore
{
    public partial class RecipeSelector : Form
    {
        public string fname = "";

        const string BrowseItem = "Open from folder...";
        const string ListTitle = "Choose a recipe";
        const string NoRecipes = "No recipes in the folder";
        bool showingComments;

        sealed class RecipeItem
        {
            public readonly string FullPath;

            public RecipeItem(string fullPath)
            {
                FullPath = fullPath;
            }

            public override string ToString()
            {
                return Path.GetFileName(FullPath);
            }
        }

        public RecipeSelector()
        {
            InitializeComponent();
            Theme.Apply(this);
            folderButton.Text = Theme.Glyph(folderButton, '', 20) ? "" : "...";
            new ToolTip().SetToolTip(folderButton, BrowseItem);
            label72.AutoSize = false;
            label72.AutoEllipsis = true;
        }

        private void RecipeSelector_Load(object sender, EventArgs e)
        {
            Directory.CreateDirectory(MainForm.RecipeFolder);
            string[] files = Directory.GetFiles(MainForm.RecipeFolder, "*.xml");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            foreach (string file in files)
                recipeList.Items.Add(new RecipeItem(file));
            ShowList();
        }

        private void recipeList_DrawItem(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index >= 0)
            {
                Rectangle r = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 4, e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, recipeList.Items[e.Index].ToString(), e.Font, r, e.ForeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                    | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
            e.DrawFocusRectangle();
        }

        void ShowList()
        {
            showingComments = false;
            fname = "";
            textBox1.Visible = false;
            backButton.Visible = false;
            recipeList.Visible = true;
            folderButton.Visible = true;
            label72.Width = folderButton.Left - 6 - label72.Left;
            label72.Text = recipeList.Items.Count > 0 ? ListTitle : NoRecipes;
            button1.Enabled = recipeList.SelectedItem != null;
            recipeList.Focus();
        }

        void ShowComments(string fullPath)
        {
            showingComments = true;
            fname = fullPath;
            label72.Width = textBox1.Right - label72.Left;
            label72.Text = "Comments to " + Path.GetFileName(fullPath);
            try
            {
                textBox1.Text = DataSerializer.DeserializatedRecipeComments(fullPath);
            }
            catch (Exception)
            {
                textBox1.Text = "";
            }
            textBox1.Select(0, 0);
            recipeList.Visible = false;
            folderButton.Visible = false;
            textBox1.Visible = true;
            backButton.Visible = true;
            button1.Enabled = true;
            button1.Focus();
        }

        void ShowSelectedComments()
        {
            RecipeItem item = recipeList.SelectedItem as RecipeItem;
            if (item != null)
                ShowComments(item.FullPath);
        }

        private void recipeList_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!showingComments)
                button1.Enabled = recipeList.SelectedItem != null;
        }

        private void recipeList_DoubleClick(object sender, EventArgs e)
        {
            ShowSelectedComments();
        }

        private void recipeList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
                return;
            e.Handled = true;
            ShowSelectedComments();
        }

        private void folderButton_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "xml files (*.xml)|*.xml",
                Title = "Open a recipe",
                InitialDirectory = MainForm.RecipeFolder
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    ShowComments(dialog.FileName);
            }
        }

        private void backButton_Click(object sender, EventArgs e)
        {
            ShowList();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (!showingComments)
            {
                ShowSelectedComments();
                return;
            }

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
