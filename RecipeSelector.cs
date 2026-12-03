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
        const string PromptText = "Choose a recipe";
        bool updating;
        RecipeItem lastItem;

        sealed class RecipeItem
        {
            public readonly string FullPath;
            readonly string display;

            public RecipeItem(string fullPath, bool inRecipeFolder)
            {
                FullPath = fullPath;
                display = inRecipeFolder ? Path.GetFileName(fullPath) : fullPath;
            }

            public override string ToString()
            {
                return display;
            }
        }

        public RecipeSelector()
        {
            InitializeComponent();
            Theme.Apply(this);
            folderButton.Text = Theme.Glyph(folderButton, '\uE838', 20) ? "" : "...";
            new ToolTip().SetToolTip(folderButton, BrowseItem);
        }

        private void RecipeSelector_Load(object sender, EventArgs e)
        {
            updComboBox();
            int size = comboBox1.Height;
            folderButton.SetBounds(textBox1.Right - size, comboBox1.Top, size, size);
            comboBox1.Width = folderButton.Left - 6 - comboBox1.Left;
        }

        private void comboBox1_DrawItem(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            string text = e.Index >= 0 ? comboBox1.Items[e.Index].ToString() : PromptText;
            Rectangle r = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 4, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, text, e.Font, r, e.ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPrefix);
            e.DrawFocusRectangle();
        }

        void updComboBox()
        {
            Directory.CreateDirectory(RecipeEditor.RecipeFolder);
            foreach (string filename in Directory.GetFiles(RecipeEditor.RecipeFolder, "*.xml"))
                comboBox1.Items.Add(new RecipeItem(filename, true));
            comboBox1.Items.Add(BrowseItem);
        }

        private void folderButton_Click(object sender, EventArgs e)
        {
            BrowseForRecipe();
        }

        private void button1_Click(object sender, EventArgs e)
        {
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

        private void comboBox1_SelectedValueChanged(object sender, EventArgs e)
        {
            if (updating || comboBox1.SelectedItem == null)
                return;

            if (BrowseItem.Equals(comboBox1.SelectedItem))
            {
                BeginInvoke((Action)BrowseForRecipe);
                return;
            }

            RecipeItem item = comboBox1.SelectedItem as RecipeItem;
            if (item != null)
                ShowRecipe(item);
        }

        void ShowRecipe(RecipeItem item)
        {
            lastItem = item;
            fname = item.FullPath;
            try
            {
                textBox1.Text = DataSerializer.DeserializatedRecipeComments(item.FullPath);
            }
            catch (Exception)
            {
                textBox1.Text = "";
            }
        }

        void BrowseForRecipe()
        {
            string picked = null;
            Directory.CreateDirectory(RecipeEditor.RecipeFolder);
            using (OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = "xml files (*.xml)|*.xml",
                Title = "Open a recipe",
                InitialDirectory = lastItem != null
                    ? Path.GetDirectoryName(lastItem.FullPath)
                    : RecipeEditor.RecipeFolder
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    picked = dialog.FileName;
            }

            RecipeItem item = null;
            updating = true;
            try
            {
                if (picked == null)
                {
                    if (lastItem != null)
                        comboBox1.SelectedItem = lastItem;
                    else
                        comboBox1.SelectedIndex = -1;
                    return;
                }

                foreach (object o in comboBox1.Items)
                {
                    RecipeItem existing = o as RecipeItem;
                    if (existing != null && string.Equals(Path.GetFullPath(existing.FullPath),
                            Path.GetFullPath(picked), StringComparison.OrdinalIgnoreCase))
                    {
                        item = existing;
                        break;
                    }
                }
                if (item == null)
                {
                    item = new RecipeItem(picked, false);
                    comboBox1.Items.Insert(comboBox1.Items.Count - 1, item);
                }
                comboBox1.SelectedItem = item;
            }
            finally
            {
                updating = false;
            }
            ShowRecipe(item);
        }
    }
}
