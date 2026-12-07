# Solitarius — Bölüm Tasarımı (GameScene, L1–L4)

Mevcut oda kabukları (level01–04 FBX) olduğu gibi kalıyor. Değişiklikler, sahnedeki nesnelerin
(soket, küp, plaka, halka) yerini ve bağlantısını değiştirmekten ibaret. Yeni model gerekmiyor.

## Kodun koyduğu kurallar

Bunlar tasarımın dayandığı gerçek kurallar (Gun.cs, KeyHole.cs, PressurePlate.cs, HoverPower.cs):

| # | Kural | Sonucu |
|---|---|---|
| K1 | Soket tek anahtar tutar. Anahtar çıkınca soketin beslediği şey (kapı/halka) kapanır. | Anahtar bir "güç". Bir yerden alınca orası söner. |
| K2 | Anahtar, boş sokete 5 m içinden nişan alınca atılır. Iska geçerse yere düşer, yerden alınabilir. | Sıkışma yok. |
| K3 | Plaka sürekli ağırlık ister: oyuncu ya da küp. | Kapı plakadan uzaksa küp şart. |
| K4 | Küp tutarken ışınlanılamaz (silah kırmızı). Anahtar tutarken ışınlanılabilir. | Anahtar ışınlanmayla taşınır, küp taşınmaz. |
| K5 | Işınlanma: açık renkli duvara ateş, vurulan noktanın 1.5 m önünde belirirsin, sonra düşersin. | Duvarın herhangi bir yüksekliğine çıkılabilir. |
| K6 | Halka sadece bağlı soketler doluysa fırlatır. | |
| — | Düşme hasarı yok. | Yüksekten inmek serbest. |

Işınlanabilir duvarlar: L3'te kuzey duvarın batı parçası (yüksek blok A'nın üstü). L4'te ara duvarın güney yüzü,
kapalı odanın kuzey ve doğu duvarları.

## Tasarım ilkesi

Her bölüm tek bir yeni fikir öğretir ve bir "aha" anı bırakır. Yeni mekanik önce tek başına, risksiz
gösterilir, sonra öncekilerle birleşir. Geri dönüp aynı yolu tekrar yürümek bulmaca değil, dolgu. Bu yüzden kaçınılır.

---

## L1 — Anahtar

**Öğretir:** Anahtar bir soketten alınır, başka sokete takılır.

- Uzak soket (doğu duvarı) dolu, kapı yanındaki soket boş. **Senin tasarımın, aynen kalıyor.**
- Aha: "Bu top taşınabiliyor."

Değişiklik yok.

## L2 — Ağırlık

**Öğretir:** Plaka ancak üstünde ağırlık durdukça kapıyı açık tutar.

1. Alçak bloğun arkasındaki koridorda plaka batı ucunda, kapı doğu ucunda (13 m). Oyuncu bloğun
   batı ucundan dolaşırken plakaya doğal olarak basar. Koridor boyunca kapı açılır. İnince kapanır.
2. Aha: "Benim yerime basacak bir şey lazım." Küp bloğun kuzeyinde, girişten görünür yerde (-6, -20).
   Bloğun batı ucundan dolaştırılıp plakaya taşınır.

Değişiklik: küp plakanın dibinden alındı (yapıldı).

## L3 — Işınlanma

**Öğretir:** Açık renkli duvara ateş edip yükseğe çıkmak. Sonra öncekilerle birleştirmek.

1. Girişte oyuncu, yüksek blok A'nın (5 m) üstünde parlayan anahtarı ve arkasındaki açık renkli duvarı görür.
   Zıplayarak çıkılamaz.
2. Aha: duvara ateş edince blok A'nın üstüne düşer. Anahtarı alır, aşağı atlar (hasar yok).
3. Kapı iki şey ister: kapı yanındaki sokete anahtar ve plakada küp. Küp odanın ortasında (10, -24).

Senin akışın aynen kalıyor. Eklenecek tek şey **nişangâh geri bildirimi**: Nişangâh, açık renkli
duvara bakınca yeşile dönmeli. Şu an sadece tutulabilir nesnede maviye dönüyor. Işınlanabilir yüzeyi
anlatan tek ipucu duvarın rengi, bu yüzden oyuncu takılabilir (Gun.cs'de küçük bir değişiklik).

## L4 — Hepsi bir arada (yeniden düzenlenmiş)

**Mevcut akışın sorunu:**
- Oyuncu halkayla iki kez yukarı çıkıyor ve aynı yolu iki kez yürüyor:
  kapalı oda → kule → aşağı → halka → çatı → aşağı → tekrar halka → kapı.
- Halkayı besleyen soket halkanın yanında değil, 13 m yüksekteki kulenin tepesinde. Neden-sonuç ilişkisi okunmuyor.

**Öneri: iki anahtar, tek halka yolculuğu.**

1. **Güney kısım:** Kulenin tepesindeki soket artık **dolu** (anahtar B). Oyuncu ara duvara ateş ederek
   kulenin tepesine çıkar, anahtarı alır, aşağı atlar. L3'teki ışınlanmanın daha yüksek tekrarı.
2. **Kuzey kısım:** Halkanın hemen yanında (ara duvarın kuzey yüzünde) **boş bir soket** durur. Boş soket
   ve sönük halka yan yana olunca ne gerektiği belli olur. Anahtar B buraya takılır, halka yanar.
3. Küp plakaya konur (küp (14, 18)'de), kapalı oda açılır. İçerideki soketten anahtar A alınır.
4. Aha: **anahtarı elinde tutarak** halkaya bas. Halka anahtarla birlikte yukarı fırlatır.
   Yürüme yolunda kapı yanındaki sokete takılır, kapı açılır, çıkış.

Sıra serbest: oyuncu önce kapalı odayı da çözebilir. İki anahtar birbirinin yerine geçer.
Sıkışma yok: ıska geçen anahtar yerde kalır.

**Bu düzenlemeyle kaybolan:** Yürüme yolundan kapalı odanın çatısına ışınlanma anı.
O anın ödülü ikinci halka yolculuğu ve geri dönüştü. Çatı boş kalır.

**Sahne değişiklikleri:**

| Nesne | Şimdi | Olacak |
|---|---|---|
| BallSocket (7), kule tepesi | boş, halkaya bağlı | dolu, bağlantısız (anahtar B) |
| BallSocket (5), çatı | dolu | halkanın yanına taşınır (ara duvar kuzey yüzü, ~(8, 1.6, 10.4)), boş, Hover (1)'e bağlı |
| Hover (1) | (7)'ye bağlı | (5)'e bağlı |
| BallSocket (6), kapalı oda | dolu | aynı (anahtar A) |
| BallSocket (4), son kapı | boş | aynı |

## Genel

- **Tutorial sahnesi:** Build listesinden çıkarıldı (dosya projede duruyor). L1–L3 mekanikleri zaten öğretiyor;
  her odaya ilk girişte bir kontrol ipucu çıkıyor.
- **Başlık ekranı:** Ayrı menü sahnesi yok. GameScene açılışta oyuncunun kamerasıyla L1'i yukarıdan gösteriyor
  (`TitleScreen`); Play kamerayı oyuncunun gözüne indirip kontrolü veriyor. Açı otomatik bulunuyor, istenirse
  `TitleScreen > Shot Override` alanına bir boş obje verilerek elle seçilebilir.
- **L1'deki küp:** Kasaların yanında amaçsız duruyor. Zararsız, oyuncuya "al" tuşunu denetiyor. Kalabilir.

## Görsel dil ve mekân

**Yer:** Bir gaz devinin yörüngesinde, terk edilmiş bir test istasyonu. Oyuncu odaları tek tek yeniden besleyerek ilerliyor.

- **Güç kırmızı.** Bu renk sanatçının kablolarından ve plaka düğmesinden geliyor. Her bölümde zemine modellenmiş kırmızı kablo var:
  - Kaynağı kapalıyken kablo sönük yanıyor, böylece plakadan kapıya giden çizgi önceden okunuyor.
  - Kaynak açılınca kablo parlıyor.
  - Kapısının hemen yanındaki soketlerin kablosu yok; açılınca soketten kapıya ya da halkaya bir kıvılcım atlıyor.
  - Hepsi `PowerLinks` nesnesinde. Kablo ve kaynak eşleşmesi:

    | Kablo | Kaynak | Hedef |
    |---|---|---|
    | L2 | plaka | kapı |
    | L3 | plaka | kapı |
    | L4 Connector02 | plaka | iç oda kapısı |
    | L4 Connector | halka soketi BallSocket (5) | — |

  - L4 Connector kablosu modelde halkadan kule soketine gidiyor, ama tasarım değişikliğinden beri halkayı yanındaki soket besliyor. Kablo bu yüzden halkanın gücünü gösteriyor.
- **Işık odayı anlatıyor.** `Station` nesnesi her odaya tavan panelleri ve aşağı bakan spot lambalar kuruyor:
  - Odanın kapısı ya da halkası henüz hiç beslenmediyse lambaların yarısı sönük, kalanı soğuk ve kısık acil durum ışığında.
  - Her biri ilk kez beslendiğinde lambalar bir basamak yükselip ılık beyaza dönüyor (floresan titremesiyle). Çözülmüş oda aydınlık kalıyor.
  - Yüksek odalarda (L3, L4) duvarlarda birkaç metrede bir dikey ışık kaburgaları ve duvarların tepesinde tavan kenarı boyunca bir ışık şeridi var. Oda beslenene kadar sönükler; ilk güçle yanıp odanın yüksekliğini ve şeklini ortaya çıkarıyorlar. Kapıların, düz olmayan duvarların ve iç odaların çatısının altına konmuyorlar. L4 ara duvarla ikiye bölündüğü için iki parça olarak taranıyor (`Station > Rooms > Level 4 > Trim`), böylece ara duvar da ışık alıyor. Ayarlar `Station > Tall rooms`.
  - Oda kutuları sahnede `Station` seçilince sarı çizgilerle görünüyor.
- **Tabelalar:** `Signs` nesnesi oyun başında kapıların çevresine işaret kuruyor:
  - Her kapının iki yüzünün üstünde ışıklı bir plaka var. Plaka kapının öbür tarafındaki odayı gösteriyor ("02 WEIGHT"). Son kapıda yalnızca "EXIT" yazıyor.
  - Plakanın üstündeki ince çizgi, kapıda güç yokken kırmızı, kapı açılınca yeşil.
  - Kapıdan geçince odanın numarası zemine boyalı (aşınmış boya). Numara, odanın çıkış kapısına bakan oyuncu için düz okunuyor. Eşiğin iki yanında sarı-siyah tehlike şeridi var.
  - Her sektörün kendi rengi var: 01 mavi, 02 turuncu, 03 mor, 04 ve 04-B pembe. Renk plakanın numara bloğunda, zemin numarasında ve odanın duvarlarını bel hizasında dolaşan boya bandında görünüyor. Band kapıların, soketlerin ve açıklıkların önünde kesiliyor.
  - Renkler hem dokuda (`signs.py` ile üretildi) hem `Signs > Sectors` listesinde. Birini değiştirirsen ötekini de değiştir.
  - Kapının yönü ve plakalar bileşende seçiliyor. Yerleşim kapının kendi boyutundan ve çevresindeki duvar ile zeminden hesaplanıyor, kapı taşınırsa tabelalar da gidiyor.
  - Hepsi tek dokudan geliyor: `Materials/Station/SignAtlas.png`. Doku bir Python betiğiyle üretildi (DejaVu Sans Condensed Bold, serbest lisans).
- **Tavan şeritleri:** Tavanı 10 m'yi geçen odalarda (L4 ve 04-B deposu) tavan, tavan lambalarıyla aynı biçimde şeritlerle dizili.
  - Şeritler aynı boy, en ve yönde. Satırlar arası 5 m, şeritler arası 4 m. Gerçek lambalar bu dizinin içine denk geliyor.
  - Işık vermiyorlar, lambalardan sönük parlıyorlar (`Ceiling Glow` 0.2).
  - Güç gelmemişken yarısı soğuk ve kısık yanıyor. Oda çözülünce hepsi sıcak beyaza dönüyor.
  - Lambaların yerini ve içerideki alçak yapıların (depo çatısı gibi) üstünü atlıyor.
  - Ayarlar `Station` üzerinde: `Tall Ceiling`, `Ceiling Row Gap`, `Ceiling Strip Gap`, `Ceiling Glow`.
- **Eşyalar:** `Props` nesnesi oyun başında odalara istasyon donanımı koyuyor; amaç ölçek vermek ve odaların bir işe yaradığını hissettirmek:
  - Köşelerde tank grupları, iskelet raflar, moloz kasaları (dört kalıptan biri, `Seed` ile değişir).
  - Duvar boyunca tavana kadar çıkan boru hatları (halka bağlantılı, tavanda flanşlı).
  - Her odada bir çalışma yeri: konsol, sandalye ve duvarda ekran.
  - Yalnızca düz ve boş zemine, düz duvara konuyor. Soket, plaka, halka, kapı, küp ve oyuncunun başlangıcına `Keep Clear` (3.2 m) mesafeden yaklaşmıyor. Işınlanma duvarlarına boru ve konsol konmuyor.
  - Modeller Kenney Space Station Kit (CC0, kenney.nl). Projede yalnızca kullanılan 17 model var (`Resources/Props`). Renk dokusu istasyonun tonlarına yeniden boyandı (`Materials/Station/PropsColormap.png`): donanım gri, vurgular kapı sarısı, kırmızı güç rengi olarak kaldı.
  - Boyut `Kit Scale` (2.2: kitin 1 birimi 2.2 m). Modeller ters bakıyorsa `Model Front` 180 yapılır.
- **Dışarısı:** Gökyüzü `Materials/Station/SpaceSky` (üretilmiş, 4096×2048). L1 penceresinden batıya bakınca gaz devinin ufku görünüyor. Gezegen yanlış yöndeyse materyaldeki `Rotation` ile çevrilebilir.
- **Hava:** Hafif koyu mavi sis ve üç tonlu ambiyans. Uzak duvarlar biraz koyulaşıyor, büyük L4 salonu derinlik kazanıyor. Değerler `Station` bileşeninde.
- **Malzeme:** Zemin, duvar, ışınlanma duvarı, köşe, yol ve ızgara shader graph'larında Metallic 1'di. Tamamen metal yüzey ışık almadığı için odalar yalnızca varsayılan gökyüzünün yansımasıyla düz bir şekilde aydınlanıyordu. Metallic 0.15'e indi; ışık ve gölge artık yüzeye işliyor. Kapı, kapı çerçevesi, düğme çerçevesi ve silah metal kaldı.
