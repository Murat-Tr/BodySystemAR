# BodySystemsAR

7. sınıf vücut sistemleri kitabındaki 10 sayfa için Vuforia Image Target üzerinde çalışan Android AR uygulaması.

Depo: https://github.com/Murat-Tr/BodySystemAR

## Unity sürümü

- Unity **6000.3.29f1** (revision `96d2fe17529c`)
- Android Build Support, Android SDK, NDK ve OpenJDK bu Editor ile birlikte gelir.
- Scripting backend: IL2CPP
- Mimari: ARM64
- Minimum SDK: 29
- Paket kimliği: `com.muratturna.geoar`
- Sahne: `Assets/Scenes/GeoAR_MainScene.unity`

## Paket sürümleri

| Paket | Sürüm |
| --- | --- |
| Vuforia Engine | 11.4.4 (`Packages/com.ptc.vuforia.engine-11.4.4.tgz`) |
| Input System | 1.20.1 |
| uGUI | 2.0.0 |
| Timeline | 1.8.13 |
| Visual Scripting | 1.9.13 |
| Unity MCP | 10.3.0 |
| Version Control | 2.14.0 |

Tam kilit listesi `Packages/manifest.json` ve `Packages/packages-lock.json` içindedir.

## Klonlama

Büyük dosyalar Git LFS ile tutulur. Klonlamadan önce Git LFS kurulu olmalıdır.

```bash
git lfs install
git clone https://github.com/Murat-Tr/BodySystemAR.git
cd BodySystemAR
git lfs pull
```

## Vuforia lisans anahtarı

Lisans anahtarı depoda yoktur. Unity projeyi açtıktan sonra kendi Vuforia lisans anahtarını şu dosyaya yaz:

`Assets/Resources/VuforiaConfiguration.asset`

Bu dosya `.gitignore` içindedir ve commit edilmez.

## Derleme

1. Unity Hub ile **6000.3.29f1** sürümünü ve Android modülünü kur.
2. Projeyi bu Editor ile aç. Paketlerin inmesini bekle.
3. `File > Build Profiles` içinde platformu **Android** yap.
4. Sahnenin `Assets/Scenes/GeoAR_MainScene.unity` olduğunu kontrol et.
5. `Build` ile APK üret. Projede ayrıca `BodySystemsAR > Build Android APK` menüsü vardır; çıktı `Builds/BodySystemsAR.apk` olur.

Telefonda kamera izni verilir. Uygulama, kitaptaki ilgili sayfayı görünce o sayfanın animasyonunu açar.

## Depo düzeni

- `.gitignore` Unity önbelleğini, derleme çıktısını ve lisans dosyasını dışarıda bırakır.
- `.gitattributes` görselleri, 3B modelleri, PDF ve Vuforia paketini Git LFS'e bağlar.
