# ML.NET Örnekleri

Microsoft'un makine öğrenmesi kütüphanesi [ML.NET](https://dotnet.microsoft.com/en-us/apps/ai/ml-dotnet) üzerine hazırladığım vize ve final çalışmaları. ML.NET, makine öğrenmesi modellerini Python'a geçmeden doğrudan C# ile eğitip .NET uygulamalarında kullanmayı sağlar.

**Hazırlayan:** Emre Çanacık (20261129602)
Akdeniz Üniversitesi, Teknik Bilimler Meslek Yüksekokulu

## Final: Öğrenci Başarı Tahmin Sistemi

Öğrencinin çalışma saati, devamsızlığı, vize notu, ödevleri, uykusu ve sosyal medya kullanımına bakarak final notunu tahmin eden web uygulaması. Üç regresyon algoritmasını karşılaştırır, en iyisini seçer, hangi faktörün nota ne kadar etki ettiğini gösterir ve öğrencinin notunu neyin yükselteceğini önerir.

![Öğrenci Başarı Tahmin Sistemi](Final/gorseller/genel-gorunum.png)

Ayrıntılı açıklama, kurulum ve sonuçlar: **[Final/README.md](Final/README.md)**

```
dotnet run --project Final/OgrenciBasariTahmini
```

## Vize: ML.NET'e Giriş Örnekleri

ML.NET'in temel görevlerini tanıtan üç konsol uygulaması:

| Proje | Görev |
|---|---|
| Duygu Analizi | Ürün yorumunun olumlu mu olumsuz mu olduğunu bulma (ikili sınıflandırma) |
| Destek Talebi Sınıflandırma | Müşteri mesajını doğru departmana yönlendirme, yanlışlardan öğrenme (çok sınıflı sınıflandırma) |
| Müşteri Segmentasyonu | Müşterileri benzerliklerine göre gruplama (kümeleme) |


## Depo yapısı

```
├── Vize/                     Vize ödevi: 3 konsol uygulaması
│   ├── 01-DuyguAnalizi/
│   ├── 02-DestekTalebiSiniflandirma/
│   ├── 03-MusteriSegmentasyonu/
│   └── MLNetOrnekleri.sln
├── Final/                    Final ödevi: web uygulaması
│   └── OgrenciBasariTahmini/
└── nuget.config              Paketlerin depo içindeki packages klasörüne inmesini sağlar
```

## Gereksinimler

- .NET SDK 7.0 veya daha yeni bir sürüm (projeler `net7.0` hedefler, daha yeni sürümlerde de çalışır)
- ML.NET 5.0.0 (ilk çalıştırmada NuGet ile otomatik iner)
