using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Region71App
{
    public class ProductForm : Form
    {
        private int productId;
        private string userRole;
        private int userId;

        private PictureBox picImage;
        private Label lblName, lblManufacturer, lblCategory, lblPrice, lblDescription;
        private ComboBox cmbSize;
        private NumericUpDown nudQty;
        private Button btnAdd, btnBack;

        private DataTable dtSizes;

        public ProductForm(int productId, string userRole, int userId)
        {
            this.productId = productId;
            this.userRole = userRole;
            this.userId = userId;

            Text = "ООО РЕГИОН 71 - Карточка товара";
            Size = new Size(750, 500);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            picImage = new PictureBox
            {
                Location = new Point(20, 20),
                Size = new Size(280, 220),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom
            };

            lblName = new Label { Location = new Point(320, 20), Width = 380, Height = 30, Font = new Font("Segoe UI", 12, FontStyle.Bold) };
            lblManufacturer = new Label { Location = new Point(320, 55), Width = 380, AutoSize = false, Height = 22 };
            lblCategory = new Label { Location = new Point(320, 80), Width = 380, Height = 22 };
            lblPrice = new Label { Location = new Point(320, 105), Width = 380, Height = 22, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Color.DarkBlue };
            lblDescription = new Label { Location = new Point(320, 135), Width = 380, Height = 100 };

            var lblSizeTitle = new Label { Text = "Доступные размеры:", Location = new Point(20, 270), AutoSize = true };
            cmbSize = new ComboBox { Location = new Point(160, 266), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };

            var lblQtyTitle = new Label { Text = "Кол-во:", Location = new Point(360, 270), AutoSize = true };
            nudQty = new NumericUpDown { Location = new Point(420, 266), Width = 80, Minimum = 1, Maximum = 1000, Value = 1 };

            btnAdd = new Button { Text = "В заказ", Location = new Point(20, 320), Width = 130, Height = 35 };
            btnAdd.Click += BtnAdd_Click;

            btnBack = new Button { Text = "Назад", Location = new Point(170, 320), Width = 130, Height = 35 };
            btnBack.Click += (s, e) => Close();

            Controls.AddRange(new Control[]
            {
                picImage, lblName, lblManufacturer, lblCategory, lblPrice, lblDescription,
                lblSizeTitle, cmbSize, lblQtyTitle, nudQty, btnAdd, btnBack
            });

            Load += ProductForm_Load;
        }

        private void ProductForm_Load(object sender, EventArgs e)
        {
            // Если гость — кнопка «В заказ» неактивна
            if (userRole == "Гость")
                btnAdd.Enabled = false;

            // Загружаем данные о товаре из каталога
            DataTable dt = DbHelper.GetProducts();
            foreach (DataRow row in dt.Rows)
            {
                if (Convert.ToInt32(row["КодТовара"]) == productId)
                {
                    lblName.Text = row["НаименованиеТовара"].ToString();
                    lblManufacturer.Text = "Производитель: " + row["Производитель"];
                    lblCategory.Text = "Категория: " + row["Категория"];
                    lblPrice.Text = "Цена: " + Convert.ToDecimal(row["Цена"]).ToString("N2") + " руб.";
                    lblDescription.Text = "Описание: " + row["Описание"] + "\nСостав: " + row["Состав"];

                    string imagePath = row["ПутьКИзображению"]?.ToString();
                    string fullPath = DbHelper.FindImagePath(imagePath);
                    if (fullPath != null)
                    {
                        using (var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read))
                            picImage.Image = Image.FromStream(fs);
                    }
                }
            }

            // Загружаем размеры (товарные позиции)
            dtSizes = DbHelper.GetProductSizes(productId);
            cmbSize.Items.Clear();
            foreach (DataRow r in dtSizes.Rows)
            {
                cmbSize.Items.Add(new ComboItem
                {
                    Text = r["ЗначениеРазмера"].ToString() + $" (остаток: {r["Количество"]})",
                    Value = Convert.ToInt32(r["КодПозиции"]),
                    Stock = Convert.ToInt32(r["Количество"])
                });
            }
            if (cmbSize.Items.Count > 0)
                cmbSize.SelectedIndex = 0;

            cmbSize.SelectedIndexChanged += (s, ev) =>
            {
                if (cmbSize.SelectedItem is ComboItem ci)
                    nudQty.Maximum = Math.Max(1, ci.Stock);
            };
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (cmbSize.SelectedItem == null)
            {
                MessageBox.Show("Выберите размер!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var ci = (ComboItem)cmbSize.SelectedItem;
            int qty = (int)nudQty.Value;
            if (qty <= 0 || qty > ci.Stock)
            {
                MessageBox.Show("Недостаточно товара на складе!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Получаем цену товара
            decimal price = 0;
            DataTable dt = DbHelper.GetProducts();
            foreach (DataRow row in dt.Rows)
            {
                if (Convert.ToInt32(row["КодТовара"]) == productId)
                {
                    price = Convert.ToDecimal(row["Цена"]);
                    break;
                }
            }

            // Берём первого клиента по умолчанию (или можно из корзины потом поменять)
            DataTable clients = DbHelper.GetAllCustomers();
            int clientId = clients.Rows.Count > 0 ? Convert.ToInt32(clients.Rows[0]["КодКлиента"]) : 1;

            try
            {
                DbHelper.CreateOrder(userId, clientId, ci.Value, qty, price);
                MessageBox.Show("Товар добавлен в заказ (корзину)!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при добавлении: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private class ComboItem
        {
            public string Text { get; set; }
            public int Value { get; set; }
            public int Stock { get; set; }
            public override string ToString() => Text;
        }
    }
}
