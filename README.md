# YMH219 · Flappy Bird Benzeri Masaüstü Oyunu

Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi (1. Ödev) kapsamında
geliştirilmiş, Windows Forms tabanlı basit bir Flappy Bird oyunudur. Oyunda
zamanlayıcı ile kurulan bir oyun döngüsü, klavye olayları, çarpışma kontrolü ve
nesne tabanlı bir durum yönetimi gösterilmektedir.

## Kullanılan Teknoloji / NuGet Paketleri

- C# / .NET 8 (`net8.0-windows`)
- Windows Forms
- GDI+ (System.Drawing) ile çizim
- Ek NuGet paketi kullanılmamıştır.

## Kurulum ve Çalıştırma Adımları

1. Projeyi Visual Studio 2022 (veya üzeri) ile `YMH219-FlappyBird.csproj` dosyasından açın.
2. .NET 8 SDK yüklü olmalıdır.
3. `F5` ile derleyip çalıştırın.

Komut satırından çalıştırmak için:

```bash
dotnet run --project YMH219-FlappyBird.csproj
```

## Nasıl Oynanır?

- **SPACE** veya **YUKARI OK**: Kuşu zıplat / oyunu başlat.
- Kuş yer çekimiyle aşağı iner; engellere veya zemine çarparsan oyun biter.
- **ENTER** veya **F2**: Yeni oyun / yeniden başlat.
- **1 / 2 / 3**: Zorluk seviyesi seçimi (Kolay / Normal / Zor) — oyun başlamadan önce.
- **M**: Ses efektlerini aç / kapat.

## Uygulamanın Temel Özellikleri

- Kuş klavye ile yukarı hareket eder, yer çekimiyle aşağı iner.
- En az iki (varsayılan üç) engel sağdan sola hareket eder; ekran dışına çıkan
  engeller otomatik olarak yeniden konumlandırılır.
- Engele veya zemine çarpınca oyun durur ve **Game Over** bilgisi gösterilir.
- Her geçilen engel için skor artar.
- Yeni Oyun / Yeniden Başlat desteklenir.
- Hız, skor ve oyun durumu sınıf alanları/özellikleri ile yönetilir
  (`Bird`, `Pipe`, `GameState`, `GameForm`).

### İsteğe Bağlı Geliştirmeler (eklendi)

- En yüksek skor yerel bir dosyada saklanır (`HighScoreStore`).
- Skor arttıkça oyun hızı kademeli olarak artar.
- Üç zorluk seviyesi (`DifficultyLevel`): Kolay, Normal, Zor. Seviye; başlangıç hızını,
  engel boşluğunu ve skora bağlı hız artışını belirler.
- Ses efektleri (`SoundEffects`): engel geçildiğinde, oyun bittiğinde ve yeni rekor
  kırıldığında Windows sistem sesleri çalınır; **M** tuşu ile kapatılabilir.

## Proje Yapısı

```
YMH219-FlappyBird/
├── Program.cs              # Uygulamanın giriş noktası
├── GameForm.cs             # Oyun döngüsü, giriş, çizim
├── GameForm.Designer.cs    # Form ve Timer ayarları
├── Bird.cs                 # Oyuncu (kuş) sınıfı
├── Pipe.cs                 # Engel (boru çifti) sınıfı
├── GameState.cs            # Oyun durumu enum'u
├── DifficultyLevel.cs      # Zorluk seviyeleri (Kolay/Normal/Zor)
├── SoundEffects.cs         # Ses efektleri
├── HighScoreStore.cs       # Rekor skorun dosyada saklanması
└── screenshots/            # Ekran görüntüleri
```

## Sınıf Tasarımı

| Sınıf | Sorumluluk |
|-------|------------|
| `Bird` | Oyuncunun konumu, hızı ve yer çekimi davranışı |
| `Pipe` | Engelin hareketi, geri dönüşümü ve çarpışma alanları |
| `GameState` | Oyun durumu (Ready / Running / GameOver) |
| `HighScoreStore` | En yüksek skorun dosyada saklanması |
| `DifficultyLevel` | Zorluk seviyesine göre hız ve engel boşluğu ayarları |
| `SoundEffects` | Ses efektlerinin çalınması ve açılıp kapatılması |
| `GameForm` | Oyun döngüsü, çizim, giriş ve skor yönetimi |

## Ekran Görüntüleri

| Oyun ekranı | Game Over ekranı |
|-------------|------------------|
| ![Oyun ekranı](screenshots/oyun.png) | ![Game Over ekranı](screenshots/gameover.png) |

## Bilinen Sınırlamalar / Geliştirme Notları

- Form sabit boyutludur (480×640); yeniden boyutlandırma desteklenmez.
- Ses efektleri ek dosya gerektirmemesi için Windows sistem seslerini kullanır.
- En yüksek skor tüm zorluk seviyeleri için ortak tutulur.

## Öğrenci Bilgileri

- **Ad Soyad:** Muhammet Sefa Kozan
- **Öğrenci No:** 250541057
