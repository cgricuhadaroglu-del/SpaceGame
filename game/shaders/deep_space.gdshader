// Derin uzay arka planı (v0.69): tek tam ekran dörtgende üç derinlik katmanı, hepsi kodla (doku yok).
//  1) en uzak: gökada şeridi (yıldız tozu + ılık parıltı + koyu toz yolları), çok az kayar
//  2) orta: geniş, soluk uzak bulutsu
//  3) yakın: alan bükmeli lifli bulutsu (iki renk + sıcak vurgu), parlak düğümler, önünde koyu toz
// Yıldız tozu shader'da üretilir ki toz yolları yıldızları da örtsün; yakın, iri yıldızları Background.cs çizer.
// Bulutsu ekranı eşit kaplamaz: bölge maskesi gerçek karanlık boşluk bırakır (gemi ve arayüz okunaklı kalsın).
shader_type canvas_item;
render_mode blend_add, unshaded;

uniform vec2 cam = vec2(0.0);                 // kamera konumu (piksel)
uniform vec2 screen_px = vec2(1920.0, 1080.0);
uniform vec4 col_a : source_color = vec4(0.35, 0.2, 0.6, 1.0);
uniform vec4 col_b : source_color = vec4(0.15, 0.3, 0.65, 1.0);
uniform vec4 col_c : source_color = vec4(1.0, 0.6, 0.45, 1.0);   // sıcak vurgu (düğümler, lif kenarı)
uniform vec4 star_tint : source_color = vec4(1.0);
uniform float seed = 0.0;
uniform int octaves = 5;
uniform float density = 0.5;
uniform float brightness = 0.5;
uniform vec2 band_n = vec2(0.26, 0.966);      // şeride dik birim vektör
uniform float band_pos = 0.5;                  // şeridin ekran ortasından uzaklığı (ekran boyu oranı)
uniform float band_gain = 1.0;                 // 0 = şerit yok (makine bölgesi)
uniform float stars = 1.0;                     // yıldız tozu miktarı

float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 p) {
	vec2 i = floor(p); vec2 f = fract(p);
	float a = hash(i), b = hash(i + vec2(1, 0)), c = hash(i + vec2(0, 1)), d = hash(i + vec2(1, 1));
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}
float fbm(vec2 p, int n) {
	float v = 0.0, a = 0.5;
	mat2 r = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8));
	for (int i = 0; i < 6; i++) {
		if (i >= n) break;
		v += a * noise(p); p = r * p * 2.03 + 11.7; a *= 0.5;
	}
	return v / (1.0 - a * 2.0);   // oktav sayısından bağımsız ortalama 0,5
}
// yıldız rengi: kırmızı cüce → turuncu → sarı → beyaz → mavi dev
vec3 starcol(float t) {
	vec3 c = mix(vec3(1.0, 0.5, 0.36), vec3(1.0, 0.8, 0.55), smoothstep(0.0, 0.3, t));
	c = mix(c, vec3(1.0, 0.97, 0.92), smoothstep(0.3, 0.6, t));
	return mix(c, vec3(0.62, 0.76, 1.0), smoothstep(0.72, 1.0, t));
}
// ızgara hücresi başına en çok bir yıldız; keep = hücrenin yıldız taşıma olasılığı
vec3 dust_stars(vec2 px, float cell, float keep) {
	vec2 g = px / cell; vec2 id = floor(g); vec2 f = fract(g);
	float h = hash(id + seed);
	if (h > keep) return vec3(0.0);
	vec2 pos = 0.2 + 0.6 * vec2(hash(id + 3.1), hash(id + 9.7));
	float d = length((f - pos) * cell);
	float mag = pow(hash(id + 7.7), 5.0);
	float r = 0.75 + 1.1 * mag;
	return starcol(hash(id + 1.3)) * smoothstep(r, 0.0, d) * (0.1 + 0.25 * hash(id + 5.5) + 0.9 * mag);
}

void fragment() {
	vec2 sp = SCREEN_UV * screen_px;
	vec2 sd = vec2(seed * 17.13, seed * 7.77);
	float t = TIME * 0.02;

	// ---- 1) gökada şeridi ----
	vec2 pf = sp + cam * 0.004;
	vec2 bt = vec2(band_n.y, -band_n.x);
	float s = (dot(sp - screen_px * 0.5, band_n) + cam.y * 0.004) / screen_px.y - band_pos;
	float along = dot(pf, bt);
	float wob = fbm(vec2(along * 0.0016, seed), 3) - 0.5;
	s += wob * 0.22;
	float width = 0.2 + 0.12 * fbm(vec2(along * 0.0011 + 4.0, seed * 2.0), 2);
	float band = exp(-s * s / (width * width)) * band_gain;
	// koyu toz yolları: şerit boyunca uzamış gürültü, çekirdeğe yakın
	vec2 lp = vec2(along * 0.0022, dot(pf, band_n) * 0.0075) + sd;
	float lane = smoothstep(0.5, 0.72, fbm(lp + 0.6 * fbm(lp * 2.0, 3), 4)) * exp(-s * s / (width * width * 0.45));
	float clump = 0.55 + 0.9 * fbm(pf * 0.004 + sd, 3);
	vec3 col = mix(vec3(0.55, 0.62, 0.85), vec3(1.0, 0.86, 0.68), exp(-s * s / (width * width * 0.25))) * band * clump * 0.085 * (1.0 - 0.85 * lane);
	// yıldız tozu: şeritte sık, dışında seyrek; toz yolu yıldızı da örter
	float keep = (0.022 + 0.5 * band * band * clump) * stars;
	vec3 st = dust_stars(pf, 7.0, keep) * 0.75 + dust_stars(sp + cam * 0.009 + 311.0, 13.0, 0.06 * stars + 0.2 * band * stars);
	col += st * star_tint.rgb * (1.0 - 0.8 * lane);

	// ---- 2) uzak bulutsu: geniş, soluk ----
	vec2 p2 = (sp + cam * 0.012) * 0.0006 + sd * 0.7;
	float far = fbm(p2 + 1.6 * vec2(fbm(p2 + 3.1, 3), fbm(p2 - 2.7, 3)), 4);
	float farm = smoothstep(0.38, 0.7, far) * smoothstep(0.35, 0.6, fbm(p2 * 0.45 - sd, 2));
	col += mix(col_b.rgb, col_a.rgb, 0.3) * farm * 0.28 * brightness;

	// ---- 3) yakın bulutsu: lifli, iki renk + sıcak vurgu ----
	vec2 p = (sp + cam * 0.035) * 0.0011 + sd;
	vec2 q = vec2(fbm(p + vec2(0.0, t), 3), fbm(p + vec2(5.2, 1.3) - vec2(t, 0.0), 3));
	vec2 r = vec2(fbm(p + 3.5 * q + vec2(1.7, 9.2) + t * 0.6, octaves), fbm(p + 3.5 * q + vec2(8.3, 2.8), 3));
	float n = fbm(p + 3.0 * r, octaves);
	float region = smoothstep(0.38, 0.62, fbm(p * 0.3 + vec2(seed, -seed) + t * 0.2, 2));
	float mask = smoothstep(0.9 - density, 1.22 - density, n) * region;
	// lifler: bükülmüş alanda sırt gürültüsü (ince parlak teller)
	float ridge = 1.0 - abs(2.0 * noise((p + 2.2 * r) * 5.0) - 1.0);
	float wisp = pow(ridge, 5.0) * smoothstep(0.05, 0.5, mask);
	// önde koyu toz: bulutsunun içinden damarlar oyar
	float dust = smoothstep(0.52, 0.74, fbm(p * 2.6 + r * 1.5 - t, 4));
	vec3 neb = mix(col_a.rgb, col_b.rgb, clamp(r.x * 1.5 - 0.25, 0.0, 1.0));
	neb = mix(neb, col_c.rgb, 0.6 * smoothstep(0.46, 0.7, q.y) * mask);
	vec3 c3 = neb * mask * (1.0 - 0.7 * dust);
	c3 += mix(neb, col_c.rgb, 0.5) * wisp * 0.6 * (1.0 - 0.6 * dust);
	// yıldız doğuran düğümler: en yoğun yerlerde sıcak beyaz çekirdek
	float knot = pow(mask, 3.0) * smoothstep(0.48, 0.72, fbm(p * 4.0 + sd, 3));
	c3 += mix(col_c.rgb, vec3(1.0), 0.6) * knot * 0.9;
	col += c3 * brightness;
	// yakın bulutsu arkadaki yıldız tozunu biraz boğar (derinlik)
	COLOR = vec4(col - st * star_tint.rgb * 0.5 * mask, 1.0);
}
