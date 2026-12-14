# POS Cafe (VB.NET)

Remake dari desain NetBeans (Java Swing) ke VB.NET Windows Forms.
Target: Visual Studio 2026, .NET 10 (`net10.0-windows`).

## Cara menjalankan
1. Jalankan MySQL (XAMPP > Start **MySQL**; Apache tidak wajib untuk app desktop).
2. Import `database/01_pos_cafe_struktur_dan_master.sql` (phpMyAdmin > Import).
3. Buka `PosCafe.sln` di Visual Studio 2026. Pastikan workload ".NET desktop development" terpasang.
4. Cek pengaturan koneksi di `PosCafe/appsettings.json` (server, port, nama db, user, password). XAMPP default: root tanpa password.
5. Tekan F5. NuGet (MySqlConnector, BCrypt.Net-Next) akan ter-restore otomatis.
6. Login bawaan: `admin` / `admin123`, atau kasir: `udin` / `kasir123`.

## Fitur saat ini (sampai Tahap 6)
- Koneksi MySQL + helper query berparameter, login dengan hash BCrypt, menu per role
- Master data: Kategori, Menu, Meja, User, Tax, Discount
- Order (kasir), Pembayaran, Daftar Pesanan, History, cetak struk
- Laporan Penjualan / Menu / User: Preview, PDF, Excel (rentang tanggal untuk Penjualan)
- Dashboard: 4 kartu ringkasan, grafik pendapatan (7 hari / 1 bulan / 1 tahun), 10 menu terlaris
- Ganti Password, About

Catatan Tahap 6: PDF dibuat langsung oleh aplikasi (tanpa library) dengan font Helvetica; logo gambar belum disertakan. Tidak ada paket NuGet atau perubahan database baru.

## Tampilan di layar dengan skala 125% / 150%
Aplikasi memakai DPI per-monitor, jadi teks tetap tajam dan tata letak mengikuti skala layar.
Kalau di komputer tertentu tata letaknya masih bergeser, ubah di `appsettings.json` (di folder yang sama dengan .exe):

```json
"DpiMode": "unaware"
```

Mode `unaware` membuat Windows yang menskala jendela (teks sedikit buram, tapi tata letak persis seperti desain).
Nilai bawaan: `"permonitor"`.
Sidebar bisa dikecilkan jadi mode ikon lewat tombol hamburger, dan otomatis mengecil bila jendela sempit.

## Shortcut keyboard
- Halaman data: `Ctrl+F` cari, `Ctrl+N` tambah, `F5` muat ulang, `Enter` ubah/buka baris, `Delete` hapus
- Halaman Order: `F2` bayar, `Ctrl+F` cari menu
- Dialog: `Tab` berurutan dari isian pertama, `Enter` simpan, `Esc` batal

## Log error & audit log
- **Error tak terduga** tidak lagi menutup aplikasi: muncul pesan ramah dan rinciannya ditulis ke `logs\error-yyyyMMdd.log` di samping `.exe` (dihapus otomatis setelah 30 hari). Kalau ada masalah, kirim file log itu.
- **Audit log**: tabel `audit_log` (dibuat otomatis saat login pertama) mencatat siapa melakukan apa dan kapan: LOGIN, LOGIN_GAGAL, LOGOUT, ORDER_BARU, STATUS_PESANAN, BATAL_PESANAN, TAMBAH, UBAH, HAPUS, PULIHKAN, GANTI_PASSWORD. Lihat lewat phpMyAdmin: `SELECT * FROM audit_log ORDER BY id DESC;`
- Angka aturan (baris per halaman, lebar struk, panjang password, dst.) ada di `Config/Aturan.vb`.

## Struktur
```
PosCafe/                         <- root solution
├── PosCafe.sln
├── README.md
├── database/
│   └── 01_pos_cafe_struktur_dan_master.sql
└── PosCafe/                     <- project
    ├── PosCafe.vbproj
    ├── appsettings.json
    ├── Program.vb
    ├── Config/     pengaturan koneksi (AppConfig) & aturan aplikasi (Aturan)
    ├── Data/       akses database, pengaturan cafe, pembuatan tabel otomatis (DbSchema)
    ├── Services/   login, sesi user, order, audit log
    ├── Helpers/    tema, ikon, utilitas UI, printer struk, export Excel, laporan & PDF, log error
    ├── Controls/   komponen UI (kartu menu, item sidebar, toast, grafik)
    ├── Pages/      halaman konten (UserControl)
    └── Forms/      Login, Main, About, dialog editor
```
