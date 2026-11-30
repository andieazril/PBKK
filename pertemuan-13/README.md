# Laravel – Hello World

**Tugas Pertemuan 13**

| | |
| :-- | :-- |
| Mata kuliah | Pemrograman Berbasis Kerangka Kerja (PBKK) |
| Pertemuan | 13 |
| Framework | Laravel |
| Nama | Andie Azril Alfrianto |
| NRP | 5025241054 |

## Penjelasan tugas

Pertemuan 13 berkenalan dengan framework **Laravel**. Tugasnya membuat project Laravel baru, lalu mengubah route `/` agar menampilkan tulisan **"Hello, World!"** di browser.

![Hello World Laravel](screenshots/01-hello-world.png)

## Kebutuhan

| Komponen | Versi | Cek versi |
| :-- | :-- | :-- |
| PHP | 8.2 atau lebih baru | `php -v` |
| Composer | 2.x | `composer -V` |

Di Windows, PHP bisa didapat dari XAMPP atau Laragon. Pastikan folder PHP (misalnya `C:\xampp\php`) sudah masuk ke **PATH** agar perintah `php` dikenali di terminal.

## Instalasi

1. **Buat project Laravel**
   ```bash
   composer create-project laravel/laravel pertemuan-13
   cd pertemuan-13
   ```
   Perintah ini sekaligus membuat file `.env` dan mengisi `APP_KEY`.

2. **Kalau project diambil dari repository** (folder `vendor/` dan `.env` tidak ikut di-push), jalankan:
   ```bash
   composer install
   copy .env.example .env
   php artisan key:generate
   ```
   Di Linux/macOS, ganti `copy` dengan `cp`.

## Perubahan

Hanya satu file yang diubah dari project bawaan Laravel, yaitu `routes/web.php`. Route `/` yang awalnya menampilkan halaman welcome Laravel diganti agar langsung mengembalikan teks HTML:

```php
<?php

use Illuminate\Support\Facades\Route;

Route::get('/', function () {
    return '<h1><b>Hello, World!</b></h1>';
});
```

![Kode routes/web.php](screenshots/02-route-web-php.png)

Penjelasan:
- `Route::get('/', ...)` mendaftarkan route untuk request GET ke URL `/`.
- Fungsi (closure) di dalamnya dijalankan saat URL tersebut dibuka.
- String yang dikembalikan langsung dikirim ke browser sebagai HTML, jadi tidak perlu membuat view atau controller.

## Cara menjalankan

```bash
php artisan serve
```

Terminal akan menampilkan:

```
INFO  Server running on [http://127.0.0.1:8000].
Press Ctrl+C to stop the server
```

Buka <http://127.0.0.1:8000>. Halaman menampilkan tulisan **Hello, World!**. Tekan `Ctrl + C` untuk menghentikan server. Kalau port 8000 sudah dipakai, jalankan `php artisan serve --port=8080`.

## Alur request

```
Browser  ->  GET /  ->  routes/web.php  ->  closure  ->  "<h1><b>Hello, World!</b></h1>"
```

## Perbandingan dengan CodeIgniter 4

Karena ShopEase di pertemuan 10–12 dibuat dengan CodeIgniter 4, berikut padanan konsep dasarnya di Laravel:

| | CodeIgniter 4 | Laravel |
| :-- | :-- | :-- |
| Membuat project | `composer create-project codeigniter4/appstarter` | `composer create-project laravel/laravel` |
| Menjalankan server | `php spark serve` (port 8080) | `php artisan serve` (port 8000) |
| CLI | `spark` | `artisan` |
| File route | `app/Config/Routes.php` | `routes/web.php` |
| Lokasi controller | `app/Controllers/` | `app/Http/Controllers/` |
| Lokasi view | `app/Views/*.php` | `resources/views/*.blade.php` |
| File konfigurasi | `.env` (disalin dari `env`) | `.env` (disalin dari `.env.example`) |

## Troubleshooting

| Masalah | Solusi |
| :-- | :-- |
| `'php' is not recognized...` | Tambahkan folder PHP ke **PATH**, lalu buka ulang terminal. |
| `'composer' is not recognized...` | Install Composer dari <https://getcomposer.org>, lalu buka ulang terminal. |
| `No application encryption key has been specified.` | Jalankan `php artisan key:generate`. |
| `Failed to listen on 127.0.0.1:8000` | Port sedang dipakai. Jalankan `php artisan serve --port=8080`. |
| Masih muncul halaman welcome Laravel | Pastikan `routes/web.php` sudah disimpan, lalu jalankan `php artisan route:clear` dan refresh browser. |

## Screenshot

**Halaman Hello World di `http://127.0.0.1:8000`**

![Hello World](screenshots/01-hello-world.png)