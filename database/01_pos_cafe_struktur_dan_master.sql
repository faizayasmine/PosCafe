-- =====================================================================
-- POS CAFE - Database MySQL / MariaDB (XAMPP)
-- File 1 : Struktur tabel + view + data master
-- Cara impor : phpMyAdmin > Import > pilih file ini > Go
--   (database db_pos_cafe dibuat otomatis oleh script)
-- Akun awal  : admin / admin123   |   kasir (udin dst) / kasir123
-- Password disimpan sebagai hash BCrypt ($2b$, cost 10)
--   -> di VB.NET pakai paket NuGet BCrypt.Net-Next : BCrypt.Verify(input, hash)
-- =====================================================================

CREATE DATABASE IF NOT EXISTS db_pos_cafe
  CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE db_pos_cafe;

SET FOREIGN_KEY_CHECKS = 0;
DROP VIEW  IF EXISTS v_pendapatan_harian;
DROP VIEW  IF EXISTS v_menu_terlaris;
DROP VIEW  IF EXISTS v_laporan_menu;
DROP VIEW  IF EXISTS v_laporan_penjualan;
DROP VIEW  IF EXISTS v_order_list;
DROP TABLE IF EXISTS audit_log;
DROP TABLE IF EXISTS payments;
DROP TABLE IF EXISTS order_items;
DROP TABLE IF EXISTS orders;
DROP TABLE IF EXISTS discounts;
DROP TABLE IF EXISTS taxes;
DROP TABLE IF EXISTS menus;
DROP TABLE IF EXISTS categories;
DROP TABLE IF EXISTS meja;
DROP TABLE IF EXISTS users;
DROP TABLE IF EXISTS app_settings;
SET FOREIGN_KEY_CHECKS = 1;

-- Catatan umum: kolom is_active = 1 (Aktif) / 0 (Non Aktif) -> dipakai filter
-- dropdown "Aktif" di tiap halaman dan untuk soft delete (tombol Delete).

-- ---------------------------------------------------------------------
-- Pengaturan aplikasi & identitas cafe (header/footer struk & laporan)
-- ---------------------------------------------------------------------
CREATE TABLE app_settings (
  setting_key   VARCHAR(50)  NOT NULL PRIMARY KEY,
  setting_value VARCHAR(255) NOT NULL,
  updated_at    TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- Login & Management User  (halaman Data User, Ganti Password, Laporan User)
-- ---------------------------------------------------------------------
CREATE TABLE users (
  id         INT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY,
  nama       VARCHAR(100) NOT NULL,
  email      VARCHAR(100) NOT NULL,
  username   VARCHAR(50)  NOT NULL,
  password   VARCHAR(100) NOT NULL COMMENT 'hash BCrypt',
  role       ENUM('ADMIN','KASIR') NOT NULL DEFAULT 'KASIR',
  is_active  TINYINT(1) NOT NULL DEFAULT 1,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  UNIQUE KEY uq_users_username (username),
  UNIQUE KEY uq_users_email (email)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- Master : Kategori Menu
-- ---------------------------------------------------------------------
CREATE TABLE categories (
  id            INT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY,
  nama_kategori VARCHAR(100) NOT NULL,
  keterangan    VARCHAR(255) NULL,
  punya_suhu    TINYINT(1) NOT NULL DEFAULT 0,
  created_at    TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at    TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  UNIQUE KEY uq_categories_nama (nama_kategori)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- Master : Menu  (kolom "Terjual" TIDAK disimpan, dihitung dari order_items
--                 lewat view v_laporan_menu supaya selalu akurat)
-- gambar = nama/path file di folder gambar aplikasi (mis. images\menu\espresso.jpg)
-- ---------------------------------------------------------------------
CREATE TABLE menus (
  id          INT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY,
  category_id INT UNSIGNED NOT NULL,
  nama_menu   VARCHAR(100) NOT NULL,
  tipe        ENUM('DRINK','FOOD') NOT NULL,
  suhu        ENUM('HOT','COLD') NULL DEFAULT NULL COMMENT 'khusus untuk DRINK',
  harga       DECIMAL(12,0) NOT NULL DEFAULT 0,
  stok        INT NOT NULL DEFAULT 20,
  gambar      VARCHAR(255) NULL,
  is_active   TINYINT(1) NOT NULL DEFAULT 1,
  created_at  TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at  TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  UNIQUE KEY uq_menus_nama (nama_menu),
  KEY idx_menus_category (category_id),
  CONSTRAINT fk_menus_category FOREIGN KEY (category_id) REFERENCES categories(id)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- Master : Meja (status ketersediaan ditentukan dari orders.table_cleared di Transaksi)
-- ---------------------------------------------------------------------
CREATE TABLE meja (
  id         INT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY,
  nomor_meja VARCHAR(20) NOT NULL,
  is_active  TINYINT(1) NOT NULL DEFAULT 1,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  UNIQUE KEY uq_meja_nomor (nomor_meja)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- Settings : Tax & Discount
-- ---------------------------------------------------------------------
CREATE TABLE taxes (
  id         INT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY,
  nama_tax   VARCHAR(100) NOT NULL,
  rate       DECIMAL(5,2) NOT NULL COMMENT 'persen, mis. 10 = 10%',
  is_active  TINYINT(1) NOT NULL DEFAULT 1,
  created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB;

CREATE TABLE discounts (
  id            INT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY,
  nama_discount VARCHAR(100) NOT NULL,
  type          ENUM('PERCENT','FIXED') NOT NULL,
  value         DECIMAL(12,2) NOT NULL COMMENT 'persen atau nominal rupiah sesuai type',
  is_active     TINYINT(1) NOT NULL DEFAULT 1,
  created_at    TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at    TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- Transaksi : Order (header)
-- Alur status : COOKING -> SERVED -> DONE   (atau CANCEL dari COOKING/SERVED)
-- Nomor order format ORD-YYYYMMDD-NNN dibuat oleh aplikasi
-- meja_id NULL untuk TAKE_AWAY
-- tax_id / discount_id disimpan sebagai referensi, nilai rupiah dibekukan
-- di tax_amount & discount_amount (aman kalau master tax/diskon berubah)
-- ---------------------------------------------------------------------
CREATE TABLE orders (
  id              INT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY,
  order_number    VARCHAR(30) NOT NULL,
  order_date      DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  order_type      ENUM('DINE_IN','TAKE_AWAY') NOT NULL DEFAULT 'DINE_IN',
  meja_id         INT UNSIGNED NULL,
  customer_name   VARCHAR(100) NULL,
  user_id         INT UNSIGNED NOT NULL COMMENT 'karyawan/kasir pembuat order',
  status          ENUM('COOKING','SERVED','DONE','CANCEL') NOT NULL DEFAULT 'COOKING',
  tax_id          INT UNSIGNED NULL,
  discount_id     INT UNSIGNED NULL,
  subtotal        DECIMAL(12,0) NOT NULL DEFAULT 0,
  tax_amount      DECIMAL(12,0) NOT NULL DEFAULT 0,
  discount_amount DECIMAL(12,0) NOT NULL DEFAULT 0,
  total           DECIMAL(12,0) NOT NULL DEFAULT 0,
  is_active       TINYINT(1) NOT NULL DEFAULT 1,
  table_cleared   TINYINT(1) NOT NULL DEFAULT 1,
  created_at      TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  updated_at      TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  UNIQUE KEY uq_orders_number (order_number),
  KEY idx_orders_date (order_date),
  KEY idx_orders_status (status),
  KEY idx_orders_meja (meja_id),
  KEY idx_orders_user (user_id),
  CONSTRAINT fk_orders_meja     FOREIGN KEY (meja_id)     REFERENCES meja(id),
  CONSTRAINT fk_orders_user     FOREIGN KEY (user_id)     REFERENCES users(id),
  CONSTRAINT fk_orders_tax      FOREIGN KEY (tax_id)      REFERENCES taxes(id),
  CONSTRAINT fk_orders_discount FOREIGN KEY (discount_id) REFERENCES discounts(id)
) ENGINE=InnoDB;

-- Transaksi : Order (detail item). harga = harga saat transaksi (snapshot)
CREATE TABLE order_items (
  id         INT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY,
  order_id   INT UNSIGNED NOT NULL,
  menu_id    INT UNSIGNED NOT NULL,
  qty        INT NOT NULL DEFAULT 1,
  harga      DECIMAL(12,0) NOT NULL,
  subtotal   DECIMAL(12,0) NOT NULL,
  note       VARCHAR(255) NULL,
  KEY idx_items_order (order_id),
  KEY idx_items_menu (menu_id),
  CONSTRAINT fk_items_order FOREIGN KEY (order_id) REFERENCES orders(id) ON DELETE CASCADE,
  CONSTRAINT fk_items_menu  FOREIGN KEY (menu_id)  REFERENCES menus(id)
) ENGINE=InnoDB;

-- Transaksi : Pembayaran (dialog Payment: Total, Method, Bayar, Kembalian)
CREATE TABLE payments (
  id         INT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY,
  order_id   INT UNSIGNED NOT NULL,
  method     VARCHAR(20) NOT NULL DEFAULT 'CASH',
  total      DECIMAL(12,0) NOT NULL,
  bayar      DECIMAL(12,0) NOT NULL,
  kembalian  DECIMAL(12,0) NOT NULL DEFAULT 0,
  paid_at    DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE KEY uq_payments_order (order_id),
  CONSTRAINT fk_payments_order FOREIGN KEY (order_id) REFERENCES orders(id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- Audit log : jejak tindakan penting (login, pembayaran, hapus data, dst.)
-- Tabel ini juga dibuat otomatis oleh aplikasi bila belum ada.
-- ---------------------------------------------------------------------
CREATE TABLE audit_log (
  id         BIGINT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY,
  waktu      DATETIME NOT NULL,
  user_id    INT UNSIGNED NULL,
  username   VARCHAR(50)  NOT NULL DEFAULT '',
  aksi       VARCHAR(40)  NOT NULL,
  keterangan VARCHAR(255) NOT NULL DEFAULT '',
  KEY idx_audit_waktu (waktu),
  KEY idx_audit_aksi (aksi)
) ENGINE=InnoDB;

-- =====================================================================
-- VIEW untuk grid, laporan (JasperReport/RDLC/Crystal) dan dashboard
-- Order berstatus CANCEL tidak dihitung sebagai penjualan
-- =====================================================================

-- Halaman Daftar Pesanan & History
CREATE VIEW v_order_list AS
SELECT o.id, o.order_number, DATE(o.order_date) AS tanggal, o.order_date,
       o.order_type, m.nomor_meja, o.customer_name, u.nama AS karyawan,
       o.status, o.subtotal, o.tax_amount, o.discount_amount, o.total, o.is_active
FROM orders o
LEFT JOIN meja  m ON m.id = o.meja_id
JOIN      users u ON u.id = o.user_id;

-- Laporan Penjualan (per baris item, filter by tanggal di aplikasi)
CREATE VIEW v_laporan_penjualan AS
SELECT o.id AS order_id, o.order_number, DATE(o.order_date) AS tanggal, o.order_type,
       o.customer_name, mn.nama_menu, oi.qty AS terjual, oi.harga, oi.subtotal,
       o.tax_amount AS tax, o.discount_amount AS discount, o.total, o.status
FROM orders o
JOIN order_items oi ON oi.order_id = o.id
JOIN menus mn       ON mn.id = oi.menu_id
WHERE o.status <> 'CANCEL' AND o.is_active = 1;

-- Laporan Menu + kolom Terjual
CREATE VIEW v_laporan_menu AS
SELECT mn.id, c.nama_kategori, mn.nama_menu, mn.tipe, mn.suhu, mn.harga, mn.stok,
       mn.gambar, mn.is_active,
       COALESCE(SUM(CASE WHEN o.status <> 'CANCEL' AND o.is_active = 1 THEN oi.qty END),0) AS terjual
FROM menus mn
JOIN categories c        ON c.id = mn.category_id
LEFT JOIN order_items oi ON oi.menu_id = mn.id
LEFT JOIN orders o       ON o.id = oi.order_id
GROUP BY mn.id, c.nama_kategori, mn.nama_menu, mn.tipe, mn.suhu, mn.harga, mn.stok, mn.gambar, mn.is_active;

-- Dashboard : 10 Menu Terlaris   (SELECT * FROM v_menu_terlaris LIMIT 10)
CREATE VIEW v_menu_terlaris AS
SELECT id, nama_menu, gambar, terjual
FROM v_laporan_menu
WHERE terjual > 0
ORDER BY terjual DESC, nama_menu;

-- Dashboard : grafik pendapatan (filter tanggal 7 hari / 1 bulan / 1 tahun di WHERE)
CREATE VIEW v_pendapatan_harian AS
SELECT DATE(order_date) AS tanggal, COUNT(*) AS jumlah_order, SUM(total) AS total_pendapatan
FROM orders
WHERE status <> 'CANCEL' AND is_active = 1
GROUP BY DATE(order_date);

-- =====================================================================
-- DATA MASTER
-- =====================================================================
INSERT INTO app_settings (setting_key, setting_value) VALUES
('app_name','POS Cafe'),
('cafe_name','Cafe Sederhana'),
('alamat','Jl. Raya Dampyak, Kecamatan Kramat, Kabupaten Tegal, Provinsi Jawa Tengah, 52181'),
('telepon','0851 1758 7916'),
('footer_struk_1','Barang yang sudah dibeli'),
('footer_struk_2','tidak dapat ditukar atau dikembalikan'),
('footer_struk_3','Terima kasih'),
('app_version','v1.0.0');

INSERT INTO users (nama, email, username, password, role) VALUES
('Administrators', 'admin@gmail.com', 'admin', '$2b$10$Zk3mPq9LwXvT7aBc1dEfGeC67hFZDpyIT9uFCum6TTCfIAZvW6LDe', 'ADMIN'),
('Udin', 'udin@gmail.com', 'udin', '$2b$10$Qr5sTu7VwXyZ0aBc2dEfGe9g.iQrc.mPOsZsYxjyLc4fyUsxab9v.', 'KASIR'),
('Adii', 'adii@gmail.com', 'adii', '$2b$10$Qr5sTu7VwXyZ0aBc2dEfGe9g.iQrc.mPOsZsYxjyLc4fyUsxab9v.', 'KASIR'),
('Adit', 'adit@gmail.com', 'adit', '$2b$10$Qr5sTu7VwXyZ0aBc2dEfGe9g.iQrc.mPOsZsYxjyLc4fyUsxab9v.', 'KASIR'),
('Budi', 'budi@gmail.com', 'budi', '$2b$10$Qr5sTu7VwXyZ0aBc2dEfGe9g.iQrc.mPOsZsYxjyLc4fyUsxab9v.', 'KASIR'),
('Bowo', 'bowo@gmail.com', 'bowo', '$2b$10$Qr5sTu7VwXyZ0aBc2dEfGe9g.iQrc.mPOsZsYxjyLc4fyUsxab9v.', 'KASIR'),
('Cey', 'cey@gmail.com', 'cey', '$2b$10$Qr5sTu7VwXyZ0aBc2dEfGe9g.iQrc.mPOsZsYxjyLc4fyUsxab9v.', 'KASIR'),
('Dori', 'dori@gmail.com', 'dori', '$2b$10$Qr5sTu7VwXyZ0aBc2dEfGe9g.iQrc.mPOsZsYxjyLc4fyUsxab9v.', 'KASIR'),
('Dewi', 'dewi@gmail.com', 'dewi', '$2b$10$Qr5sTu7VwXyZ0aBc2dEfGe9g.iQrc.mPOsZsYxjyLc4fyUsxab9v.', 'KASIR'),
('Eka', 'eka@gmail.com', 'eka', '$2b$10$Qr5sTu7VwXyZ0aBc2dEfGe9g.iQrc.mPOsZsYxjyLc4fyUsxab9v.', 'KASIR'),
('Fajar', 'fajar@gmail.com', 'fajar', '$2b$10$Qr5sTu7VwXyZ0aBc2dEfGe9g.iQrc.mPOsZsYxjyLc4fyUsxab9v.', 'KASIR'),
('Fahmi', 'fahmi@gmail.com', 'fahmi', '$2b$10$Qr5sTu7VwXyZ0aBc2dEfGe9g.iQrc.mPOsZsYxjyLc4fyUsxab9v.', 'KASIR');

INSERT INTO categories (nama_kategori, keterangan) VALUES
('Coffee', 'Berbagai minuman kopi panas dan dingin'),
('Non Coffee', 'Minuman non kopi seperti coklat dan matcha'),
('Tea', 'Teh panas dan dingin dengan berbagai varian'),
('Milk Based', 'Minuman berbahan dasar susu'),
('Signature Drink', 'Minuman andalan khas cafe'),
('Mocktail', 'Minuman segar tanpa alkohol'),
('Fresh Juice', 'Jus buah segar tanpa pengawet'),
('Smoothies', 'Minuman buah yang diblender dengan susu atau yogurt'),
('Soft Drink', 'Minuman ringan bersoda'),
('Mineral Water', 'Air mineral dan air kemasan'),
('Snack', 'Camilan ringan untuk menemani minum'),
('Appetizer', 'Makanan pembuka'),
('Main Course', 'Menu makanan utama'),
('Rice Bowl', 'Menu nasi dengan berbagai topping'),
('Pasta', 'Menu pasta ala western'),
('Noodle', 'Menu mie goreng atau kuah'),
('Western Food', 'Makanan western seperti steak dan burger'),
('Dessert', 'Makanan penutup seperti cake dan pastry'),
('Cake', 'Aneka kue dan potongan cake'),
('Bakery', 'Roti dan pastry fresh');

INSERT INTO menus (category_id, nama_menu, tipe, suhu, harga, stok) VALUES
(1, 'Espresso', 'DRINK', 'HOT', 18000, 30),
(1, 'Americano', 'DRINK', 'HOT', 20000, 30),
(1, 'Caffe Latte', 'DRINK', 'HOT', 24000, 30),
(2, 'Chocolate Hot', 'DRINK', 'HOT', 22000, 25),
(2, 'Matcha Latte', 'DRINK', 'HOT', 25000, 25),
(3, 'Lemon Tea', 'DRINK', 'COLD', 18000, 30),
(3, 'Lychee Tea', 'DRINK', 'COLD', 20000, 30),
(4, 'Vanilla Milk', 'DRINK', 'HOT', 20000, 25),
(4, 'Caramel Milk', 'DRINK', 'COLD', 22000, 25),
(5, 'Cafe Signature Coffee', 'DRINK', 'HOT', 28000, 20),
(6, 'Blue Ocean', 'DRINK', 'COLD', 23000, 20),
(6, 'Sunset Mocktail', 'DRINK', 'COLD', 25000, 20),
(7, 'Orange Juice', 'DRINK', 'COLD', 20000, 25),
(7, 'Avocado Juice', 'DRINK', 'COLD', 25000, 20),
(8, 'Strawberry Smoothies', 'DRINK', 'COLD', 26000, 20),
(9, 'Cola', 'DRINK', 'COLD', 15000, 40),
(9, 'Sprite', 'DRINK', 'COLD', 15000, 40),
(10, 'Air Mineral 600ml', 'DRINK', 'COLD', 8000, 50),
(11, 'French Fries', 'FOOD', NULL, 22000, 25),
(11, 'Chicken Nugget', 'FOOD', NULL, 25000, 25),
(12, 'Garlic Bread', 'FOOD', NULL, 20000, 20),
(13, 'Grilled Chicken Steak', 'FOOD', NULL, 45000, 15),
(14, 'Chicken Teriyaki Rice Bowl', 'FOOD', NULL, 32000, 20),
(14, 'Beef Blackpepper Rice Bowl', 'FOOD', NULL, 35000, 20),
(15, 'Spaghetti Bolognese', 'FOOD', NULL, 38000, 20),
(16, 'Mie Goreng Special', 'FOOD', NULL, 28000, 20),
(17, 'Beef Burger', 'FOOD', NULL, 40000, 20),
(18, 'Chocolate Lava Cake', 'FOOD', NULL, 30000, 15),
(19, 'Cheesecake', 'FOOD', NULL, 32000, 15),
(20, 'Croissant Butter', 'FOOD', NULL, 18000, 20),
(20, 'Chocolate Donut', 'FOOD', NULL, 15000, 25);

INSERT INTO meja (nomor_meja) VALUES
('Meja 01'),
('Meja 02'),
('Meja 03'),
('Meja 04'),
('Meja 05'),
('Meja 06'),
('Meja 07'),
('Meja 08'),
('Meja 09'),
('Meja 10'),
('Meja 11'),
('Meja 12'),
('Meja 13'),
('Meja 14'),
('Meja 15'),
('Meja 16'),
('Meja 17'),
('Meja 18'),
('Meja 19'),
('Meja 20');

INSERT INTO taxes (nama_tax, rate) VALUES
('PB1 (Pajak Restoran)', 10),
('PPN', 11),
('Service Charge', 5),
('PB1 + Service', 15);

INSERT INTO discounts (nama_discount, type, value) VALUES
('Diskon Member 10%', 'PERCENT', 10),
('Promo Grand Opening', 'PERCENT', 20),
('Diskon Pelajar', 'PERCENT', 15),
('Voucher 10K', 'FIXED', 10000),
('Voucher 20K', 'FIXED', 20000);
