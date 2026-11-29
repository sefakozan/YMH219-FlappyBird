# Flappy Bird — C# Windows Forms Oyunu

**YMH219 Nesne Tabanlı Programlama  ·  1. Ödev  ·  C# / .NET 8  ·  Windows Forms**

Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi (1. Ödev) kapsamında
geliştirilmiş, Windows Forms tabanlı basit bir Flappy Bird oyunudur. Oyunda
zamanlayıcı ile kurulan bir oyun döngüsü, klavye olayları, çarpışma kontrolü ve
nesne tabanlı bir durum yönetimi gösterilmektedir.

## Kullanılan Teknolojiler ve NuGet Paketleri

- C# / .NET 8 (`net8.0-windows`)
- Windows Forms
- GDI+ (System.Drawing) ile çizim
- Ek NuGet paketi kullanılmamıştır.

## Kurulum ve Çalıştırma

1. Projeyi Visual Studio 2022 (veya üzeri) ile `YMH219-FlappyBird.csproj` dosyasından açın.
2. .NET 8 SDK yüklü olmalıdır.
3. `F5` ile derleyip çalıştırın.

Komut satırından çalıştırmak için:

```bash
dotnet run --project YMH219-FlappyBird.csproj
```

## Nasıl Oynanır

- **SPACE** veya **YUKARI OK**: Kuşu zıplat / oyunu başlat.
- Kuş yer çekimiyle aşağı iner; engellere veya zemine çarparsan oyun biter.
- **ENTER** veya **F2**: Yeni oyun / yeniden başlat.
- **1 / 2 / 3**: Zorluk seviyesi seçimi (Kolay / Normal / Zor) — oyun başlamadan önce.
- **M**: Ses efektlerini aç / kapat.
- **N**: Gündüz ve gece (neon şehir) teması arasında geçiş.

## Temel Özellikler

- Kuş klavye ile yukarı hareket eder, yer çekimiyle aşağı iner.
- En az iki (varsayılan üç) engel sağdan sola hareket eder; ekran dışına çıkan
  engeller otomatik olarak yeniden konumlandırılır.
- Engele veya zemine çarpınca oyun durur; skor, en iyi skor ve madalyanın yer aldığı
  **Oyun Bitti** kartı gösterilir.
- Her geçilen engel için skor artar.
- Yeni Oyun / Yeniden Başlat desteklenir.
- Hız, skor ve oyun durumu sınıf alanları/özellikleri ile yönetilir
  (`Bird`, `Pipe`, `GameState`, `GameForm`).

### İsteğe Bağlı Geliştirmeler

- En yüksek skor yerel bir dosyada saklanır (`HighScoreStore`).
- Skor arttıkça oyun hızı kademeli olarak artar.
- Üç zorluk seviyesi (`DifficultyLevel`): Kolay, Normal, Zor. Seviye; başlangıç hızını,
  engel boşluğunu ve skora bağlı hız artışını belirler.
- Ses efektleri (`SoundEffects`): engel geçildiğinde ince bir zil, oyun bittiğinde yumuşak
  alçalan notalar, yeni rekorda yükselen bir arpej çalar; **M** tuşu ile kapatılabilir.
  Sesler `ToneSynth` sınıfında kod ile (sinüs dalgası + harmonikler) bellekte WAV olarak üretilir.

### Görünüm

- Tüm çizim `GameRenderer` sınıfında, GDI+ ile yapılır (harici görsel dosyası kullanılmaz).
- Gökyüzü renk geçişi, güneş, bulutlar ve iki katman tepe farklı hızlarda kayar (parallax).
- Borular gölgeli gövde ve geniş ağız kısmıyla, zemin ise kayan çizgilerle çizilir.
- Kuş kanat çırpar ve hızına göre eğilir: yükselirken yukarı, düşerken aşağı bakar.
- Başlangıç ekranında zorluk seçimi, oyun sonunda skora göre bronz / gümüş / altın madalya gösterilir.
- **Gece modu (N):** yanıp sönen yıldızlar, hilal ay, pencereleri ışıklı gökdelen siluetleri;
  borular neon ışıklı tüplere, zemin neon çizgili bir yola dönüşür. Kartlar da koyu temaya geçer.

## Proje Yapısı

```
YMH219-FlappyBird/
├── Program.cs              # Uygulamanın giriş noktası
├── GameForm.cs             # Oyun döngüsü, giriş ve skor
├── GameRenderer.cs         # Sahnenin çizimi (arka plan, borular, kuş, kartlar)
├── GameForm.Designer.cs    # Form ve Timer ayarları
├── Bird.cs                 # Oyuncu (kuş) sınıfı
├── Pipe.cs                 # Engel (boru çifti) sınıfı
├── GameState.cs            # Oyun durumu enum'u
├── DifficultyLevel.cs      # Zorluk seviyeleri (Kolay/Normal/Zor)
├── SoundEffects.cs         # Ses efektleri
├── ToneSynth.cs            # Zil tınısında seslerin kodla üretilmesi (WAV)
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
| `ToneSynth` | Notalardan yumuşak zil tınısında WAV sesi üretir |
| `GameRenderer` | Sahnenin çizimi: arka plan, borular, zemin, kuş animasyonu, skor ve kartlar |
| `GameForm` | Oyun döngüsü, giriş ve skor yönetimi; çizimi `GameRenderer`'a bırakır |

## Ekran Görüntüleri

| Başlangıç ekranı | Oyun ekranı | Oyun bitti |
|---|---|---|
| ![Başlangıç ekranı](screenshots/baslangic.png) | ![Oyun ekranı](screenshots/oyun.png) | ![Oyun bitti](screenshots/gameover.png) |

| Gece modu – başlangıç | Gece modu – oyun |
|---|---|
| ![Gece modu başlangıç](screenshots/gece-baslangic.png) | ![Gece modu oyun](screenshots/gece.png) |

## Bilinen Sınırlamalar ve Geliştirme Notları

- Form sabit boyutludur (480×640); yeniden boyutlandırma desteklenmez.
- Sesler `SoundPlayer` ile çalındığı için aynı anda yalnızca bir efekt duyulur.
- En yüksek skor tüm zorluk seviyeleri için ortak tutulur.

## Öğrenci Bilgileri

- **Ad Soyad:** Muhammet Sefa Kozan
- **Öğrenci No:** 250541057
