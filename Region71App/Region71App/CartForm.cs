using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Region71App
{
    public class CartForm : Form
    {
        private DataGridView gridCart;
        private NumericUpDown nudQty;
        private Button btnQty, btnDelete, btnConfirm, btnCancel, btnBack;
        private ComboBox cmbClient;
        private Label lblTotal;

        private int currentOrderId;

        public CartForm()
        {
            Text = "ООО РЕГИОН 71 - Корзина";
            Size = new Size(800, 500);
            StartPosition = FormStartPosition.CenterParent;

            gridCart = new DataGridView
            {
                Location = new Point(15, 15),
                Size = new Size(750, 250),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };

            var lblQty = new Label { Text = "Количество:", Location = new Point(15, 280), AutoSize = true };
            nudQty = new NumericUpDown { Location = new Point(100, 276), Width = 80, Minimum = 1, Value = 1 };

            btnQty = new Button { Text = "Изменить", Location = new Point(190, 275), Width = 90, Height = 28 };
            btnQty.Click += BtnQty_Click;

            btnDelete = new Button { Text = "Удалить позицию", Location = new Point(290, 275), Width = 130, Height = 28 };
            btnDelete.Click += BtnDelete_Click;

            var lblClient = new Label { Text = "Клиент:", Location = new Point(15, 320), AutoSize = true };
            cmbClient = new ComboBox { Location = new Point(100, 316), Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbClient.SelectedIndexChanged += CmbClient_SelectedIndexChanged;

            lblTotal = new Label { Location = new Point(15, 360), AutoSize = true, Font = new Font("Segoe UI", 11, FontStyle.Bold) };

            btnConfirm = new Button { Text = "Подтвердить", Location = new Point(15, 400), Width = 130, Height = 35 };
            btnConfirm.Click += BtnConfirm_Click;

            btnCancel = new Button { Text = "Отказаться", Location = new Point(160, 400), Width = 130, Height = 35 };
            btnCancel.Click += (s, e) => Close();

            btnBack = new Button { Text = "Назад", Location = new Point(680, 400), Width = 90, Height = 35 };
            btnBack.Click += (s, e) => Close();

            Controls.AddRange(new Control[]
            {
                gridCart, lblQty, nudQty, btnQty, btnDelete, lblClient, cmbClient,
                lblTotal, btnConfirm, btnCancel, btnBack
            });

            Load += CartForm_Load;
        }

        private void CartForm_Load(object sender, EventArgs e)
        {
            LoadClients();
            LoadCart();
        }

        private void LoadClients()
        {
            DataTable dtClients = DbHelper.GetAllCustomers();
            cmbClient.Items.Clear();
            foreach (DataRow r in dtClients.Rows)
            {
                cmbClient.Items.Add(new ClientItem
                {
                    Text = r["ФИО"].ToString(),
                    Id = Convert.ToInt32(r["КодКлиента"])
                });
            }
            if (cmbClient.Items.Count > 0) cmbClient.SelectedIndex = 0;
        }

        private void LoadCart()
        {
            DataTable dt = DbHelper.GetLastOrderDetails(out currentOrderId);
            gridCart.DataSource = dt;

            if (gridCart.Columns.Contains("Сумма"))
                gridCart.Columns["Сумма"].DefaultCellStyle.Format = "N2";

            decimal sum = 0;
            foreach (DataRow r in dt.Rows)
                sum += Convert.ToDecimal(r["Сумма"]);

            decimal total = sum > 50000 ? Math.Round(sum * 0.95m, 2) : sum;
            lblTotal.Text = $"Сумма без скидки: {sum:N2} руб. | Итого к оплате (со скидкой 5% при >50000): {total:N2} руб.";
        }

        private void CmbClient_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (currentOrderId > 0 && cmbClient.SelectedItem is ClientItem ci)
                DbHelper.UpdateOrderCustomer(currentOrderId, ci.Id);
        }

        private void BtnQty_Click(object sender, EventArgs e)
        {
            if (gridCart.SelectedRows.Count == 0) return;
            int orderItemId = Convert.ToInt32(gridCart.SelectedRows[0].Cells["КодСтрокиЗаказа"].Value);
            int newQty = (int)nudQty.Value;
            try
            {
                DbHelper.UpdateOrderItemQuantity(orderItemId, newQty);
                LoadCart();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка изменения количества: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (gridCart.SelectedRows.Count == 0) return;
            int orderItemId = Convert.ToInt32(gridCart.SelectedRows[0].Cells["КодСтрокиЗаказа"].Value);
            try
            {
                DbHelper.DeleteOrderItem(orderItemId);
                LoadCart();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления позиции: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnConfirm_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Заказ подтверждён!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }

        private class ClientItem
        {
            public string Text { get; set; }
            public int Id { get; set; }
            public override string ToString() => Text;
        }
    }
}
