using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Region71App
{
    public class OrdersForm : Form
    {
        private DataGridView dataGridViewOrders;
        private Button btnDeleteOrder, btnBack;

        public OrdersForm()
        {
            Text = "ООО РЕГИОН 71 - Список заказов";
            Size = new Size(900, 500);
            StartPosition = FormStartPosition.CenterParent;

            dataGridViewOrders = new DataGridView
            {
                Dock = DockStyle.Top,
                Height = 380,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };

            var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 60 };

            btnDeleteOrder = new Button { Text = "Удалить заказ", Location = new Point(20, 12), Width = 150, Height = 35 };
            btnDeleteOrder.Click += BtnDeleteOrder_Click;

            btnBack = new Button { Text = "Назад", Location = new Point(190, 12), Width = 100, Height = 35 };
            btnBack.Click += (s, e) => Close();

            bottomPanel.Controls.AddRange(new Control[] { btnDeleteOrder, btnBack });
            Controls.Add(dataGridViewOrders);
            Controls.Add(bottomPanel);

            Load += OrdersForm_Load;
        }

        private void OrdersForm_Load(object sender, EventArgs e)
        {
            dataGridViewOrders.DataSource = DbHelper.GetAllOrders();
        }

        private void BtnDeleteOrder_Click(object sender, EventArgs e)
        {
            if (dataGridViewOrders.SelectedRows.Count == 0)
            {
                MessageBox.Show("Выберите заказ для удаления!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int orderId = Convert.ToInt32(dataGridViewOrders.SelectedRows[0].Cells["КодЗаказа"].Value);
            if (MessageBox.Show($"Удалить заказ №{orderId}? Остатки будут восстановлены.", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    DbHelper.DeleteOrder(orderId);
                    dataGridViewOrders.DataSource = DbHelper.GetAllOrders();
                    MessageBox.Show("Заказ удалён, остатки восстановлены.", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка удаления: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
