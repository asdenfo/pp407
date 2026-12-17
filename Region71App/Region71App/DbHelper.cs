using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;

namespace Region71App
{
    public static class DbHelper
    {
        private static readonly string ConnectionString =
            @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=Region71DB;Integrated Security=True;TrustServerCertificate=True;";

        public class UserInfo
        {
            public int UserId { get; set; }
            public string Login { get; set; }
            public string Role { get; set; }
            public string FullName { get; set; }
        }
        public static string FindImagePath(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return null;

            string fileName = Path.GetFileName(relativePath.Replace('/', Path.DirectorySeparatorChar));
            string relNormalized = relativePath.Replace('/', Path.DirectorySeparatorChar).TrimStart('\\');

            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            for (int i = 0; i < 7 && dir != null; i++)
            {
                string[] candidates =
                {
            Path.Combine(dir.FullName, relNormalized),      
            Path.Combine(dir.FullName, "Images", fileName),  
            Path.Combine(dir.FullName, fileName)        
        };

                foreach (var path in candidates)
                {
                    if (File.Exists(path))
                        return path;
                }
                dir = dir.Parent;
            }
            return null;
        }

        // 1. Авторизация по логину (без пароля)
        public static UserInfo Login(string login)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT u.КодПользователя, u.Логин, r.НаименованиеРоли,
                           u.Фамилия + ' ' + u.Имя AS ФИО
                    FROM Пользователи u
                    INNER JOIN Роли r ON r.КодРоли = u.КодРоли
                    WHERE u.Логин = @login";

                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@login", login.Trim());
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new UserInfo
                            {
                                UserId = reader.GetInt32(0),
                                Login = reader.GetString(1),
                                Role = reader.GetString(2),
                                FullName = reader.GetString(3)
                            };
                        }
                    }
                }
            }
            return null;
        }

        // 2. Получение каталога товаров с суммарным остатком и категорией
        public static DataTable GetProducts()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT 
                        t.КодТовара,
                        t.НаименованиеТовара,
                        t.Производитель,
                        k.НазваниеКатегории AS Категория,
                        t.Описание,
                        t.Состав,
                        t.ПутьКИзображению,
                        t.Цена,
                        ISNULL(SUM(tp.Количество), 0) AS Остаток
                    FROM Товары t
                    INNER JOIN Категории k ON k.КодКатегории = t.КодКатегории
                    LEFT JOIN ТоварныеПозиции tp ON tp.КодТовара = t.КодТовара
                    GROUP BY t.КодТовара, t.НаименованиеТовара, t.Производитель,
                             k.НазваниеКатегории, t.Описание, t.Состав, t.ПутьКИзображению, t.Цена
                    ORDER BY t.КодТовара";

                using (var da = new SqlDataAdapter(sql, conn))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        // 3. Получение категорий для фильтра
        public static DataTable GetCategories()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = "SELECT КодКатегории, НазваниеКатегории FROM Категории ORDER BY НазваниеКатегории";
                using (var da = new SqlDataAdapter(sql, conn))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        // 4. Получение размеров (товарных позиций) для конкретного товара
        public static DataTable GetProductSizes(int productId)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT tp.КодПозиции, r.ЗначениеРазмера, tp.Количество
                    FROM ТоварныеПозиции tp
                    INNER JOIN Размеры r ON r.КодРазмера = tp.КодРазмера
                    WHERE tp.КодТовара = @id
                    ORDER BY r.КодРазмера";

                using (var da = new SqlDataAdapter(sql, conn))
                {
                    da.SelectCommand.Parameters.AddWithValue("@id", productId);
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        // 5. Получение списка клиентов
        public static DataTable GetAllCustomers()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = @"
                    SELECT КодКлиента,
                           Фамилия + ' ' + Имя + ISNULL(' ' + Отчество, '') AS ФИО
                    FROM Клиенты
                    ORDER BY Фамилия";
                using (var da = new SqlDataAdapter(sql, conn))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        // 6. Создание заказа в транзакции с уменьшением остатка
        public static int CreateOrder(int userId, int customerId, int productItemId, int quantity, decimal price)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        // Проверка остатка
                        int stock;
                        using (var checkCmd = new SqlCommand(
                            "SELECT Количество FROM ТоварныеПозиции WHERE КодПозиции = @id", conn, tran))
                        {
                            checkCmd.Parameters.AddWithValue("@id", productItemId);
                            stock = Convert.ToInt32(checkCmd.ExecuteScalar());
                        }

                        if (stock < quantity)
                            throw new InvalidOperationException("Недостаточно товара на складе!");

                        // Генерируем номер заказа
                        string orderNumber = "ORD-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");

                        // 1. Вставка в Заказы с OUTPUT INSERTED.КодЗаказа
                        int orderId;
                        string insertOrderSql = @"
                            INSERT INTO Заказы (НомерЗаказа, ДатаЗаказа, КодКлиента, КодПользователя)
                            OUTPUT INSERTED.КодЗаказа
                            VALUES (@num, GETDATE(), @cust, @user)";

                        using (var cmd = new SqlCommand(insertOrderSql, conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@num", orderNumber);
                            cmd.Parameters.AddWithValue("@cust", customerId);
                            cmd.Parameters.AddWithValue("@user", userId);
                            orderId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // 2. Вставка в СоставЗаказа
                        string insertItemSql = @"
                            INSERT INTO СоставЗаказа (КодЗаказа, КодПозиции, Количество, ЦенаЗаЕдиницу)
                            VALUES (@order, @item, @qty, @price)";
                        using (var cmd = new SqlCommand(insertItemSql, conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@order", orderId);
                            cmd.Parameters.AddWithValue("@item", productItemId);
                            cmd.Parameters.AddWithValue("@qty", quantity);
                            cmd.Parameters.AddWithValue("@price", price);
                            cmd.ExecuteNonQuery();
                        }

                        // 3. Уменьшение остатка
                        string updateStockSql = @"
                            UPDATE ТоварныеПозиции
                            SET Количество = Количество - @qty
                            WHERE КодПозиции = @item";
                        using (var cmd = new SqlCommand(updateStockSql, conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@qty", quantity);
                            cmd.Parameters.AddWithValue("@item", productItemId);
                            cmd.ExecuteNonQuery();
                        }

                        tran.Commit();
                        return orderId;
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }
            }
        }

        // 7. Получение состава последнего заказа (для корзины)
        public static DataTable GetLastOrderDetails(out int lastOrderId)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                lastOrderId = 0;
                using (var cmd = new SqlCommand("SELECT TOP 1 КодЗаказа FROM Заказы ORDER BY КодЗаказа DESC", conn))
                {
                    object res = cmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value)
                        lastOrderId = Convert.ToInt32(res);
                }

                string sql = @"
                    SELECT 
                        sz.КодСтрокиЗаказа,
                        sz.КодПозиции,
                        t.НаименованиеТовара,
                        r.ЗначениеРазмера,
                        sz.Количество,
                        sz.ЦенаЗаЕдиницу,
                        (sz.Количество * sz.ЦенаЗаЕдиницу) AS Сумма
                    FROM СоставЗаказа sz
                    INNER JOIN ТоварныеПозиции tp ON tp.КодПозиции = sz.КодПозиции
                    INNER JOIN Товары t ON t.КодТовара = tp.КодТовара
                    INNER JOIN Размеры r ON r.КодРазмера = tp.КодРазмера
                    WHERE sz.КодЗаказа = @orderId";

                using (var da = new SqlDataAdapter(sql, conn))
                {
                    da.SelectCommand.Parameters.AddWithValue("@orderId", lastOrderId);
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        // 8. Список всех заказов с расчётом скидки 5% свыше 50 000 руб.
        public static DataTable GetAllOrders()
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                string sql = @"
                    WITH Суммы AS (
                        SELECT 
                            o.КодЗаказа,
                            o.НомерЗаказа,
                            o.ДатаЗаказа,
                            c.Фамилия + ' ' + c.Имя + ISNULL(' ' + c.Отчество, '') AS ФИОКлиента,
                            u.Логин AS Пользователь,
                            ISNULL(SUM(oi.Количество * oi.ЦенаЗаЕдиницу), 0) AS СуммаБезСкидки
                        FROM Заказы o
                        INNER JOIN Клиенты c ON c.КодКлиента = o.КодКлиента
                        INNER JOIN Пользователи u ON u.КодПользователя = o.КодПользователя
                        LEFT JOIN СоставЗаказа oi ON oi.КодЗаказа = o.КодЗаказа
                        GROUP BY o.КодЗаказа, o.НомерЗаказа, o.ДатаЗаказа, c.Фамилия, c.Имя, c.Отчество, u.Логин
                    )
                    SELECT 
                        КодЗаказа,
                        НомерЗаказа,
                        ДатаЗаказа,
                        ФИОКлиента,
                        Пользователь,
                        СуммаБезСкидки,
                        CASE 
                            WHEN СуммаБезСкидки > 50000 
                            THEN CAST(ROUND(СуммаБезСкидки * (1 - 5.0 / 100), 2) AS decimal(18,2))
                            ELSE СуммаБезСкидки
                        END AS ИтогоПоЗаказу
                    FROM Суммы
                    ORDER BY ДатаЗаказа DESC, КодЗаказа DESC";

                using (var da = new SqlDataAdapter(sql, conn))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        // 9. Удаление заказа с восстановлением остатков (для менеджера/администратора)
        public static void DeleteOrder(int orderId)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        // Восстанавливаем остатки по каждой позиции
                        string restoreSql = @"
                            UPDATE tp
                            SET tp.Количество = tp.Количество + sz.Количество
                            FROM ТоварныеПозиции tp
                            INNER JOIN СоставЗаказа sz ON sz.КодПозиции = tp.КодПозиции
                            WHERE sz.КодЗаказа = @orderId";
                        using (var cmd = new SqlCommand(restoreSql, conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@orderId", orderId);
                            cmd.ExecuteNonQuery();
                        }

                        // Удаляем заказ (СоставЗаказа удалится каскадно)
                        using (var cmd = new SqlCommand("DELETE FROM Заказы WHERE КодЗаказа = @orderId", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@orderId", orderId);
                            cmd.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }
            }
        }

        // 10. Изменение количества в строке заказа (с пересчётом остатка)
        public static void UpdateOrderItemQuantity(int orderItemId, int newQty)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        int oldQty, productItemId;
                        using (var cmd = new SqlCommand(
                            "SELECT Количество, КодПозиции FROM СоставЗаказа WHERE КодСтрокиЗаказа = @id", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@id", orderItemId);
                            using (var r = cmd.ExecuteReader())
                            {
                                r.Read();
                                oldQty = r.GetInt32(0);
                                productItemId = r.GetInt32(1);
                            }
                        }

                        int diff = newQty - oldQty; // если newQty > oldQty, остаток уменьшается на diff

                        using (var cmd = new SqlCommand(
                            "UPDATE ТоварныеПозиции SET Количество = Количество - @diff WHERE КодПозиции = @pid", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@diff", diff);
                            cmd.Parameters.AddWithValue("@pid", productItemId);
                            cmd.ExecuteNonQuery();
                        }

                        using (var cmd = new SqlCommand(
                            "UPDATE СоставЗаказа SET Количество = @qty WHERE КодСтрокиЗаказа = @id", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@qty", newQty);
                            cmd.Parameters.AddWithValue("@id", orderItemId);
                            cmd.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }
            }
        }

        // 11. Удаление строки из заказа (с восстановлением остатка)
        public static void DeleteOrderItem(int orderItemId)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    try
                    {
                        int qty, productItemId;
                        using (var cmd = new SqlCommand(
                            "SELECT Количество, КодПозиции FROM СоставЗаказа WHERE КодСтрокиЗаказа = @id", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@id", orderItemId);
                            using (var r = cmd.ExecuteReader())
                            {
                                r.Read();
                                qty = r.GetInt32(0);
                                productItemId = r.GetInt32(1);
                            }
                        }

                        using (var cmd = new SqlCommand(
                            "UPDATE ТоварныеПозиции SET Количество = Количество + @qty WHERE КодПозиции = @pid", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@qty", qty);
                            cmd.Parameters.AddWithValue("@pid", productItemId);
                            cmd.ExecuteNonQuery();
                        }

                        using (var cmd = new SqlCommand(
                            "DELETE FROM СоставЗаказа WHERE КодСтрокиЗаказа = @id", conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@id", orderItemId);
                            cmd.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                    catch
                    {
                        tran.Rollback();
                        throw;
                    }
                }
            }
        }

        // 12. Обновление клиента у заказа
        public static void UpdateOrderCustomer(int orderId, int customerId)
        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = new SqlCommand("UPDATE Заказы SET КодКлиента = @c WHERE КодЗаказа = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@c", customerId);
                    cmd.Parameters.AddWithValue("@id", orderId);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
