using System;
using System.Drawing;
using System.Windows.Forms;

namespace Region71App
{
    public class LoginForm : Form
    {
        private TextBox txtLogin;
        private Button btnLogin;
        private Button btnGuest;

        public LoginForm()
        {
            Text = "ООО РЕГИОН 71 - Вход";
            Size = new Size(340, 220);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var lbl = new Label { Text = "Логин:", Location = new Point(20, 25), AutoSize = true };
            txtLogin = new TextBox { Location = new Point(20, 50), Width = 280 };

            btnLogin = new Button { Text = "Войти", Location = new Point(20, 100), Width = 120, Height = 35 };
            btnLogin.Click += BtnLogin_Click;

            btnGuest = new Button { Text = "Без входа", Location = new Point(180, 100), Width = 120, Height = 35 };
            btnGuest.Click += BtnGuest_Click;

            Controls.AddRange(new Control[] { lbl, txtLogin, btnLogin, btnGuest });
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            string login = txtLogin.Text.Trim();
            if (string.IsNullOrEmpty(login))
            {
                MessageBox.Show("Введите логин!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var user = DbHelper.Login(login);
            if (user == null)
            {
                MessageBox.Show("Пользователь с таким логином не найден!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            OpenCatalog(user.Role, user.UserId, user.FullName);
        }

        private void BtnGuest_Click(object sender, EventArgs e)
        {
            OpenCatalog("Гость", 0, "Гость");
        }

        private void OpenCatalog(string role, int userId, string fullName)
        {
            var catalog = new каталог_товаров();
            catalog.CurrentUserRole = role;
            catalog.CurrentUserId = userId;
            catalog.CurrentUserName = fullName;
            catalog.Show();
            Hide();
        }
    }
}
