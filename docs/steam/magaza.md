# Steam mağaza sayfası taslağı (görev 88)

Durum: taslak. Oyun adı kesin değil (çalışma adı "Uzay", yön "Kadim Kapılar", karar 405; marka/Steam ad kontrolü yapılmadı). Ton: karışık, savaş vurgulu (karar 406); düz ve kuru anlatım (karar 371). Fiyat: düşük (karar 377), rakam yok. Önce ücretsiz demo, sonra tam sürüm (karar 374).

## Kısa açıklama (en çok 300 karakter)

**TR:** Kendi gemini parça parça kur, asteroit kaz, istasyonlar arasında ticaret yap ve korsanlarla gerçek zamanlı (duraklatılabilir) savaş. Galaksiye dağılmış kadim kapıların yazıtlarını oku; Sessiz Kapı uyandığında ne olacağına sen karar ver.

**EN:** Build your ship part by part, mine asteroids, trade between stations and fight pirates in real time with pause. Read the inscriptions on ancient gates scattered across the galaxy, and decide what happens when the Silent Gate wakes.

## Uzun açıklama

**TR**

Uzay, yukarıdan bakışlı, tek oyunculu bir uzay ticareti ve filo oyunudur. Her oyunda yeniden üretilen bir galakside küçük bir gemiyle başlarsın.

- **Gemini kendin kur.** Gövdeyi seç, motor, reaktör, kalkan, silah ve zırhı serbestçe yerleştir. Her parça kütleyi, enerjiyi ve dayanıklılığı değiştirir; vurulan parça kopar.
- **Kaz, sat, büyü.** Asteroitlerden cevher kaz, fiyat farkını kolla, sözleşme al. İstasyonlar ticaretle büyür.
- **Gerçek zamanlı, duraklatılabilir savaş.** Kalkan, zırh ve gövde; kinetik, enerji ve patlayıcı silahlar. Korsanların rolleri var: yaklaşanı, uzaktan vuranı, yandan dolananı ayrı.
- **Filo kur.** En çok beş gemiye görev ver: kaz, koru, saldır. Etkisiz bıraktığın korsan gemisini ele geçir.
- **İki cumhuriyet, iki uzaylı tür.** İtibar, kaçakçılık, casusluk, istasyon savunması. Orun seninle ticaret yapar; Kül görünmez.
- **Kadim Kapılar.** Yazıtları ve kalıntıları oku, parçaları birleştir. Sessiz Kapı uyandığında üç sondan birini seç.

Uzun diyalog yok. Hikâye kısa kartlarla, sade bir dille anlatılır.

**EN**

Uzay is a top-down, single-player space trading and fleet game. Each run starts with a small ship in a newly generated galaxy.

- **Build your own ship.** Pick a hull and freely place engines, reactors, shields, weapons and armor. Every part changes mass, power and durability; parts break off when hit.
- **Mine, trade, grow.** Mine ore from asteroids, watch the price gaps, take contracts. Stations grow as you trade with them.
- **Real-time combat with pause.** Shields, armor and hull; kinetic, energy and explosive weapons. Pirates have roles: some close in, some shoot from range, some circle around.
- **Build a fleet.** Give up to five ships orders: mine, guard, attack. Disable pirate ships and capture them.
- **Two republics, two alien species.** Reputation, smuggling, espionage, station defense. The Orun will trade with you. The Ash are never seen.
- **Ancient Gates.** Read inscriptions and ruins and piece the fragments together. When the Silent Gate wakes, choose one of three endings.

No long dialogue. The story is told in short cards and plain language.

## Özellik listesi (kısa madde)

- Serbest yerleşimli gemi atölyesi, parçaya göre hasar / Free-placement ship workshop, per-part damage
- Üretilen galaksi (seed, boyut, yoğunluk) / Generated galaxy (seed, size, density)
- 54 başarım, 84+ ansiklopedi kartı / 54 achievements, 84+ codex cards
- Türkçe ve İngilizce / Turkish and English
- Klavye + fare, tuşlar değiştirilebilir / Keyboard + mouse, full rebinding

## Etiket önerisi (Steam'de seçilecek)

Space, Trading, Ship Building (Customization), Real-Time with Pause, Top-Down, Singleplayer, Procedural Generation, Sandbox, Exploration, 2D, Indie, Strategy.

## Sistem gereksinimi (taslak, ölçülmedi)

Hedef: son 5-6 yılın orta donanımı (karar 381). En az: Windows 10 64 bit, çift çekirdek 2,5 GHz, 4 GB RAM, OpenGL 3.3 / Vulkan destekli ekran kartı, 500 MB disk. Gerçek ölçüm Windows'ta elle oyun sonrası yapılmalı (simülasyon 500 gemide ~0,8 ms/kare; docs/performans.md).

## YZ içerik açıklaması (karar 447: açık, kısa, dürüst)

**TR (taslak):** Bu oyunun geliştirilmesinde bir yapay zekâ asistanı (Anthropic Claude) kullanıldı. Oyun kodu, gemi/istasyon çizimlerini üreten betikler, yer tutucu ses ve müzik üreticisi ve metinler bu asistanla birlikte yazıldı; tasarım kararları ve son onay geliştiriciye aittir. Oyun çalışırken yapay zekâ ile içerik üretmez. [Müzik ve ses için YZ servisi kullanılırsa (karar 446) servis adı ve ticari lisansı buraya eklenecek.]

**EN (draft):** An AI assistant (Anthropic Claude) was used during development. The game code, the scripts that generate ship and station art, the placeholder sound and music generator and the texts were written with this assistant; design decisions and final approval are the developer's. The game does not generate content with AI while running. [If an AI service is used for music and sound (decision 446), its name and commercial license go here.]

## Görseller

- Kapsül taslakları: indirmeler/steam-kapsul/ (uzay_* ve kadim_* iki ad seçeneği). Boyutlar: header 920×430, small 462×174, main 1232×706, vertical 748×896, library 600×900, library logo 1280×720, page background 1438×810. Library hero (3840×1240) yüksek çözünürlüklü kare ister, henüz yok. Yüklemeden önce boyutları Steamworks belgesinden doğrula.
- Altyazılı ekran görüntüleri: indirmeler/magaza-gorselleri/ (5 kare, TR + EN). Sanat yükseltmesinden sonra yeniden çekilmeli.
- Üreten betikler: tools/artgen/logo.py, capsule.py, captions.py.
