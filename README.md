# Super Plumber Bros.

Super Mario benzeri, sıfırdan geliştirilmiş, derlenebilir 2D retro platform oyunu.

## Proje Yapısı
- `tools/generate_assets.py`: Piksel sanat `.png` sprite'ları (49 adet) ve 8-bit chiptune `.wav` ses/müzik dosyalarını (13 adet) üretir.
- `assets/images/` & `assets/audio/`: Üretilen görsel ve ses varlıkları.
- `src/`: C# (.NET Framework 4.x) oyun motoru, WinMM çok kanallı ses mikseri, fizik, düşman yapay zekası, 3 bölüm ve GDI+ piksel render motoru.
- `SuperMarioClone.csproj`, `build.ps1`, `build.bat`: MSBuild / `csc.exe` ile tek adımda derleme ve çalıştırma.

## Derleme ve Çalıştırma
```powershell
# Derle + Otomatik Doğrulama (Smoke Test)
powershell -ExecutionPolicy Bypass -File .\build.ps1 -SmokeTest

# Derle ve Oyunu Başlat
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Run
```

## Kontroller
- **Hareket**: `A` / `D` veya `Sol` / `Sağ` Ok Tuşları
- **Zıplama**: `Space`, `W` veya `Yukarı` Ok (basılı tuttukça daha yükseğe zıplar)
- **Koşma & Ateş Topu**: `Shift` veya `Z` (Fire Flower alındıktan sonra ateş topu fırlatır)
- **Duraklat / Ses Aç-Kapa / Yeniden Başlat**: `P` / `M` / `R`
- **Bölüm Seçimi (Ana Menü)**: `Enter` (Başla) veya `1` / `2` / `3`
