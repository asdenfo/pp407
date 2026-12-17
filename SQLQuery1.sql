USE master;
GO

IF DB_ID(N'Region71DB') IS NOT NULL
BEGIN
    ALTER DATABASE Region71DB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE Region71DB;
END
GO

CREATE DATABASE Region71DB COLLATE Cyrillic_General_CI_AS;
GO

USE Region71DB;
GO

CREATE TABLE Роли (
    КодРоли          int IDENTITY(1,1) NOT NULL,
    НаименованиеРоли nvarchar(50)      NOT NULL,
    CONSTRAINT PK_Роли PRIMARY KEY (КодРоли),
    CONSTRAINT UQ_Роли_НаименованиеРоли UNIQUE (НаименованиеРоли)
);
GO

CREATE TABLE Пользователи (
    КодПользователя int IDENTITY(1,1) NOT NULL,
    Фамилия          nvarchar(50)      NOT NULL,
    Имя              nvarchar(50)      NOT NULL,
    Отчество         nvarchar(50)      NULL,
    Логин            nvarchar(50)      NOT NULL,
    КодРоли          int               NOT NULL,
    CONSTRAINT PK_Пользователи PRIMARY KEY (КодПользователя),
    CONSTRAINT UQ_Пользователи_Логин UNIQUE (Логин),
    CONSTRAINT FK_Пользователи_Роли FOREIGN KEY (КодРоли)
        REFERENCES Роли (КодРоли) ON DELETE NO ACTION
);
GO

CREATE TABLE Категории (
    КодКатегории      int IDENTITY(1,1) NOT NULL,
    НазваниеКатегории nvarchar(100)     NOT NULL,
    CONSTRAINT PK_Категории PRIMARY KEY (КодКатегории),
    CONSTRAINT UQ_Категории_Название UNIQUE (НазваниеКатегории)
);
GO

CREATE TABLE Подкатегории (
    КодПодкатегории      int IDENTITY(1,1) NOT NULL,
    НазваниеПодкатегории nvarchar(100)     NOT NULL,
    КодКатегории         int               NOT NULL,
    CONSTRAINT PK_Подкатегории PRIMARY KEY (КодПодкатегории),
    CONSTRAINT FK_Подкатегории_Категории FOREIGN KEY (КодКатегории)
        REFERENCES Категории (КодКатегории) ON DELETE NO ACTION
);
GO

CREATE TABLE Размеры (
    КодРазмера      int IDENTITY(1,1) NOT NULL,
    ЗначениеРазмера nvarchar(50)      NOT NULL,
    CONSTRAINT PK_Размеры PRIMARY KEY (КодРазмера),
    CONSTRAINT UQ_Размеры_Значение UNIQUE (ЗначениеРазмера)
);
GO

CREATE TABLE Товары (
    КодТовара          int IDENTITY(1,1) NOT NULL,
    НаименованиеТовара nvarchar(200)     NOT NULL,
    Производитель      nvarchar(100)     NOT NULL,
    КодКатегории       int               NOT NULL,
    КодПодкатегории    int               NULL,
    Описание           nvarchar(MAX)     NULL,
    Состав             nvarchar(MAX)     NULL,
    ПутьКИзображению   nvarchar(260)     NULL,
    Цена               decimal(18,2)     NOT NULL,
    CONSTRAINT PK_Товары PRIMARY KEY (КодТовара),
    CONSTRAINT FK_Товары_Категории FOREIGN KEY (КодКатегории)
        REFERENCES Категории (КодКатегории) ON DELETE NO ACTION,
    CONSTRAINT FK_Товары_Подкатегории FOREIGN KEY (КодПодкатегории)
        REFERENCES Подкатегории (КодПодкатегории) ON DELETE NO ACTION,
    CONSTRAINT CK_Товары_Цена CHECK (Цена >= 0)
);
GO

CREATE TABLE ТоварныеПозиции (
    КодПозиции int IDENTITY(1,1) NOT NULL,
    КодТовара  int               NOT NULL,
    КодРазмера int               NOT NULL,
    Количество int               NOT NULL DEFAULT 0,
    CONSTRAINT PK_ТоварныеПозиции PRIMARY KEY (КодПозиции),
    CONSTRAINT FK_ТоварныеПозиции_Товары FOREIGN KEY (КодТовара)
        REFERENCES Товары (КодТовара) ON DELETE NO ACTION,
    CONSTRAINT FK_ТоварныеПозиции_Размеры FOREIGN KEY (КодРазмера)
        REFERENCES Размеры (КодРазмера) ON DELETE NO ACTION,
    CONSTRAINT UQ_ТоварныеПозиции_ТоварРазмер UNIQUE (КодТовара, КодРазмера),
    CONSTRAINT CK_ТоварныеПозиции_Количество CHECK (Количество >= 0)
);
GO

CREATE TABLE Клиенты (
    КодКлиента int IDENTITY(1,1) NOT NULL,
    Фамилия    nvarchar(50)      NOT NULL,
    Имя        nvarchar(50)      NOT NULL,
    Отчество   nvarchar(50)      NULL,
    CONSTRAINT PK_Клиенты PRIMARY KEY (КодКлиента)
);
GO

CREATE TABLE Заказы (
    КодЗаказа       int IDENTITY(1,1) NOT NULL,
    НомерЗаказа     nvarchar(50)      NOT NULL,
    ДатаЗаказа      date              NOT NULL DEFAULT GETDATE(),
    КодКлиента      int               NOT NULL,
    КодПользователя int               NOT NULL,
    CONSTRAINT PK_Заказы PRIMARY KEY (КодЗаказа),
    CONSTRAINT UQ_Заказы_Номер UNIQUE (НомерЗаказа),
    CONSTRAINT FK_Заказы_Клиенты FOREIGN KEY (КодКлиента)
        REFERENCES Клиенты (КодКлиента) ON DELETE NO ACTION,
    CONSTRAINT FK_Заказы_Пользователи FOREIGN KEY (КодПользователя)
        REFERENCES Пользователи (КодПользователя) ON DELETE NO ACTION
);
GO

CREATE TABLE СоставЗаказа (
    КодСтрокиЗаказа int IDENTITY(1,1) NOT NULL,
    КодЗаказа       int               NOT NULL,
    КодПозиции      int               NOT NULL,
    Количество      int               NOT NULL,
    ЦенаЗаЕдиницу   decimal(18,2)     NOT NULL,
    CONSTRAINT PK_СоставЗаказа PRIMARY KEY (КодСтрокиЗаказа),
    CONSTRAINT FK_СоставЗаказа_Заказы FOREIGN KEY (КодЗаказа)
        REFERENCES Заказы (КодЗаказа) ON DELETE CASCADE,
    CONSTRAINT FK_СоставЗаказа_ТоварныеПозиции FOREIGN KEY (КодПозиции)
        REFERENCES ТоварныеПозиции (КодПозиции) ON DELETE NO ACTION,
    CONSTRAINT CK_СоставЗаказа_Количество CHECK (Количество > 0),
    CONSTRAINT CK_СоставЗаказа_Цена CHECK (ЦенаЗаЕдиницу >= 0)
);
GO

INSERT INTO Роли (НаименованиеРоли) VALUES
(N'Неавторизованный пользователь'),
(N'Пользователь'),
(N'Менеджер'),
(N'Администратор');

INSERT INTO Пользователи (Фамилия, Имя, Отчество, Логин, КодРоли) VALUES
(N'Иванов',  N'Иван',    N'Иванович',  N'user1',    2),
(N'Петрова', N'Анна',    N'Сергеевна', N'manager1', 3),
(N'Сидоров', N'Алексей', N'Петрович',  N'admin1',   4);

INSERT INTO Категории (НазваниеКатегории) VALUES
(N'Смартфоны'),
(N'Аксессуары'),
(N'Аудиоустройства'),
(N'Носимые устройства');

INSERT INTO Подкатегории (НазваниеПодкатегории, КодКатегории) VALUES
(N'Флагманские смартфоны', 1),
(N'Бюджетные смартфоны',   1),
(N'Чехлы и защита',        2),
(N'Зарядные устройства',   2),
(N'Наушники',              3),
(N'Портативные колонки',   3),
(N'Смарт-часы',            4),
(N'Фитнес-браслеты',       4);

INSERT INTO Размеры (ЗначениеРазмера) VALUES
(N'64 ГБ'),
(N'128 ГБ'),
(N'256 ГБ'),
(N'512 ГБ'),
(N'Универсальный');

INSERT INTO Товары 
(НаименованиеТовара, Производитель, КодКатегории, КодПодкатегории, Описание, Состав, ПутьКИзображению, Цена) 
VALUES
(N'Galaxy S24',              N'Samsung', 1, 1, N'Флагманский смартфон',                 N'Стекло, металл, пластик',  N'Images/galaxy_s24.jpg',       79990.00),
(N'iPhone 15',               N'Apple',   1, 1, N'Смартфон Apple',                       N'Стекло, алюминий',         N'Images/iphone15.jpg',         89990.00),
(N'Redmi Note 13',           N'Xiaomi',  1, 2, N'Бюджетный смартфон',                   N'Пластик, стекло',          N'Images/redmi_note13.jpg',     24990.00),
(N'Чехол силиконовый',       N'Generic', 2, 3, N'Защитный чехол',                       N'Силикон',                  N'Images/case.jpg',               990.00),
(N'Зарядное устройство 65W', N'Baseus',  2, 4, N'Быстрая зарядка',                      N'Пластик, металл',          N'Images/charger.jpg',           2490.00),
(N'Наушники TWS',            N'JBL',     3, 5, N'Беспроводные наушники',                N'Пластик, силикон',         N'Images/tws.jpg',               5990.00),
(N'Портативная колонка',     N'JBL',     3, 6, N'Bluetooth-колонка',                    N'Пластик, ткань',           N'Images/speaker.jpg',           7990.00),
(N'Смарт-часы',              N'Huawei',  4, 7, N'Умные часы',                           N'Металл, стекло, силикон',  N'Images/smartwatch.jpg',       15990.00),
(N'Фитнес-браслет',          N'Xiaomi',  4, 8, N'Фитнес-трекер',                        N'Пластик, силикон',         N'Images/fitness_band.jpg',      3490.00),
(N'Galaxy A55',              N'Samsung', 1, 2, N'Смартфон среднего класса',             N'Стекло, пластик, металл',  N'Images/galaxy_a55.jpg',       32990.00),
(N'Xiaomi 14 Ultra',         N'Xiaomi',  1, 1, N'Флагманский смартфон с камерой Leica', N'Титановый сплав, стекло',  N'Images/xiaomi_14_ultra.jpg',  99990.00),
(N'Realme 12 Pro',           N'Realme',  1, 2, N'Смартфон с изогнутым экраном',         N'Пластик, стекло',          N'Images/realme_12_pro.jpg',    27990.00),
(N'Google Pixel 8',          N'Google',  1, 1, N'Смартфон с чистым Android',            N'Алюминий, стекло',         N'Images/pixel_8.jpg',          69990.00),
(N'Защитное стекло',         N'Generic', 2, 3, N'Закалённое стекло для экрана',         N'Силикатное стекло',        N'Images/screen_protector.jpg',   590.00),
(N'Power Bank 20000 mAh',    N'Xiaomi',  2, 4, N'Портативный аккумулятор',              N'Пластик, литий-ион',       N'Images/powerbank.jpg',         3490.00);

INSERT INTO ТоварныеПозиции (КодТовара, КодРазмера, Количество) VALUES
(1, 2, 10), (1, 3, 5),
(2, 2, 8),  (2, 3, 4),
(3, 1, 15), (3, 2, 12),
(4, 5, 50),
(5, 5, 30),
(6, 5, 20),
(7, 5, 7),
(8, 5, 6),
(9, 5, 25),
(10, 2, 14), (10, 3, 8),
(11, 3, 6),  (11, 4, 3),
(12, 2, 11), (12, 3, 5),
(13, 2, 7),  (13, 3, 4),
(14, 5, 100),
(15, 5, 40);

INSERT INTO Клиенты (Фамилия, Имя, Отчество) VALUES
(N'Смирнов',   N'Дмитрий', N'Алексеевич'),
(N'Кузнецова', N'Елена',   N'Викторовна'),
(N'Попов',     N'Максим',  N'Игоревич');

INSERT INTO Заказы (НомерЗаказа, ДатаЗаказа, КодКлиента, КодПользователя) VALUES
(N'ORD-2026-001', '2026-02-10', 1, 1),
(N'ORD-2026-002', '2026-02-12', 2, 2),
(N'ORD-2026-003', '2026-02-14', 3, 3);

INSERT INTO СоставЗаказа (КодЗаказа, КодПозиции, Количество, ЦенаЗаЕдиницу) VALUES
(1, 1, 1, 79990.00),
(1, 7, 1, 990.00),
(2, 4, 1, 89990.00),
(2, 9, 1, 5990.00),
(3, 6, 2, 24990.00),
(3, 8, 1, 2490.00);
GO

PRINT N'База данных Region71DB создана и заполнена.';
GO