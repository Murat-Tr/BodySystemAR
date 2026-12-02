# BodySystemsAR — 3B model lisansları

Bu dosya sahnede kullanılan anatomik modellerin kaynağını, yazarını ve lisansını kaydeder.
Modeller eğitim amaçlı büyük ve küçük kan dolaşımı animasyonunda kullanılır.
Mavi renk yalnızca oksijence fakir kanın şematik gösterimidir; damar modelleri mavi boyanmamıştır.

## Kalp

- Dosya: `Assets/Models/Circulation/Source/heart.glb`
- Sahnedeki türetilmiş örgüler: sağ ve sol kulakçık, sağ ve sol karıncık, çıkan aort, aort yayı, göğüs aortu, akciğer atardamar gövdesi ve dalları, üst ve alt ana toplardamar, akciğer toplardamarları
- İndirme: https://medmigrant.com/wp-content/plugins/mcq-anatomy-pack/glb/heart.glb
- Lisans sayfası: https://medmigrant.com/sources-and-licenses/
- Model sayfası: https://medmigrant.com/anatomia-3d/?model=heart
- Yazar / uyarlayan: MedMigrant (Prospect-Med, Rafał Sójka), 2026
- Lisans: CC BY-SA 4.0 — https://creativecommons.org/licenses/by-sa/4.0/
- Dayanak: Z-Anatomy, Gauthier Kervyn (tasarım, 3B, anatomi) ve Marcin Zielinski (Blender betiği). Kaynak: https://github.com/Z-Anatomy/Models-of-human-anatomy — CC BY-SA 4.0
- Özgün veri: BodyParts3D, The Database Center for Life Science, Kousaku Okubo. Lisans: CC BY-SA 2.1 Japan — https://creativecommons.org/licenses/by-sa/2.1/jp/deed.en
- MedMigrant değişikliği: odacıklar, kapakçıklar, papiller kaslar ve kirişler Z-Anatomy örgüleri; aort, akciğer atardamarı, akciğer toplardamarları, vena cava ve koroner damarlar atlas eğrilerinden tüpler olarak kurulmuştur. Renkler ve sadeleştirme MedMigrant'a aittir.

## Akciğerler

- Dosya: `Assets/Models/Circulation/Source/resp.glb` içinden yalnızca `lung_r_sup`, `lung_r_mid`, `lung_r_inf`, `lung_l_sup`, `lung_l_inf`
- Sahnedeki türetilmiş örgüler: `LungRight.obj`, `LungLeft.obj`
- İndirme: https://medmigrant.com/wp-content/plugins/mcq-anatomy-pack/glb/resp.glb
- Lisans sayfası: https://medmigrant.com/sources-and-licenses/
- Yazar / uyarlayan: MedMigrant (Prospect-Med, Rafał Sójka). Akciğer lobları Z-Anatomy atlasından gelir.
- Lisans: CC BY-SA 4.0
- Aynı dayanak: Z-Anatomy (Gauthier Kervyn, CC BY-SA 4.0) ve BodyParts3D (Kousaku Okubo / DBCLS, CC BY-SA 2.1 Japan)

## Bu projedeki uyarlama

Kalp ve akciğer örgüleri meshopt sıkıştırmasından çözüldü, kalp yaklaşık 9 cm yüksekliğe ölçeklendi, akciğerler aynı ölçekle kendi merkezine alındı.
Koroner damarlar, kapakçık yaprakçıkları ve akciğer içi bronşlar 7. sınıf dolaşım modeline alınmadı; odacıklar ve ana damarlar ayrı yüzeyler olarak duruyor.
Sadeleştirme quadric hata ölçüsüyle yapıldı. Akciğer lobları ayrıca dış kabuk olarak yeniden örüldü ve yumuşatıldı. Izgara kümeleme kullanılmıyor.
Türetilmiş yüzeyler: her kulakçık 7 bin, her karıncık 8 bin, aort parçaları 2,8–3,2 bin, akciğer atardamarları 2,2–4,2 bin, ana toplardamarlar 1,6–2 bin, sağ akciğer 14 bin, sol akciğer 13 bin üçgen. Akciğerler voxel kabuk yerine doğrudan yüzey sadeleştirmesiyle üretildi.
Türetilmiş OBJ dosyaları CC BY-SA 4.0 ile paylaşılır. Uygulama kodu bu lisansın kapsamında değildir.

Atıf:

“Heart and lungs adapted from MedMigrant anatomy models (CC BY-SA 4.0), based on Z-Anatomy by Gauthier Kervyn (CC BY-SA 4.0) and BodyParts3D by The Database Center for Life Science / Kousaku Okubo (CC BY-SA 2.1 Japan).”

## Sindirim sistemi

- Dosya: `Assets/Models/Digestive/Source/gi.glb`
- İndirme: https://medmigrant.com/wp-content/plugins/mcq-anatomy-pack/glb/gi.glb
- Lisans sayfası: https://medmigrant.com/sources-and-licenses/
- Ayrıntılı değişiklik listesi: https://medmigrant.com/wp-content/plugins/mcq-platform/assets/anatomy/LICENSE-model.txt
- Yazar / uyarlayan: MedMigrant (Prospect-Med, Rafał Sójka), 2026
- Lisans: CC BY-SA 4.0 — https://creativecommons.org/licenses/by-sa/4.0/
- Mide, onikiparmak bağırsağı, karaciğer, safra kesesi ve pankreas: BodyParts3D, The Database Center for Life Science, Kousaku Okubo. Lisans: CC BY-SA 2.1 Japan
- Ağız, dil, diş etleri, yutak ve çeneler: Z-Anatomy atlası (Gauthier Kervyn, CC BY-SA 4.0), BodyParts3D dayanaklı
- Yemek borusu, ince bağırsak (jejunum ve ileum), kalın bağırsak ve rektum: MedMigrant’ın BodyParts3D ve Z-Anatomy merkez çizgileri boyunca kurduğu yüzeyler
- Bu sahnede kullanılan parçalar: ağız (çene, yumuşak doku, dişler), yutak, yemek borusu, mide, karaciğer, safra kesesi, pankreas, onikiparmak bağırsağı, jejunum, ileum, çekum, apendiks, çıkan, yatay, inen ve sigmoid kolon, rektum
- Dalak, zarlar, diyafram, pelvik taban ve kemik iskelet bu 7. sınıf modeline alınmadı
- Sadeleştirme quadric hata ölçüsüyle yapıldı; ızgara kümeleme kullanılmadı. Karaciğer, mide ve pankreasın açık çatlakları kapatılıp düzgün bir organ kabuğuna dönüştürüldü. Yüzey normal’leri OBJ içine yazıldı

Atıf:

“Digestive organs adapted from the MedMigrant digestive model gi.glb (CC BY-SA 4.0), based on Z-Anatomy by Gauthier Kervyn (CC BY-SA 4.0) and BodyParts3D by The Database Center for Life Science / Kousaku Okubo (CC BY-SA 2.1 Japan).”

## Solunum sistemi

- Dosya: `Assets/Models/Circulation/Source/resp.glb` (121. sayfa bu dosyadan türetilmiş ayrı yüzeyler kullanır; dolaşım sahnesindeki akciğer örgülerine dokunulmaz)
- Türetilmiş örgüler: `Assets/Models/Respiratory/` altında burun, yutak, gırtlak, dil kemiği, soluk borusu, sağ ve sol bronşlar, sağ ve sol akciğer, diyafram
- İndirme: https://medmigrant.com/wp-content/plugins/mcq-anatomy-pack/glb/resp.glb
- Lisans sayfası: https://medmigrant.com/sources-and-licenses/
- Ayrıntılı değişiklik listesi: https://medmigrant.com/wp-content/plugins/mcq-platform/assets/anatomy/LICENSE-model.txt
- Yazar / uyarlayan: MedMigrant (Prospect-Med, Rafał Sójka), 2026
- Lisans: CC BY-SA 4.0 — https://creativecommons.org/licenses/by-sa/4.0/
- Akciğer lobları, akciğer zarı kaynağı, gırtlak kıkırdakları ve dil kemiği: Z-Anatomy (Gauthier Kervyn, CC BY-SA 4.0), BodyParts3D dayanaklı
- Yutak ve diyafram: aynı paketteki sindirim modelinden alınan Z-Anatomy örgüleri
- Burun kemikleri ve kıkırdakları: kafatası modelindeki Z-Anatomy / MedMigrant burun kıkırdakları
- Soluk borusu ve bronşlar: MedMigrant’ın Z-Anatomy bronş eğrileri boyunca kurduğu düzgün tüpler
- Bu 7. sınıf modeline kalp, akciğer damarları, plevra, kaburga kasları, tiroit, timus ve lenf düğümleri alınmadı
- Sadeleştirme quadric hata ölçüsüyle yapıldı. Akciğer yüzeyleri ayrıca yumuşatıldı. Izgara kümeleme kullanılmadı

Atıf:

“Respiratory organs adapted from the MedMigrant respiratory model resp.glb (CC BY-SA 4.0), based on Z-Anatomy by Gauthier Kervyn (CC BY-SA 4.0) and BodyParts3D by The Database Center for Life Science / Kousaku Okubo (CC BY-SA 2.1 Japan).”

## Akciğer yapısı ve gaz değişimi

- Hedef: `bodyr2_122_lungstructure` (genişlik 0.165 m). Veritabanı dosyaları değiştirilmedi.
- Akciğerler, soluk borusu ve bronşlar: 121. sayfayla aynı türetilmiş yüzeyler, `Assets/Models/Respiratory/` altındaki `LungRight.obj`, `LungLeft.obj`, `Trachea.obj`, `BronchiRight.obj`, `BronchiLeft.obj`. Kaynak `Assets/Models/Circulation/Source/resp.glb`, CC BY-SA 4.0.
- Bronşçuklar, alveol kesesi, kılcal damar halkası ve alyuvar diskleri: bu sayfa için çizilmiş şematik öğretim yüzeyleri, `Assets/Models/LungStructure/`. Histolojik ölçekte değildir; gaz değişimini seçilebilir kılmak için büyütülmüştür. Üçüncü taraf örgü kopyası değildir.
- 95, 105 ve 121. sayfa sahnelerine ve örgü dosyalarına dokunulmadı.

Atıf:

“Lung surfaces, trachea and bronchi adapted from the MedMigrant respiratory model resp.glb (CC BY-SA 4.0), based on Z-Anatomy by Gauthier Kervyn (CC BY-SA 4.0) and BodyParts3D by The Database Center for Life Science / Kousaku Okubo (CC BY-SA 2.1 Japan). The magnified bronchiole, alveoli, capillary and red cells are original schematic teaching meshes.”

## Boşaltım sistemi

- Hedef: `bodyr2_132_urinary` (genişlik 0.171 m). Veritabanı dosyaları değiştirilmedi.
- Böbreklerin dış biçimi, üreterler, idrar kesesi, üretranın başlangıç bölümleri, böbrek atardamarları, böbrek toplardamarları, karın aortu ve alt ana toplardamar: `Assets/Models/Urinary/Source/uro.glb`. Kaynak MedMigrant idrar sistemi modeli, CC BY-SA 4.0. Böbrek, mesane ve damar eksenleri BodyParts3D (The Database Center for Life Science / Kousaku Okubo, CC BY-SA 2.1 Japan). Üreterler, üretra bölümleri ve damar yüzeyleri MedMigrant tarafından kurulmuştur. Kemik çerçevesi Z-Anatomy (Gauthier Kervyn, CC BY-SA 4.0).
- Bu 7. sınıf modeline prostat, penis, böbrek üstü bezleri, bel kasları ve böbreğin içindeki piramitler alınmadı. Üretra, sayfadaki kısa idrar kanalına uyacak şekilde mesanenin hemen altındaki bölümle sınırlandı.
- Büyütülmüş nefron (glomerulus, getiren ve götüren damar, kıvrımlı boru ve geri emilim yolu): bu sayfa için çizilmiş şematik öğretim yüzeyleri, `Assets/Models/Urinary/` altında `Afferent.obj`, `Efferent.obj`, `Tubule.obj`, `Glomerulus.obj`. Histolojik ölçekte değildir. Kanın tamamı idrara dönüşmez; süzüntüden yararlı maddeler kana döner.
- 95, 105, 121 ve 122. sayfa sahnelerine ve örgü dosyalarına dokunulmadı.

Atıf:

“Urinary organs adapted from the MedMigrant urinary model uro.glb (CC BY-SA 4.0). Kidney, bladder and vessel courses are based on BodyParts3D by The Database Center for Life Science / Kousaku Okubo (CC BY-SA 2.1 Japan); the skeleton frame is Z-Anatomy by Gauthier Kervyn (CC BY-SA 4.0). Ureters, the proximal urethra and the vessel surfaces were built by MedMigrant. The magnified nephron is an original schematic teaching mesh.”

## Damar sistemi

- Hedef: `body_104_bloodvessels` (genişlik 0.0467 m). Veritabanı dosyaları değiştirilmedi.
- Yarı saydam gövde, atardamar ağı, toplardamar ağı ve kalp odacıkları: MedMigrant tam vücut katmanları `body-skin.glb`, `body-art.glb`, `body-ven.glb` ve kalp odacıkları `body-org-m.glb`. İndirme: https://medmigrant.com/wp-content/plugins/mcq-anatomy-pack-3/glb/
- Lisans sayfası: https://medmigrant.com/sources-and-licenses/
- Ayrıntı: https://medmigrant.com/wp-content/plugins/mcq-platform/assets/anatomy/LICENSE-model.txt
- Lisans: CC BY-SA 4.0 — https://creativecommons.org/licenses/by-sa/4.0/
- Deri ve damar eğrileri: Z-Anatomy (Gauthier Kervyn, CC BY-SA 4.0). Kemikler ve organ dayanağı: BodyParts3D (The Database Center for Life Science / Kousaku Okubo, CC BY-SA 2.1 Japan). MedMigrant damar eğrilerini tüplere çevirip iskelet boyunca yerleştirmiş, gövde katmanlarını birleştirmiştir.
- Bu 7. sınıf modeline genital organ derisi, kıllar, tırnaklar, penis ve testis damarları, akciğer içi ince dallar ve böbrek içi ince damarlar alınmadı. Akciğer atardamarı gövdesi ve akciğer toplardamarları kalbin yanında durur.
- Kırmızı ve mavi, damar türünü değil kanın oksijen durumunu gösterir. Sistemik atardamarlar ve akciğer toplardamarları kırmızı, sistemik toplardamarlar ve akciğer atardamarı mavidir. Atardamar kanı kalpten uzaklaşır, toplardamar kanı kalbe döner.
- Büyütülmüş atardamar kesiti, kapakçıklı toplardamar ve kılcal damar yatağı bu sayfa için çizilmiş şematik öğretim yüzeyleridir (`ArteryCut.obj`, `VeinTube.obj`, `VeinCusp.obj`, `CapillaryBed.obj`). Histolojik ölçekte değildir. Kılcal damarda alyuvarların çoğu damarın içinde kalır; yalnızca küçük bir madde grubu dokuya geçer ve atıklar kana döner.
- 95, 105, 121, 122 ve 132. sayfa sahnelerine ve örgü dosyalarına dokunulmadı.

Atıf:

“Whole-body arteries, veins, skin and heart chambers adapted from MedMigrant body-art.glb, body-ven.glb, body-skin.glb and body-org-m.glb (CC BY-SA 4.0). Vessel courses and skin are based on Z-Anatomy by Gauthier Kervyn (CC BY-SA 4.0) and BodyParts3D by The Database Center for Life Science / Kousaku Okubo (CC BY-SA 2.1 Japan). The magnified artery, vein with valves and capillary bed are original schematic teaching meshes.”

## Kanın bileşenleri

- Hedef: `bodyr2_107_bloodcomponents` (genişlik 0.158 m). Veritabanı dosyaları değiştirilmedi.
- Bu sayfadaki tüp, plazma, alyuvar, akyuvar, çekirdek, trombosit, damar kesiti ve mikroorganizma örgüleri bu ders için çizilmiş büyütülmüş şematik öğretim modelleridir. Histolojik ölçekte değildir ve taranmış bir doku modeli değildir.
- Alyuvar bikonkav disktir. Akyuvar, içindeki loplu çekirdeği görünsün diye yarı saydamdır. Trombositler alyuvardan küçük ve kenarları düzensizdir.
- Damar hasarı temiz bir duvar açıklığı olarak gösterilir; kanama veya yara görüntüsü yoktur. Mikroorganizma dikenli veya korkutucu bir model değildir.
- 95, 104, 105, 121, 122 ve 132. sayfa sahnelerine ve örgü dosyalarına dokunulmadı.

Atıf:

“The blood-sample tube, plasma, red cells, white cell, nucleus, platelets, vessel sections and microorganism on page 107 are original enlarged schematic teaching meshes, not scanned tissue and not to histological scale.”

## Boşaltıma yardımcı organlar

- Hedef: `bodyr2_133_auxiliaryorgans` (genişlik 0.163 m). Veritabanı dosyaları değiştirilmedi.
- Deri katmanları, kıvrımlı ter bezi, ter kanalı, gözenekler, kıl kökü, kılcal damar ve ter damlaları bu sayfa için çizilmiş şematik öğretim yüzeyleridir (`Assets/Models/Auxiliary/`). Histolojik ölçekte değildir.
- Akciğerler, soluk borusu ve bronşlar: 121. sayfayla aynı türetilmiş yüzeyler, `Assets/Models/Respiratory/`. Kaynak MedMigrant `resp.glb`, CC BY-SA 4.0; Z-Anatomy ve BodyParts3D dayanaklıdır. Bu sayfadaki alveol kümesi 122. sayfadaki şematik `Alveolus.obj` örgüsünün küçültülmüş kopyasıdır. Kaynak örgü dosyaları değiştirilmedi.
- Kalın bağırsak, körbağırsak ve rektum: 95. sayfayla aynı türetilmiş yüzeyler, `Assets/Models/Digestive/` altında `Caecum.obj`, `AscendingColon.obj`, `TransverseColon.obj`, `DescendingColon.obj`, `SigmoidColon.obj`, `Rectum.obj`. Kaynak MedMigrant sindirim modeli, CC BY-SA 4.0. Kaynak örgü dosyaları değiştirilmedi.
- Bağırsaktaki kahverengi parçalar sindirilmemiş besin artıklarıdır. Terdeki su ve tuz ile soluk verirken çıkan karbondioksit ve su buharı metabolik boşaltımdır. Bu iki süreç aynı şey olarak gösterilmez.
- 95, 104, 105, 107, 121, 122 ve 132. sayfa sahnelerine ve örgü dosyalarına dokunulmadı.

Atıf:

“Skin layers, the coiled sweat gland, pores, hair follicle and capillaries on page 133 are original schematic teaching meshes. Lungs, trachea and bronchi are reused from the MedMigrant respiratory model resp.glb (CC BY-SA 4.0). The large intestine and rectum are reused from the MedMigrant digestive model (CC BY-SA 4.0). Both are based on Z-Anatomy by Gauthier Kervyn (CC BY-SA 4.0) and BodyParts3D by The Database Center for Life Science / Kousaku Okubo (CC BY-SA 2.1 Japan). The lumps in the intestine are undigested food, not metabolic waste.”

## Karaciğer ve pankreas

- Hedef: `bodyr2_145_liverpancreas` (genişlik 0.070 m). Veritabanı dosyaları değiştirilmedi.
- Karaciğer, safra kesesi, pankreas, mide ve onikiparmak bağırsağı 95. sayfadaki yüzeylerin kopyasıdır: `Assets/Models/Digestive/` altında `Liver.obj`, `Gallbladder.obj`, `Pancreas.obj`, `Stomach.obj`, `Duodenum.obj`. Kaynak MedMigrant sindirim modeli, CC BY-SA 4.0; Z-Anatomy ve BodyParts3D dayanaklıdır. Kaynak örgü dosyaları değiştirilmedi.
- Safra kanalı, pankreas kanalı ve yuvarlak damlacıklar bu sayfa için çizilmiş şematik öğretim yüzeyleridir (`Assets/Models/LiverPancreas/`). Histolojik ölçekte değildir.
- Yeşil akış safradır. Safra bir enzim değildir; yağın küçük damlacıklara ayrılması fizikseldir. Mavi akış pankreas öz suyudur. Turuncu, kırmızı ve krem parçacıklar karbonhidrat, protein ve yağların kimyasal sindirimine katılan şematik enzimlerdir. Her iki salgı da mideye değil onikiparmak bağırsağına gider.
- 95, 104, 105, 107, 121, 122, 132 ve 133. sayfa sahnelerine ve örgü dosyalarına dokunulmadı.

Atıf:

“The liver, gallbladder, pancreas, stomach and duodenum on page 145 are reused from the MedMigrant digestive model (CC BY-SA 4.0), based on Z-Anatomy by Gauthier Kervyn (CC BY-SA 4.0) and BodyParts3D by The Database Center for Life Science / Kousaku Okubo (CC BY-SA 2.1 Japan). The bile duct, pancreatic duct and round droplets are original schematic teaching meshes. Bile is not shown as an enzyme.”

## Sindirim sistemi sağlığı

- Hedef: `body_099_healthynutrition` (genişlik 0.0531 m). Veritabanı dosyaları değiştirilmedi.
- Mide, ağız, ince bağırsak ve kalın bağırsak parçaları 95. sayfadaki yüzeylerin kopyasıdır: `Assets/Models/Digestive/` altında `MouthJaws.obj`, `MouthTeeth.obj`, `Stomach.obj`, `Jejunum.obj`, `AscendingColon.obj`, `TransverseColon.obj`, `DescendingColon.obj`. Kaynak MedMigrant sindirim modeli, CC BY-SA 4.0; Z-Anatomy ve BodyParts3D dayanaklıdır. Kaynak örgü dosyaları değiştirilmedi.
- Elma, havuç, tam tahıllı ekmek, su bardağı, bağırsak kesiti, lif ve yuvarlak içerik parçaları bu sayfa için çizilmiş şematik öğretim yüzeyleridir (`Assets/Models/Nutrition/`). Fotoğraf gerçekliğinde değildir.
- Yeşil parçalar lifdir ve bağırsakta kalarak hareketi destekler; kana geçtiği gösterilmez. Mavi damlalar sudur. Açık kahverengi yuvarlaklar yumuşak içeriği, koyu ve yavaş ilerleyen yuvarlaklar yetersiz lif ve suyla sertleşmiş basitleştirilmiş içeriği temsil eder. Bu bir hastalık şeması değildir ve besinlerin bütün sindirim hastalıklarını önlediği gösterilmez.
- 95, 104, 105, 107, 121, 122, 132, 133 ve 145. sayfa sahnelerine ve örgü dosyalarına dokunulmadı.

Atıf:

“The mouth, stomach, small intestine and colon segments on page 99 are reused from the MedMigrant digestive model (CC BY-SA 4.0), based on Z-Anatomy by Gauthier Kervyn (CC BY-SA 4.0) and BodyParts3D by The Database Center for Life Science / Kousaku Okubo (CC BY-SA 2.1 Japan). The foods, water glass, intestine section and round contents are original schematic teaching meshes. Fiber is not shown entering the blood.”

