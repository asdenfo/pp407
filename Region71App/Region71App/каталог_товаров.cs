using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Linq;

namespace Region71App
{
    public class каталог_товаров : Form
    {
        public string CurrentUserRole { get; set; } = "Гость";
        public int CurrentUserId { get; set; } = 0;
        public string CurrentUserName { get; set; } = "Гость";

        private FlowLayoutPanel flowLayoutPanel1;
        private TextBox txtSearch;
        private ComboBox cmbSort;
        private ComboBox cmbCategory;
        private Button btnOrders;
        private Button btnCart;
        private Button btnLogout;
        private Label lblUser;

        private DataTable dtProducts;
        private string dbCategoryCol = "Категория";

        public каталог_товаров()
        {
            Text = "ООО РЕГИОН 71 - Каталог товаров";
            Size = new Size(1050, 700);
            StartPosition = FormStartPosition.CenterScreen;

            var topPanel = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Color.FromArgb(240, 240, 240) };

            lblUser = new Label { Location = new Point(10, 10), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };

            txtSearch = new TextBox { Location = new Point(10, 35), Width = 200 };
            txtSearch.TextChanged += (s, e) => LoadData();

            cmbCategory = new ComboBox { Location = new Point(220, 35), Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbCategory.SelectedIndexChanged += (s, e) => LoadData();

            cmbSort = new ComboBox { Location = new Point(390, 35), Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbSort.Items.AddRange(new object[] { "По умолчанию", "Цена по возрастанию", "Цена по убыванию" });
            cmbSort.SelectedIndex = 0;
            cmbSort.SelectedIndexChanged += (s, e) => LoadData();

            btnOrders = new Button { Text = "Список заказов", Location = new Point(580, 30), Width = 120, Height = 30 };
            btnOrders.Click += BtnOrders_Click;

            btnCart = new Button { Text = "Корзина", Location = new Point(710, 30), Width = 100, Height = 30 };
            btnCart.Click += BtnCart_Click;

            btnLogout = new Button { Text = "Выйти", Location = new Point(820, 30), Width = 90, Height = 30 };
            btnLogout.Click += BtnLogout_Click;

            topPanel.Controls.AddRange(new Control[] { lblUser, txtSearch, cmbCategory, cmbSort, btnOrders, btnCart, btnLogout });

            flowLayoutPanel1 = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(10),
                BackColor = Color.WhiteSmoke
            };

            Controls.Add(flowLayoutPanel1);
            Controls.Add(topPanel);

            Load += Каталог_товаров_Load;
        }

        private void Каталог_товаров_Load(object sender, EventArgs e)
        {
            lblUser.Text = $"Пользователь: {CurrentUserName} ({CurrentUserRole})";

            // Ограничения для роли «Гость»
            bool isGuest = CurrentUserRole == "Гость";
            txtSearch.Enabled = !isGuest;
            cmbCategory.Enabled = !isGuest;
            cmbSort.Enabled = !isGuest;
            btnOrders.Visible = !isGuest && (CurrentUserRole == "Менеджер" || CurrentUserRole == "Администратор");
            btnCart.Visible = !isGuest;

            // Загрузка категорий
            cmbCategory.Items.Clear();
            cmbCategory.Items.Add("Все категории");
            DataTable dtCats = DbHelper.GetCategories();
            foreach (DataRow row in dtCats.Rows)
                cmbCategory.Items.Add(row["НазваниеКатегории"].ToString());
            cmbCategory.SelectedIndex = 0;

            dtProducts = DbHelper.GetProducts();
            LoadData();
        }

        private void LoadData()
        {
            flowLayoutPanel1.Controls.Clear();
            if (dtProducts == null) return;

            DataView dv = dtProducts.DefaultView;
            string searchText = txtSearch.Text.Trim().ToLower();
            string category = cmbCategory.SelectedItem?.ToString() ?? "Все категории";
            int sortType = cmbSort.SelectedIndex;

            string filter = "";
            if (!string.IsNullOrEmpty(searchText))
            {
                filter += $"НаименованиеТовара LIKE '%{searchText.Replace("'", "''")}%' OR Описание LIKE '%{searchText.Replace("'", "''")}%'";
            }

            if (category != "Все категории" && !string.IsNullOrEmpty(category))
            {
                if (filter != "") filter += " AND ";
                filter += $"Категория = '{category.Replace("'", "''")}'";
            }

            dv.RowFilter = filter;

            if (sortType == 1) dv.Sort = "Цена ASC";
            else if (sortType == 2) dv.Sort = "Цена DESC";
            else dv.Sort = "КодТовара ASC";

            foreach (DataRowView rowView in dv)
            {
                DataRow row = rowView.Row;
                flowLayoutPanel1.Controls.Add(CreateProductCard(row));
            }
        }

        private Panel CreateProductCard(DataRow row)
        {
            int productId = Convert.ToInt32(row["КодТовара"]);
            string name = row["НаименованиеТовара"].ToString();
            decimal price = Convert.ToDecimal(row["Цена"]);
            string category = row["Категория"].ToString();
            string imagePath = row["ПутьКИзображению"]?.ToString();
            int stock = Convert.ToInt32(row["Остаток"]);

            var card = new Panel
            {
                Width = 210,
                Height = 310,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(8),
                BackColor = Color.White
            };

            // Подсветка при остатке <= 3 (требование п.7)
            if (stock <= 3)
                card.BackColor = Color.FromArgb(255, 128, 128);

            var pic = new PictureBox
            {
                Width = 190,
                Height = 140,
                Location = new Point(8, 8),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = LoadProductImage(imagePath)
            };

            var lblName = new Label
            {
                Text = name,
                Location = new Point(8, 155),
                Width = 190,
                Height = 40,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            string stockText = stock > 5 ? "много" : "мало";
            var lblInfo = new Label
            {
                Text = $"{category}\nЦена: {price:N2} руб.\nОстаток: {stock} ({stockText})",
                Location = new Point(8, 200),
                Width = 190,
                Height = 60
            };

            var btnDetails = new Button
            {
                Text = "Подробнее",
                Location = new Point(8, 270),
                Width = 190,
                Height = 30
            };
            btnDetails.Click += (s, e) =>
            {
                var pf = new ProductForm(productId, CurrentUserRole, CurrentUserId);
                pf.ShowDialog();
                // Обновляем каталог после просмотра/заказа
                dtProducts = DbHelper.GetProducts();
                LoadData();
            };

            card.Controls.AddRange(new Control[] { pic, lblName, lblInfo, btnDetails });
            return card;
        }

        private Image LoadProductImage(string relativePath)
        {
            string fullPath = DbHelper.FindImagePath(relativePath);
            if (fullPath != null)
            {
                using (var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read))
                    return Image.FromStream(fs);
            }

            // Заглушка, если картинки нет
            var bmp = new Bitmap(190, 140);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.LightGray);
                g.DrawString("Нет фото", new Font("Segoe UI", 10), Brushes.DarkGray, new PointF(55, 60));
            }
            return bmp;
        }

        private void BtnOrders_Click(object sender, EventArgs e)
        {
            var of = new OrdersForm();
            of.ShowDialog();
        }

        private void BtnCart_Click(object sender, EventArgs e)
        {
            var cf = new CartForm();
            cf.ShowDialog();
            dtProducts = DbHelper.GetProducts();
            LoadData();
        }

        private void BtnLogout_Click(object sender, EventArgs e)
        {
            // Возвращаемся к уже открытой форме входа или создаём новую
            var loginForm = Application.OpenForms.OfType<LoginForm>().FirstOrDefault();
            if (loginForm != null)
            {
                loginForm.Show();
            }
            else
            {
                new LoginForm().Show();
            }
            this.Close();
        }
    }
}