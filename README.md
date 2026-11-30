# YMH219-ChatApp — Groovy Chat (İstemci-Sunucu Sohbet Uygulaması)

**Nesne Tabanlı Programlama (YMH 219)** dersi ek uygulama ödevleri kapsamında **C# / .NET Windows Forms** ve **TCP/IP (`TcpListener` / `TcpClient`)** kullanılarak geliştirilmiş, çoklu istemci destekli, özel mesajlaşma ve sohbet geçmişi dışa aktarma özellikli istemci-sunucu sohbet uygulaması.

---

## Öğrenci Bilgileri

- **Ad Soyad:** Nazlı Karaağaç
- **Öğrenci Numarası:** 250541105
- **Ders:** Nesne Tabanlı Programlama (YMH 219)

---

## Kullanılan Teknoloji ve Kütüphaneler

- **Platform / Çatı:** .NET 10.0 (`net10.0-windows`), Windows Forms
- **Programlama Dili:** C#
- **Ağ İletişimi:** `System.Net.Sockets` (`TcpListener`, `TcpClient`, `NetworkStream`), `StreamReader` / `StreamWriter`, `async` / `await`
- **Protokol & Serileştirme:** `System.Text.Json` ile satır tabanlı JSON paket protokolü (`ChatPacket`)
- **Arayüz & Çizim:** `System.Drawing` (`OwnerDrawVariable` `ChatListBox`, `GroovyHeader`, `RetroButton`, `RetroPalette`)
- **Harici NuGet Paketi:** Kullanılmamıştır (ek paket kurulumu gerektirmez)

---

## Kurulum ve Çalıştırma Adımları

### Gereksinimler
- Windows 10 / 11
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download) veya Visual Studio 2022+

### Terminal Üzerinden Çalıştırma
```bash
git clone https://github.com/nazlikaraagac/YMH219-ChatApp.git
cd YMH219-ChatApp
dotnet build YMH219-ChatApp.sln
```
1. Önce sunucuyu başlatın:
   ```bash
   dotnet run --project ChatApp.Server/ChatApp.Server.csproj
   ```
   Ardından **Start Server** butonuna tıklayın (varsayılan port: `5000`).
2. Aynı anda bir veya birden fazla istemci başlatın:
   ```bash
   dotnet run --project ChatApp.Client/ChatApp.Client.csproj
   ```
   Kullanıcı adını girip **Connect** butonuna basın (`Host: 127.0.0.1`, `Port: 5000`).

### Visual Studio Üzerinden Çalıştırma
1. `YMH219-ChatApp.sln` çözüm dosyasını Visual Studio ile açın.
2. **Multiple startup projects** seçeneğinden `ChatApp.Server` ve `ChatApp.Client` projelerini **Start** yapın veya önce sunucuyu çalıştırıp ardından istemci örneklerini başlatın.

---

## Uygulamanın Temel Özellikleri

- **Çoklu İstemcili Oda (`ChatServerEngine`):** Birden fazla istemci aynı anda sunucuya bağlanabilir; tüm genel mesajlar zaman damgasıyla odaya yayınlanır.
- **Sunucu Tarafında İstemci Listesi:** Bağlı istemcilerin kullanıcı adı, IP:Port adresi ve bağlantı saati sunucu arayüzünde canlı olarak listelenir.
- **Özel Mesajlaşma (PM):** İstemcide sağdaki kullanıcı listesinden / açılır kutudan kullanıcı seçerek veya `/w <kullanıcı> <mesaj>` yazarak doğrudan özel mesaj gönderilebilir.
- **Bağlantı & Hata Yönetimi:** Bağlantı reddi, aynı kullanıcı adı çakışması veya sunucunun kapanması gibi durumlar uygulamayı çökertmeden kullanıcıya bildirilir.
- **Sohbet Geçmişini `.txt` Olarak Kaydetme:** Hem sunucu aktivite günlüğü hem de istemci sohbet geçmişi **Save .txt** butonu ile yerel metin dosyasına kaydedilebilir.

---

## Ekran Görüntüleri

| Sunucu Ekranı (`ChatApp.Server`) | İstemci 1 (`Nazli`) | İstemci 2 (`Ayse`) |
| :---: | :---: | :---: |
| ![Sunucu](screenshots/01_server.png) | ![İstemci 1](screenshots/02_client_nazli.png) | ![İstemci 2](screenshots/03_client_ayse.png) |

---

## Bilinen Sınırlamalar ve Geliştirme Notları

- Aynı yerel ağdaki farklı cihazlardan bağlanırken sunucu cihazının yerel IP adresi girilmeli ve güvenlik duvarında seçilen TCP portu (varsayılan `5000`) izinli olmalıdır.
- Mesajlar şifrelenmemiş düz TCP üzerinden iletilmektedir (ders kapsamı gereği temel `TcpListener` / `TcpClient` demonstrasyonu).
