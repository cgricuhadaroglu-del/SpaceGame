# Grafik teknikleri: araştırma notu (13.12.2026)

Kullanıcı isteği: Godot uyumlu iyi örnekleri ve hangi teknik/eklentilerle yapıldıklarını araştır. Kısa liste; hiçbiri projeye bağımlılık olarak EKLENMEDİ.

| Kaynak | Ne | Bizde ne yapıldı |
|---|---|---|
| Deep-Fold PixelPlanets (Godot, MIT), https://deep-fold.itch.io/pixel-planet-generator | Gezegeni katmanlı shader ile çizer: yüzey, bulut, atmosfer ayrı katman | Aynı fikir kendi kodumuzla: çizim + kayan bulut şeritleri + gece gölgesi + atmosfer ışıması (WorldDecor.PlanetWeather). Kod kopyalanmadı. |
| Godot Shaders "Starfield Parallax Shader", https://godotshaders.com/shader/starfield-parallax-shader/ | Çok katmanlı paralaks yıldız alanı | Background.cs zaten 3 katman + bulutsu; yakın toz zerresi katmanı eklendi. Lisansı tek tek doğrulanmadı, kod alınmadı. |
| Godot belgeleri, ortam ve son işleme, https://docs.godotengine.org/en/4.5/tutorials/3d/environment_and_post_processing.html | WorldEnvironment ile glow (2B için HDR 2D + Canvas arka plan) | KULLANILMADI: oyun Compatibility (OpenGL) çiziciyle çalışıyor; gerçek bloom yerine eklemeli karışım + yumuşak ışık dokusu (Glow.cs) kullanıldı. Forward+ çiziciye geçiş ayrı bir karar. |
| Godot forumu, 2B glow sorusu, https://forum.godotengine.org/t/how-to-achieve-glow-effect-in-2d-environment/137184 | HDR 2D açıkken ışığın kenardan taşmaması sorunu | Bloom'a geçilecekse denenmesi gereken ayarların listesi; yanıtı olmayan bir soru, kanıt değil. |
| Phantom Camera (Godot 4 eklentisi), https://github.com/ramokz/phantom-camera | Kamera takip/geçiş davranışları | Öneri: ŞİMDİLİK HAYIR. Kameramız basit; eklenti GDScript, C# sarmalayıcı ayrı depo, bağımlılık riski. |

Araştırılmayan, ileride bakılabilecekler: kara delik mercekleme shader'ı (ekran dokusu okur; Compatibility çizicide SCREEN_TEXTURE maliyeti ölçülmeli),
GPUParticles2D ile mermi izi (şimdiki efektler CPU çizimi; 200+ gemide ölçüm docs/performans.md), Dialogic (diyalog eklentisi; hikâye arayüzümüz kendi kodumuz).
