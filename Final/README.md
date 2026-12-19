# Final: Öğrenci Başarı Tahmin Sistemi

Bu uygulama, bir öğrencinin çalışma alışkanlıklarına bakarak final sınavından kaç alacağını tahmin eden bir web uygulamasıdır. Kullanıcı kaydırıcılarla öğrencinin bilgilerini girer; ML.NET ile eğitilen model final notunu, dönem ortalamasını, harf notunu ve öğrencinin dersi geçip geçmeyeceğini anında gösterir. Uygulama ayrıca öğrencinin notunu en çok hangi değişikliğin yükselteceğini hesaplar ve modelin kararını hangi faktörlere göre verdiğini grafikle açıklar.

Sistem Analizi dersinin final ödevi olarak hazırlanmıştır.

![Uygulamanın genel görünümü](gorseller/genel-gorunum.png)

## İçindekiler

- [Özellikler](#özellikler)
- [Kullanılan teknolojiler](#kullanılan-teknolojiler)
- [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
- [Proje yapısı](#proje-yapısı)
- [Veri seti](#veri-seti)
- [Uygulama nasıl çalışıyor?](#uygulama-nasıl-çalışıyor)
- [Sonuçlar](#sonuçlar)
- [API](#api)
- [Ekran görüntüleri](#ekran-görüntüleri)
- [Sınırlamalar](#sınırlamalar)

## Özellikler

- **Anlık tahmin:** Kaydırıcı her hareket ettiğinde model yeniden tahmin yapar. Sayfayı yenilemeye veya butona basmaya gerek yoktur.
- **Geçti / kaldı sonucu:** Tahmin edilen final notu, vize notuyla birleştirilerek dönem ortalaması ve harf notu hesaplanır.
- **Öneriler:** "Haftada 5 saat daha çalışırsan", "Günde 7,5 saat uyursan" gibi değişiklikler modele tek tek sorulur. Notu en çok yükselten değişiklik en üstte gösterilir.
- **Algoritma karşılaştırması:** Üç farklı regresyon algoritması aynı veriyle eğitilir, en başarılı olanı otomatik seçilir.
- **Faktör etkisi grafiği:** Hangi bilginin (çalışma saati, vize notu, uyku...) tahmine ne kadar etki ettiği gösterilir.
- **İsabet grafiği:** Modelin eğitimde hiç görmediği öğrencilerde yaptığı tahminler gerçek notlarla karşılaştırılır.
- **Hazır örnekler:** "Çalışkan", "Ortalama" ve "Riskli" butonlarıyla tek tıkla örnek öğrenci yüklenir.
- **İnternetsiz çalışma:** Yazı tipleri dahil her şey projenin içindedir. Uygulama internet bağlantısı olmadan da çalışır.
- **Telefon uyumlu:** Sayfa dar ekranlarda tek sütuna geçer.

## Kullanılan teknolojiler

| Teknoloji | Sürüm | Ne için kullanıldı |
|---|---|---|
| .NET | 7.0 (daha yeni sürümlerde de çalışır) | Uygulamanın çalıştığı platform |
| ASP.NET Core Minimal API | 7.0 | Web sunucusu ve tahmin servisi |
| ML.NET (`Microsoft.ML`) | 5.0.0 | Veri yükleme, model eğitimi ve tahmin |
| ML.NET FastTree (`Microsoft.ML.FastTree`) | 5.0.0 | FastTree ve FastForest algoritmaları |
| HTML, CSS, JavaScript | - | Arayüz (ek kütüphane kullanılmadı) |

Grafikler hazır bir kütüphane yerine doğrudan SVG ve CSS ile çizilmiştir.

## Kurulum ve çalıştırma

Bilgisayarda [.NET SDK](https://dotnet.microsoft.com/download) 7.0 veya daha yeni bir sürümü kurulu olmalıdır. Kurulu sürümü görmek için:

```
dotnet --list-sdks
```

### Komut satırından

Depo ana klasöründe:

```
dotnet run --project Final/OgrenciBasariTahmini
```

Program önce üç modeli eğitir (birkaç saniye sürer), ardından tarayıcıda `http://localhost:5050` adresini otomatik açar. Tarayıcı açılmazsa adres elle yazılabilir. Programı kapatmak için komut satırında `Ctrl + C` tuşlarına basılır.

Konsolda şuna benzer bir çıktı görünür:

```
SDCA (Doğrusal Regresyon) eğitiliyor...
FastTree (Karar Ağaçları) eğitiliyor...
FastForest (Rastgele Orman) eğitiliyor...
Seçilen model: FastTree (Karar Ağaçları) (R² = 0,789)
Uygulama hazır: http://localhost:5050
```

### Visual Studio ile

1. `Final/OgrenciBasariTahmini/OgrenciBasariTahmini.csproj` dosyası açılır.
2. `F5` tuşuna basılır.

İlk çalıştırmada NuGet paketleri indirilir. Paketler depo ana klasöründeki `nuget.config` ayarı sayesinde bilgisayarın C sürücüsü yerine depo içindeki `packages` klasörüne iner.

## Proje yapısı

```
Final/
├── README.md                       Bu dosya
├── gorseller/                      README'deki ekran görüntüleri
└── OgrenciBasariTahmini/
    ├── OgrenciBasariTahmini.csproj Proje ayarları ve NuGet paketleri
    ├── Program.cs                  Web sunucusunu başlatır, API adreslerini tanımlar
    ├── TahminServisi.cs            ML.NET ile eğitim, değerlendirme ve tahmin
    ├── Modeller.cs                 Veri sınıfları
    ├── Data/
    │   └── ogrenciler.csv          2000 öğrencilik veri seti
    └── wwwroot/
        ├── index.html              Sayfanın yapısı
        ├── stil.css                Görünüm
        ├── uygulama.js             Kaydırıcılar, API çağrıları, grafikler
        └── fonts/                  Gömülü yazı tipleri (IBM Plex Sans, Caveat)
```

**Program.cs** uygulamanın başlangıç noktasıdır. Web sunucusunu `http://localhost:5050` adresinde başlatır, `TahminServisi` nesnesini oluşturur (model bu sırada eğitilir), `wwwroot` klasöründeki sayfayı sunar ve iki API adresini tanımlar.

**TahminServisi.cs** makine öğrenmesinin yapıldığı dosyadır. Veriyi yükler, üç algoritmayı eğitip karşılaştırır, en iyisini seçer, faktör etkilerini hesaplar ve gelen her istek için tahmin yapar.

**Modeller.cs** içinde `Ogrenci` (CSV'deki bir satır), `FinalTahmini` (modelin çıktısı) ve API'nin döndürdüğü sonuç sınıfları bulunur.

**uygulama.js** kaydırıcıları oluşturur, her değişiklikte `/api/tahmin` adresine istek atar, önerileri hesaplar ve grafikleri SVG olarak çizer.

## Veri seti

`Data/ogrenciler.csv` dosyasında 2000 öğrenci kaydı vardır. Her satırda öğrencinin altı bilgisi ve final notu bulunur.

| Sütun | Açıklama | Aralık |
|---|---|---|
| `HaftalikCalismaSaati` | Öğrencinin bu derse haftada kaç saat çalıştığı | 0 - 30 |
| `DevamsizlikYuzdesi` | Derslerin yüzde kaçına gelmediği | 0 - 40 |
| `VizeNotu` | Vize sınavı notu | 0 - 100 |
| `OdevOrtalamasi` | Ödev notlarının ortalaması | 0 - 100 |
| `UykuSaati` | Günlük ortalama uyku süresi | 4 - 10 |
| `GunlukSosyalMedya` | Günde sosyal medyada geçirilen saat | 0 - 10 |
| `FinalNotu` | Tahmin edilmek istenen değer (etiket) | 0 - 100 |

Örnek satırlar:

```
HaftalikCalismaSaati,DevamsizlikYuzdesi,VizeNotu,OdevOrtalamasi,UykuSaati,GunlukSosyalMedya,FinalNotu
7.4,5,50,52,6.7,3.3,49
6.1,12,26,36,4.8,2.3,14
```

Gerçek öğrenci notları kişisel veri olduğu için bu çalışmada kullanılmamıştır. Veri seti eğitim amacıyla oluşturulmuştur, ancak gerçek hayata benzemesi için şu kurallarla üretilmiştir:

- Çok çalışan öğrencilerin vize ve ödev notları da genellikle yüksektir (bilgiler birbiriyle ilişkilidir).
- Çalışma saati, vize notu ve ödevler final notunu yükseltir; devamsızlık ve sosyal medya düşürür.
- Uykunun etkisi düz bir çizgi değildir: 7-8 saat en iyisidir, çok az veya çok fazla uyumak notu düşürür.
- Her öğrencinin notuna rastgele bir şans payı eklenmiştir. Bu yüzden aynı bilgilere sahip iki öğrenci farklı not alabilir ve hiçbir model %100 doğru tahmin yapamaz.

Veri setindeki öğrencilerin final ortalaması yaklaşık 53'tür ve yaklaşık yarısı dersi geçmektedir.

## Uygulama nasıl çalışıyor?

### 1. Verinin yüklenmesi ve bölünmesi

CSV dosyası `Ogrenci` sınıfı kullanılarak ML.NET'in veri yapısı olan `IDataView`'e yüklenir. Verinin %80'i modeli eğitmek, %20'si modeli test etmek için ayrılır. Test verisi eğitimde hiç kullanılmaz; böylece modelin daha önce görmediği öğrencilerde ne kadar başarılı olduğu ölçülür.

```csharp
var veri = ml.Data.LoadFromTextFile<Ogrenci>(veriYolu, separatorChar: ',', hasHeader: true);
var bolum = ml.Data.TrainTestSplit(veri, testFraction: 0.2);
```

`Ogrenci` sınıfında `[LoadColumn(n)]` hangi sütunun hangi özelliğe yükleneceğini, `[ColumnName("Label")]` ise tahmin edilecek değerin `FinalNotu` olduğunu belirtir.

### 2. Verinin hazırlanması

Algoritmalar tek bir sayı dizisiyle çalışır. `Concatenate` altı bilgiyi `Features` adlı tek bir sütunda birleştirir. `NormalizeMinMax` ise tüm değerleri 0 ile 1 arasına getirir. Bu adım olmadan 0-100 arasındaki vize notu, 4-10 arasındaki uyku süresinden sırf sayısı büyük olduğu için daha önemli görünebilirdi.

```csharp
var hazirlik = ml.Transforms.Concatenate("Features", Faktorler.Keys.ToArray())
    .Append(ml.Transforms.NormalizeMinMax("Features"));
```

### 3. Üç algoritmanın eğitilmesi ve en iyisinin seçilmesi

Final notu bir sayı olduğu için bu bir **regresyon** problemidir. Üç regresyon algoritması aynı hazırlık adımıyla eğitilir:

| Algoritma | Nasıl çalışır? |
|---|---|
| SDCA | Her faktöre bir ağırlık verir ve notu bu ağırlıklarla toplayarak hesaplar (doğrusal model). Hızlıdır ama "7-8 saat uyku en iyisi" gibi eğri ilişkileri öğrenemez. |
| FastTree | Art arda yüzlerce küçük karar ağacı kurar. Her yeni ağaç, öncekilerin hatalarını düzeltmeye çalışır (gradient boosting). |
| FastForest | Birbirinden bağımsız çok sayıda karar ağacı kurar ve sonuçlarının ortalamasını alır (random forest). |

```csharp
foreach (var (ad, algoritma) in algoritmalar)
{
    var model = hazirlik.Append(algoritma).Fit(bolum.TrainSet);
    var metrik = ml.Regression.Evaluate(model.Transform(bolum.TestSet));
    sonuclar.Add((ad, metrik.RSquared, metrik.MeanAbsoluteError, model));
}
var enIyi = sonuclar.OrderByDescending(s => s.R2).First();
```

Modeller iki ölçüyle karşılaştırılır:

- **R² (belirtme katsayısı):** Modelin final notlarındaki farklılığın ne kadarını açıklayabildiğini gösterir. 1'e ne kadar yakınsa o kadar iyidir.
- **Ortalama hata (MAE):** Modelin tahminlerinin gerçek nottan ortalama kaç puan saptığıdır.

R² değeri en yüksek model seçilir, `ogrenci-modeli.zip` olarak kaydedilir ve tahminler için kullanılır.

### 4. Faktör etkilerinin hesaplanması

Modelin kararını neye göre verdiğini anlamak için ML.NET'in **Permutation Feature Importance** (PFI) yöntemi kullanılır. Yöntem şöyle çalışır: test verisinde bir faktörün değerleri öğrenciler arasında rastgele karıştırılır ve modelin başarısının ne kadar düştüğüne bakılır. Bir faktör karıştırıldığında model çok kötüleşiyorsa, model o faktöre çok güveniyor demektir.

```csharp
var etkiler = ml.Regression.PermutationFeatureImportance(sonAdim, testSonucu, permutationCount: 5);
```

Karıştırma işlemi her faktör için 5 kez tekrarlanır ve ortalaması alınır.

### 5. Tahmin ve öneriler

Kaydırıcılar her değiştiğinde tarayıcı `/api/tahmin` adresine öğrencinin bilgilerini gönderir. Sunucu final notunu tahmin eder, sonra dönem ortalamasını ve harf notunu hesaplar:

```
Dönem ortalaması = Vize × 0,40 + Final × 0,60
50 ve üzeri: geçti
```

| Ortalama | 90+ | 80-89 | 70-79 | 65-69 | 60-64 | 55-59 | 50-54 | 0-49 |
|---|---|---|---|---|---|---|---|---|
| Harf notu | AA | BA | BB | CB | CC | DC | DD | FF |

Bu oranlar ve harf aralıkları örnek olarak seçilmiştir; okuldan okula değişebilir.

Öneriler için tarayıcı aynı öğrencinin bilgilerini birkaç değişiklikle tekrar modele sorar (örneğin çalışma saati 5 artırılmış hâli). Final notunu en az 1 puan yükselten değişiklikler, kazanca göre sıralanarak gösterilir. Vize notu geçmişte kaldığı için öneriler arasında yer almaz.

`PredictionEngine` aynı anda birden fazla istekte güvenli çalışmadığı için tahmin satırı `lock` ile korunmuştur.

## Sonuçlar

Test verisindeki 415 öğrenci üzerinde ölçülen sonuçlar:

| Algoritma | R² | Ortalama hata |
|---|---|---|
| SDCA (Doğrusal Regresyon) | 0,766 | ±6,5 puan |
| **FastTree (Karar Ağaçları)** | **0,789** | **±6,3 puan** |
| FastForest (Rastgele Orman) | 0,729 | ±7,1 puan |

FastTree en iyi sonucu vermiştir ve uygulamada bu model kullanılmaktadır. FastTree'nin SDCA'dan iyi olmasının ana sebebi uyku süresinin etkisidir: doğrusal bir model "uyku arttıkça not artar" veya "azalır" diye düşünebilir, karar ağaçları ise "7-8 saat en iyisi" ilişkisini öğrenebilir.

Faktörlerin modele göre önem sırası:

| Faktör | Etki payı |
|---|---|
| Haftalık çalışma saati | %40 |
| Vize notu | %26 |
| Uyku süresi | %15 |
| Devamsızlık | %7 |
| Sosyal medya süresi | %6 |
| Ödev ortalaması | %6 |

Ödev ortalamasının etkisinin düşük çıkması dikkat çekicidir. Bunun sebebi ödev notunun çalışma saatiyle güçlü bir ilişkisinin olmasıdır: çok çalışan öğrencinin ödevleri de iyidir. Çalışma saati bilindiğinde ödev notu modele fazla yeni bilgi katmaz.

## API

Arayüz sunucuyla iki adres üzerinden konuşur. Bu adresler tarayıcı dışındaki programlardan da kullanılabilir.

### `GET /api/model`

Modelin bilgilerini döndürür: seçilen algoritma, eğitim ve test sayısı, algoritma karşılaştırması, faktör etkileri ve test verisindeki tahminler.

### `POST /api/tahmin`

Gönderilen öğrenci için tahmin yapar.

İstek:

```json
{
  "haftalikCalismaSaati": 18,
  "devamsizlikYuzdesi": 2,
  "vizeNotu": 78,
  "odevOrtalamasi": 90,
  "uykuSaati": 7.5,
  "gunlukSosyalMedya": 1.5
}
```

Cevap:

```json
{ "finalNotu": 92, "ortalama": 86.4, "harfNotu": "BA", "gecti": true }
```

## Ekran görüntüleri

**Riskli öğrenci:** Az çalışan, devamsızlığı yüksek ve az uyuyan bir öğrenci. Model dersten kalacağını tahmin ediyor ve en çok uykunun düzelmesinin işe yarayacağını gösteriyor.

![Riskli öğrenci örneği](gorseller/riskli-ogrenci.png)

**Çalışkan öğrenci:** Düzenli çalışan ve devamsızlığı az olan bir öğrenci.

![Çalışkan öğrenci örneği](gorseller/caliskan-ogrenci.png)

**Telefon görünümü:**

<img src="gorseller/mobil.png" alt="Telefon görünümü" width="300">

## Sınırlamalar

- Veri seti gerçek öğrencilerden değil, belirlenen kurallarla oluşturulmuştur. Model bu yüzden gerçek bir sınıfın notlarını değil, verideki kuralları öğrenmiştir.
- Model, veri setindeki aralıkların dışında (örneğin haftada 50 saat çalışma) güvenilir değildir. Kaydırıcılar bu yüzden veri setinin aralıklarıyla sınırlandırılmıştır.
- Karar ağacı modelleri basamaklı tahmin yapar. Kaydırıcı çok küçük adımlarla hareket ettirildiğinde not bazen hiç değişmeyebilir.
- Model her çalıştırmada yeniden eğitilir. Veri büyüdükçe bunun yerine `ogrenci-modeli.zip` dosyasının yüklenmesi daha uygun olur.

---

Hazırlayan: Emre Çanacık, 20261129602
