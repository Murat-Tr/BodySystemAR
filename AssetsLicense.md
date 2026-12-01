# BodySystemsAR — 3B model lisansları

Bu dosya sahnede kullanılan anatomik modellerin kaynağını, yazarını ve lisansını kaydeder.
Modeller eğitim amaçlı büyük ve küçük kan dolaşımı animasyonunda kullanılır.
Mavi renk yalnızca oksijence fakir kanın şematik gösterimidir; damar modelleri mavi boyanmamıştır.

## Kalp

- Dosya: `Assets/Models/Circulation/Source/heart.glb`
- Sahnedeki türetilmiş örgüler: `HeartAtria.obj`, `HeartVentricles.obj`, `HeartVessels.obj`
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
Mobil hedef için yüzeyler ızgara kümeleme ile sadeleştirildi: kulakçıklar yaklaşık 14 bin, karıncıklar yaklaşık 15 bin, büyük damarlar yaklaşık 12 bin, sağ akciğer yaklaşık 21 bin, sol akciğer yaklaşık 18 bin üçgen.
Bu sadeleştirme şekli korur; ilkel küp veya küre değildir.
Türetilmiş OBJ dosyaları CC BY-SA 4.0 ile paylaşılır. Uygulama kodu bu lisansın kapsamında değildir.

Atıf:

“Heart and lungs adapted from MedMigrant anatomy models (CC BY-SA 4.0), based on Z-Anatomy by Gauthier Kervyn (CC BY-SA 4.0) and BodyParts3D by The Database Center for Life Science / Kousaku Okubo (CC BY-SA 2.1 Japan).”
