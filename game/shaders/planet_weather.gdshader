shader_type canvas_item;
render_mode blend_mix;
// 14.12 sanat eleştirisi 3: gezegen havası. Küre üstünde dönen çok katmanlı bulut (iki hız), bulut gölgesi,
// sarmal fırtınalar (göz + kollar), şimşek (gece yüzünde belirgin), kutup aurorası (gece yüzü), kum fırtınası cepheleri,
// volkanik kül sütunları (alttan kor ışığı, kül şimşeği), gaz devinde enleme göre farklı dönen bantlar ve girdaplar.
// Kendi ışığını hesaplar (gece gölgesinin üstünde çizilir). kind: 1 buz, 2 gaz, 3 okyanus/karasal, 4 lav, 5 çöl.
uniform vec2 light_dir = vec2(1.0, 0.0);
uniform float quad_k = 1.1;
uniform int kind = 3;
uniform float seed = 0.0;
uniform float spin = 0.02;
uniform float axis_rot = 0.0;
uniform vec4 cloud_col : source_color = vec4(1.0);
uniform vec4 aurora_col : source_color = vec4(0.3, 1.0, 0.6, 1.0);
uniform float cover = 0.5;
uniform int octaves = 5;
uniform float storms = 1.0;
uniform float lightning = 1.0;
uniform float aurora = 1.0;
uniform float hdr = 1.0;
// 14.12 kalite turu: gaz devi, canlı dünya, lav ve çöl için yüzeyin tamamı burada üretilir (gezegen gerçekten döner).
uniform vec4 base_col : source_color = vec4(0.8, 0.6, 0.4, 1.0);
uniform float cities = 0.0;
uniform float flora = 0.0;
uniform float ring_tilt = 0.0;   // 0 = halka yok; halka gölgesi gezegene düşer
uniform float ring_rot = 0.0;
uniform float detail = 1.0;      // 1 = yüksek kalite (ince bulut aşındırma, krater ikinci ölçek), 0 = düşük

float h3(vec3 p) { p = fract(p * 0.3183099 + vec3(0.1, 0.2, 0.3)); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float n3(vec3 x)
{
	vec3 i = floor(x); vec3 f = fract(x); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(h3(i), h3(i + vec3(1, 0, 0)), f.x), mix(h3(i + vec3(0, 1, 0)), h3(i + vec3(1, 1, 0)), f.x), f.y),
	           mix(mix(h3(i + vec3(0, 0, 1)), h3(i + vec3(1, 0, 1)), f.x), mix(h3(i + vec3(0, 1, 1)), h3(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float fbm(vec3 p, int oct)
{
	float a = 0.5, s = 0.0;
	for (int i = 0; i < 7; i++) { if (i >= oct) break; s += a * n3(p); p = p * 2.03 + vec3(1.7, 9.2, 3.1); a *= 0.5; }
	return s;
}
vec3 spinY(vec3 p, float a) { float c = cos(a), s = sin(a); return vec3(c * p.x + s * p.z, p.y, -s * p.x + c * p.z); }
vec3 sph(float lat, float lon) { return vec3(cos(lat) * sin(lon), sin(lat), cos(lat) * cos(lon)); }
// küre üstünde c ekseni çevresinde döndürme (sarmal fırtına): merkeze yaklaştıkça daha çok döner
vec3 swirl(vec3 q, vec3 c, float rad, float amt)
{
	float d = distance(q, c);
	float k = smoothstep(rad, 0.0, d);
	float a = amt * k * k;
	float ca = cos(a), sa = sin(a);
	return q * ca + cross(c, q) * sa + c * dot(c, q) * (1.0 - ca);
}

float ridge(float v) { return abs(v - 0.5) * 2.0; }
vec3 warp3(vec3 p, float f) { return vec3(n3(p * f + 7.0), n3(p * f + 19.0), n3(p * f + 3.0)) - 0.5; }
// krater alanı: hücre başına bir krater; çanak (koyu, ışığa göre gölgeli) + parlak kenar. xy = ışık yönüne göre eğim, z = kenar parlaklığı
vec2 craters(vec3 b, float freq, vec3 Lb)
{
	vec3 g = b * freq; vec3 id = floor(g); vec3 f = fract(g) - 0.5;
	float sh = 0.0, rim = 0.0;
	for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) for (int k = -1; k <= 1; k++)
	{
		vec3 o = vec3(float(i), float(j), float(k));
		vec3 c = o + (vec3(h3(id + o), h3(id + o + 3.7), h3(id + o + 9.1)) - 0.5) * 0.7;
		float rr = 0.12 + 0.28 * h3(id + o + 5.5); rr *= step(0.45, h3(id + o + 1.3));
		vec3 d = f - c; float dist = length(d) / max(rr, 0.001);
		if (dist < 1.25)
		{
			float bowl = smoothstep(1.0, 0.75, dist);
			sh += bowl * dot(normalize(d + 0.0001), Lb) * 0.9;            // ışığa bakan iç duvar aydınlık, karşısı gölge
			rim += smoothstep(0.82, 1.0, dist) * smoothstep(1.25, 1.02, dist);
		}
	}
	return vec2(sh, rim);
}

void fragment()
{
	vec2 p = (UV * 2.0 - 1.0) * quad_k;
	float r = length(p);
	if (r >= 1.0) { COLOR = vec4(0.0); }
	else
	{
		float ca = cos(-axis_rot), sa = sin(-axis_rot);
		vec2 pa = vec2(ca * p.x - sa * p.y, sa * p.x + ca * p.y);  // gezegen çerçevesi: dönme ekseni dikey
		vec3 n = vec3(p, sqrt(1.0 - r * r));
		vec3 q = vec3(pa, n.z);
		vec3 L = normalize(vec3(light_dir, 0.28));
		float ndl = dot(n, L);
		float day = kind == 6 ? smoothstep(-0.02, 0.22, ndl) : smoothstep(-0.14, 0.4, ndl);   // havasız cisimde keskin, atmosferde yumuşak terminatör
		float night = 1.0 - smoothstep(-0.25, 0.05, ndl);
		float t = TIME;
		vec3 b = spinY(q, t * spin + seed);                  // gövde çerçevesi (gezegenle döner)
		vec3 col = vec3(0.0); float al = 0.0; vec3 emit = vec3(0.0);
		vec3 surf = vec3(0.0); float opaque = 0.0; float spec = 0.0; float cloudK = 1.0;
		vec2 lpa = vec2(ca * light_dir.x - sa * light_dir.y, sa * light_dir.x + ca * light_dir.y);

		// fırtına merkezleri (gövdeye bağlı)
		vec3 st1 = sph(kind == 2 ? -0.36 : 0.35 + 0.2 * sin(seed), seed * 1.7);
		vec3 st2 = sph(-0.5, seed * 2.9 + 2.0);
		vec3 st3 = sph(0.1, seed * 0.7 + 4.0);

		if (kind == 2)
		{
			// GAZ DEVİ. Yüzey yok: yalnız bulut tepeleri. Enleme bağlı jet akımları komşu kuşakları ters yöne sürükler (kesme);
			// kesme iki evreli akış haritasıyla sınırlı tutulur (doku sonsuza kadar sarılıp bozulmaz).
			opaque = 1.0;
			float lat = q.y;
			float jet = 0.62 * sin(lat * 11.0 + seed) + 0.38 * sin(lat * 23.0 + seed * 2.3);
			float ph1 = fract(t / 46.0), ph2 = fract(t / 46.0 + 0.5);
			float w1 = 1.0 - abs(2.0 * ph1 - 1.0), w2 = 1.0 - w1;
			float base = t * spin + seed;
			vec3 g1 = spinY(q, base + jet * 1.3 * (ph1 - 0.5));
			vec3 g2 = spinY(q, base + jet * 1.3 * (ph2 - 0.5) + 2.1);
			vec3 g0 = spinY(q, t * spin * 0.85 + seed);                       // büyük fırtınanın çerçevesi (biraz geride kalır)
			// türbülans: boylam boyunca uzamış girdaplar
			// ikinci ölçek: küçük girdaplar akışı büker (kıvrımlı lifler, şeritler arası köpük); kutba doğru güçlenir
			float chaos = 0.05 + 0.16 * smoothstep(0.45, 0.9, abs(lat));
			g1 += warp3(g1, 7.0) * chaos; g2 += warp3(g2, 7.0) * chaos;
			float tu = fbm(g1 * vec3(2.6, 8.0, 2.6), octaves) * w1 + fbm(g2 * vec3(2.6, 8.0, 2.6), octaves) * w2;
			float fine = fbm(g1 * vec3(4.0, 26.0, 4.0) + 7.0, max(octaves - 1, 2)) * w1 + fbm(g2 * vec3(4.0, 26.0, 4.0) + 7.0, max(octaves - 1, 2)) * w2;
			// büyük oval fırtına: kuşakları çevresinden dolandırır
			vec3 dv = (g0 - st1) * vec3(1.0, 1.9, 1.0);
			float sd = length(dv) / max(storms, 0.2);
			float wake = smoothstep(0.55, 0.2, sd);
			float latw = lat + (tu - 0.5) * 0.11 + wake * (g0.y - st1.y) * 0.35;
			float bandv = 0.5 + 0.5 * sin(latw * 13.0 + 2.2 * sin(latw * 5.0 + seed) + seed);
			float band2 = 0.5 + 0.5 * sin(latw * 41.0 + seed * 3.0);
			// fotoğraf paleti: doygunluk düşük, açık kuşak krem-gri, koyu kuşak kızıl kahve
			vec3 bc = mix(base_col.rgb, vec3(dot(base_col.rgb, vec3(0.33))), 0.3);
			vec3 zone = mix(bc, vec3(0.93, 0.88, 0.78), 0.55) * 0.9;
			vec3 belt = bc * vec3(0.5, 0.37, 0.31);
			vec3 accent = mix(base_col.rgb, vec3(0.78, 0.3, 0.16), 0.62);
			float bz = smoothstep(0.3, 0.7, bandv + (tu - 0.5) * 0.5);
			surf = mix(belt, zone, bz);
			surf *= 0.9 + 0.12 * band2;                                       // ince ikincil şeritler
			surf *= 0.7 + 0.62 * fine;                                       // lifli akış dokusu
			// kuşak sınırında şevron dizisi (jetin kopardığı düzenli dalgalar)
			float chev = sin(atan(g1.x, g1.z) * 38.0 + latw * 90.0 + fine * 6.0);
			surf *= 1.0 - 0.1 * smoothstep(0.3, 0.0, abs(bandv - 0.5)) * smoothstep(0.2, 0.9, chev);
			// kuşak kenarlarında koyu mavi-gri festonlar (sıcak noktalar)
			float edge = smoothstep(0.25, 0.0, abs(bandv - 0.5));
			surf = mix(surf, belt * vec3(0.55, 0.65, 0.85), edge * smoothstep(0.52, 0.7, tu) * 0.55);
			// kuşak içi ton farkı: bazı kuşaklar daha kızıl
			surf = mix(surf, accent * 0.8, (1.0 - bz) * smoothstep(0.2, -0.5, lat * sin(seed * 3.0)) * 0.35);
			// büyük fırtına: içi dönen sarmal, açık yakalık, koyu çekirdek kenarı
			float spot = smoothstep(0.27, 0.22, sd);
			vec3 sw = swirl(g0, st1, 0.34 * storms, 6.0 + 1.5 * sin(t * 0.17));
			float sn = fbm(sw * vec3(7.0, 13.0, 7.0), octaves);
			vec3 spotc = accent * (0.72 + 0.6 * sn) * mix(1.12, 0.82, smoothstep(0.0, 0.24, sd));
			float collar = smoothstep(0.36, 0.28, sd) * (1.0 - spot);
			surf = mix(surf, zone * 1.04, collar * 0.75);
			surf = mix(surf, spotc, spot);
			// inci dizisi: orta enlemde küçük beyaz ovaller (jetle birlikte sürüklenir)
			// kuzeyde koyu "mavna" ovalleri
			for (int k = 0; k < 4; k++)
			{
				vec3 oc = sph(-0.72 + 0.04 * sin(float(k) * 3.0 + seed), seed * 1.3 + float(k) * 1.57 - t * spin * 0.25);
				float od = length((g0 - oc) * vec3(1.0, 2.0, 1.0));
				surf = mix(surf, belt * 0.7, smoothstep(0.07, 0.04, od) * 0.75);
			}
			for (int k = 0; k < 5; k++)
			{
				vec3 oc = sph(0.52 + 0.03 * sin(float(k) * 2.0 + seed), seed * 0.9 + float(k) * 1.26 + t * spin * 0.35);
				float od = length((g0 - oc) * vec3(1.0, 1.6, 1.0));
				surf = mix(surf, vec3(1.0, 0.98, 0.94), smoothstep(0.075, 0.045, od) * 0.8);
				surf *= 1.0 - 0.25 * smoothstep(0.11, 0.075, od) * smoothstep(0.045, 0.075, od);
			}
			// kutup: bantlar dağılır, benekli mavi-gri pus
			float pol = smoothstep(0.62, 0.93, abs(lat));
			surf = mix(surf, base_col.rgb * vec3(0.42, 0.47, 0.58) * (0.7 + 0.6 * tu), pol * 0.75);
			// kenar kararması (kalın atmosfer): gaz devinin hacim hissi buradan gelir
			surf *= 0.25 + 0.75 * pow(n.z, 0.55);
			cloudK = 0.0;
		}
		else if (kind == 3)
		{
			// CANLI DÜNYA: kıtalar, sığ/derin deniz, iklim kuşaklarına göre bitki örtüsü, dağ ve kar, kutup buzu,
			// okyanusta güneş parıltısı, gece yüzünde kıyı şehirleri.
			opaque = 1.0;
			vec3 wv = vec3(n3(b * 3.1 + 7.0), n3(b * 3.1 + 19.0), n3(b * 3.1 + 3.0)) * 0.6;
			float hgt = fbm(b * 1.7 + wv, octaves + 1);
			float sea = 0.5;
			float land = smoothstep(sea, sea + 0.012, hgt);
			float e = clamp((hgt - sea) / 0.26, 0.0, 1.0);
			float lat = abs(b.y);
			float moist = fbm(b * 3.3 + 40.0, max(octaves - 2, 2));
			vec3 forest = mix(vec3(0.2, 0.36, 0.1), vec3(0.04, 0.2, 0.07), smoothstep(0.35, 0.65, moist));
			vec3 alien = mix(vec3(0.42, 0.14, 0.3), vec3(0.1, 0.34, 0.36), smoothstep(0.35, 0.65, moist));
			forest = mix(forest, alien, flora);
			vec3 arid = vec3(0.66, 0.53, 0.32);
			float aridity = smoothstep(0.56, 0.36, moist) * smoothstep(0.12, 0.28, lat) * smoothstep(0.62, 0.42, lat);
			vec3 lc = mix(forest, arid, aridity);
			lc = mix(lc, mix(vec3(0.36, 0.36, 0.24), forest, 0.25), smoothstep(0.6, 0.78, lat));     // tundra
			lc = mix(lc, vec3(0.4, 0.35, 0.31), smoothstep(0.45, 0.72, e));                         // dağ kayası
			lc = mix(lc, vec3(0.93, 0.95, 1.0), smoothstep(0.78, 0.9, e + lat * 0.25));             // kar
			lc = mix(vec3(0.8, 0.72, 0.5), lc, smoothstep(0.0, 0.07, e));                           // kumsal
			// rölyef: ışığa doğru komşu yükseklik
			float h2 = fbm(spinY(vec3(pa + lpa * 0.02, n.z), t * spin + seed) * 1.7 + wv, max(octaves - 1, 2));
			lc *= 1.0 + clamp((hgt - h2) * 9.0, -0.35, 0.3) * land;
			float depth = smoothstep(sea, sea - 0.07, hgt);
			// gerçek fotoğrafta okyanus çok koyu laciverttir; sığlık yalnız kıyıda ince bir şerit
			vec3 deep = mix(vec3(0.006, 0.028, 0.095), base_col.rgb * 0.1, 0.2);
			vec3 shallow = mix(vec3(0.03, 0.2, 0.27), base_col.rgb * 0.4, 0.15);
			vec3 wc = mix(shallow, deep, sqrt(depth));
			wc += vec3(0.02, 0.1, 0.06) * smoothstep(0.6, 0.8, moist) * (1.0 - depth);              // kıyıda plankton yeşili
			lc = mix(lc, vec3(dot(lc, vec3(0.33))), 0.25) * 0.82;        // kara: uzaydan soluk ve mat görünür
			surf = mix(wc, lc, land);
			float ice = smoothstep(0.83, 0.87, lat + (n3(b * 9.0) - 0.5) * 0.12 + e * 0.05 * land);
			surf = mix(surf, vec3(0.9, 0.95, 1.0) * (0.9 + 0.1 * n3(b * 30.0)), ice);
			vec3 Hh = normalize(L + vec3(0.0, 0.0, 1.0));
			float nh = max(dot(n, Hh), 0.0);
			spec = (pow(nh, 160.0) * 1.1 + pow(nh, 22.0) * 0.22 + pow(nh, 5.0) * 0.05) * (1.0 - land) * (1.0 - ice);   // dar çekirdek + geniş parıltı
			if (cities > 0.0)
			{
				float cl = smoothstep(0.6, 0.78, n3(b * 42.0)) * smoothstep(0.42, 0.62, n3(b * 8.0 + 3.0));
				cl *= land * (1.0 - ice) * smoothstep(0.5, 0.2, e) * smoothstep(0.75, 0.55, lat);
				cl += land * (1.0 - ice) * smoothstep(0.035, 0.0, e) * smoothstep(0.5, 0.7, n3(b * 14.0 + 1.0)) * 0.7;   // kıyı şeridi
				emit += vec3(1.0, 0.72, 0.36) * cl * night * 0.9 * cities;
			}
		}
		else if (kind == 4)
		{
			// LAV DÜNYASI: koyu bazalt levhalar, levha sınırlarında kızgın çatlak ağı, alçak havzalarda akan lav denizi
			opaque = 1.0;
			vec3 wv = vec3(n3(b * 2.3 + 7.0), n3(b * 2.3 + 19.0), n3(b * 2.3 + 3.0)) * 0.8;
			float pl = fbm(b * 2.6 + wv, octaves);
			float crack = smoothstep(0.045, 0.0, ridge(pl)) + 0.5 * smoothstep(0.028, 0.0, ridge(fbm(b * 5.5 + wv * 1.5 + 30.0, max(octaves - 1, 2))));
			float basin = smoothstep(0.43, 0.35, fbm(b * 1.4 + 9.0, max(octaves - 1, 2)));
			float flow = fbm(b * 6.0 + wv * 2.0 + vec3(t * 0.02, -t * 0.015, 0.0), octaves);
			float floes = smoothstep(0.5, 0.6, flow);                          // lav denizinde yüzen kabuk adaları
			vec3 crust = vec3(0.115, 0.095, 0.09) * (0.55 + 0.9 * pl) + base_col.rgb * 0.03;
			float h2 = fbm(spinY(vec3(pa + lpa * 0.02, n.z), t * spin + seed) * 2.6 + wv, max(octaves - 1, 2));
			crust *= 1.0 + clamp((pl - h2) * 8.0, -0.4, 0.4);
			surf = crust * mix(1.0, 0.55, basin * (1.0 - floes));
			float pulse = 0.75 + 0.25 * sin(t * 0.7 + pl * 14.0);
			vec3 hot = mix(vec3(1.0, 0.24, 0.04), vec3(1.25, 0.8, 0.28), smoothstep(0.2, 0.5, flow) * 0.8);
			emit += vec3(1.0, 0.36, 0.07) * clamp(crack, 0.0, 1.0) * pulse * (1.0 - basin) * 0.6;
			emit += hot * basin * (1.0 - floes) * (0.5 + 0.2 * pulse);
			emit += vec3(0.9, 0.2, 0.03) * basin * floes * 0.12;                // kabuğun altından sızan kor
			// kül sütunları (üstte)
			vec3 g = swirl(b, st1, 0.5, 2.0);
			float ash = fbm(g * 3.0 + vec3(t * 0.03, 0, 0), max(octaves - 1, 2));
			float vent = smoothstep(0.45, 0.0, distance(b, st1)) + smoothstep(0.35, 0.0, distance(b, st2)) + smoothstep(0.3, 0.0, distance(b, st3));
			float d = smoothstep(0.5, 0.75, ash) * clamp(vent * 1.3 + 0.2, 0.0, 1.0);
			col = vec3(0.16, 0.13, 0.12) + vec3(0.5, 0.16, 0.04) * smoothstep(0.55, 0.85, ash) * vent * 0.6;
			al = d * cover * 1.2;
			emit *= 1.0 - al * 0.85;
			cloudK = 0.0;
		}
		else if (kind == 5)
		{
			// ÇÖL: kum denizleri (ince kumul çizgileri), koyu kaya platoları, kanyon ağı, açık tuz havzaları, küçük kutup kırağısı
			opaque = 1.0;
			vec3 wv = vec3(n3(b * 2.7 + 7.0), n3(b * 2.7 + 19.0), n3(b * 2.7 + 3.0)) * 0.7;
			float m = fbm(b * 1.6 + wv, octaves);
			vec3 sand = mix(vec3(0.8, 0.6, 0.36), vec3(0.62, 0.34, 0.2), smoothstep(0.35, 0.65, m));
			sand = mix(sand, base_col.rgb * 0.85, 0.3);
			float dune = sin(dot(b, vec3(31.0, 74.0, 22.0)) + fbm(b * 4.0 + 5.0, 3) * 16.0);
			sand *= 1.0 + 0.07 * dune * (octaves >= 5 ? 1.0 : 0.0);
			float pv = fbm(b * 2.4 + wv + 20.0, octaves);
			float plat = smoothstep(0.56, 0.62, pv);
			float h2 = fbm(spinY(vec3(pa + lpa * 0.02, n.z), t * spin + seed) * 2.4 + wv + 20.0, max(octaves - 1, 2));
			vec3 rock = vec3(0.36, 0.23, 0.18) * (0.75 + 0.6 * pv) * (1.0 + clamp((pv - h2) * 10.0, -0.45, 0.45));
			surf = mix(sand, rock, plat);
			float salt = smoothstep(0.36, 0.3, m) * (1.0 - plat);
			surf = mix(surf, vec3(0.9, 0.84, 0.72), salt * 0.7);
			float cany = smoothstep(0.03, 0.0, ridge(fbm(b * 2.1 + wv * 1.4 + 50.0, octaves))) * smoothstep(0.3, 0.5, m);
			surf *= 1.0 - 0.34 * cany * smoothstep(0.35, 0.6, n3(b * 3.0 + 9.0));   // kesik kesik, harita çizgisi gibi değil
			surf = mix(surf, vec3(0.93, 0.92, 0.9), smoothstep(0.9, 0.94, abs(b.y) + (n3(b * 8.0) - 0.5) * 0.08) * 0.85);
		}

		else if (kind == 6)
		{
			// KAYALIK (havasız): gri regolit, koyu bazalt denizleri, iki ölçekte krater (kenarı parlak, içi ışığa göre gölgeli), ışın izleri
			opaque = 1.0; cloudK = 0.0;
			vec3 Lb = spinY(vec3(lpa, 0.28), t * spin + seed);
			float m = fbm(b * 1.6 + warp3(b, 2.0) * 0.6, octaves);
			vec3 hi = mix(vec3(0.5, 0.48, 0.45), base_col.rgb, 0.3), mare = hi * vec3(0.42, 0.42, 0.46);
			float mm = smoothstep(0.5, 0.42, m);
			surf = mix(hi, mare, mm) * (0.82 + 0.36 * fbm(b * 9.0, max(octaves - 1, 2)));
			vec2 c1 = craters(b, 3.2, normalize(Lb));
			vec2 c2 = detail > 0.5 ? craters(b + 3.3, 8.5, normalize(Lb)) : vec2(0.0);
			surf *= 1.0 + clamp(c1.x * 0.55 + c2.x * 0.4, -0.6, 0.5);
			surf += hi * (c1.y * 0.22 + c2.y * 0.14) * (1.0 - mm * 0.5);
			float ray = smoothstep(0.62, 0.9, fbm(b * vec3(1.0, 6.0, 1.0) + 31.0, 3)) * smoothstep(0.55, 0.7, n3(b * 2.3 + 12.0));
			surf += hi * ray * 0.18;
			surf *= 0.8;
		}
		else if (kind == 1)
		{
			// BUZ DÜNYASI: soluk mavi buz levhaları, kabuğu boydan boya kesen koyu kırık hatları (yay biçimli), buzul ovaları,
			// buzdan çıkan koyu kaya sırtları, derin çatlaklarda lacivert. Düz beyaz top değil: değerler orta tonda tutulur.
			opaque = 1.0;
			vec3 wv = vec3(n3(b * 2.1 + 7.0), n3(b * 2.1 + 19.0), n3(b * 2.1 + 3.0)) * 0.7;
			float m = fbm(b * 1.9 + wv, octaves);
			vec3 ice1 = vec3(0.62, 0.74, 0.86), ice2 = vec3(0.4, 0.56, 0.76), snow = vec3(0.86, 0.91, 0.96);
			surf = mix(ice2, ice1, smoothstep(0.35, 0.6, m));
			surf = mix(surf, snow, smoothstep(0.58, 0.72, m) * 0.8);
			surf = mix(surf, base_col.rgb * 0.8, 0.15);
			float h2 = fbm(spinY(vec3(pa + lpa * 0.02, n.z), t * spin + seed) * 1.9 + wv, max(octaves - 1, 2));
			surf *= 1.0 + clamp((m - h2) * 7.0, -0.3, 0.3);
			// kırık hatları: iki ölçekte ince koyu çizgiler, kırmızımsı kahve (tuz/mineral) ve lacivert
			float l1 = smoothstep(0.022, 0.0, ridge(fbm(b * 1.3 + wv * 1.6 + 40.0, octaves)));
			float l2 = smoothstep(0.016, 0.0, ridge(fbm(b * 2.9 + wv + 80.0, octaves)));
			surf = mix(surf, vec3(0.36, 0.25, 0.22), l1 * 0.7);
			surf = mix(surf, vec3(0.1, 0.2, 0.42), l2 * 0.6);
			float rockm = smoothstep(0.3, 0.24, m);
			surf = mix(surf, vec3(0.2, 0.21, 0.25) * (0.7 + 0.6 * n3(b * 14.0)), rockm * 0.85);
			surf = mix(surf, snow, smoothstep(0.78, 0.9, abs(b.y) + (n3(b * 7.0) - 0.5) * 0.1));
			vec3 Hh = normalize(L + vec3(0.0, 0.0, 1.0));
			spec = pow(max(dot(n, Hh), 0.0), 40.0) * 0.35 * (1.0 - rockm);
			surf *= 0.7;
		}

		if (cloudK > 0.0)
		{
			// bulut katmanları: alçak (gövdeyle) + yüksek (daha hızlı, ince); sarmal fırtınalar
			// Bulut (fotoğraf gözlemi): bulut tek bir kabarık leke değildir. İklim kuşakları belirler (ekvatorda ince yakınsama bandı,
			// subtropikte açık gök, orta enlemde virgül biçimli cephe sistemleri), kenarları ince ölçekte aşınır, üstünde ince sirrus tülü.
			vec3 g = b;
			g = swirl(g, st1, 0.42 * storms, 7.0);
			g = swirl(g, st2, 0.3 * storms, -6.0);
			g = swirl(g, sph(-0.62, seed * 1.1 + 1.0), 0.34 * storms, 5.5);
			g = swirl(g, sph(0.66, seed * 2.3 + 3.5), 0.3 * storms, -5.0);
			vec3 gw = g + warp3(g, 2.2) * 0.45;                            // alan bükme: akışkan, kıvrımlı biçimler
			float c1 = fbm(gw * 2.6, octaves);
			float la = abs(q.y);
			float climate = kind == 3 ? 0.16 * exp(-la * la / 0.004) - 0.14 * exp(-(la - 0.3) * (la - 0.3) / 0.03) + 0.1 * exp(-(la - 0.64) * (la - 0.64) / 0.04) : 0.0;
			float eye = smoothstep(0.035, 0.0, distance(b, st1)) * storms;
			float d1 = smoothstep(1.0 - cover - 0.05, 1.0 - cover + 0.22, c1 + climate) * (1.0 - eye);
			if (detail > 0.5)
			{
				float er = fbm(gw * 9.0 + 5.0, max(octaves - 1, 3));        // kenar aşındırma: pamuksu, delikli doku
				d1 = clamp(d1 - (1.0 - d1) * smoothstep(0.62, 0.3, er) * 0.9, 0.0, 1.0) * (0.72 + 0.4 * er);
				float cu = smoothstep(0.6, 0.75, fbm(gw * 24.0 + 9.0, 3));  // açık denizde küçük kümülüs benekleri
				d1 = max(d1, cu * 0.45 * smoothstep(0.25, 0.5, c1 + climate));
			}
			vec3 h = spinY(q, t * spin * 1.7 + seed * 1.3);
			float c2 = fbm(h * vec3(3.0, 11.0, 3.0) + 11.0 + warp3(h, 3.0) * 0.3, max(octaves - 1, 2));
			float d2 = smoothstep(0.55, 0.85, c2) * 0.32;                   // sirrus: ince, yarı saydam
			float dens = clamp(d1 + d2 * (1.0 - d1), 0.0, 1.0);
			if (kind == 5)
			{
				// çöl: ince bulut az, kum fırtınası cepheleri (hızlı, alçak enlemde, koyu sarı)
				dens *= 0.25;
				vec3 sd = spinY(q, t * spin * 3.0 + seed);
				float front = fbm(sd * vec3(2.0, 6.0, 2.0) + vec3(t * 0.06, 0, 0), octaves);
				float dust = smoothstep(0.5, 0.7, front) * smoothstep(0.8, 0.15, abs(q.y));
				col = mix(cloud_col.rgb, vec3(0.78, 0.58, 0.34), dust / max(dust + dens, 0.001));
				dens = max(dens, dust * 0.8);
			}
			else col = cloud_col.rgb * 0.86;
			if (kind == 1) dens *= 0.55;                         // buz: ince pus
			// bulut gölgesi: yıldızdan uzağa kaymış bulut yoğunluğu yüzeyi karartır
			vec3 gs = swirl(spinY(vec3(pa - lpa * 0.03, n.z), t * spin + seed), st1, 0.42 * storms, 7.0);
			gs += warp3(gs, 2.2) * 0.45;
			float sh = smoothstep(1.0 - cover - 0.05, 1.0 - cover + 0.22, fbm(gs * 2.6, max(octaves - 1, 2)) + climate);
			float shadowA = sh * (1.0 - dens) * 0.42 * day;
			// bulut tepesi rölyefi: komşu yoğunluktan basit normal
			float relief = clamp((c1 - fbm(gw * 2.6 + vec3(L.xy * 0.04, 0.0), max(octaves - 1, 2))) * 7.0, -0.45, 0.35);
			col *= 1.0 + relief * 0.5;
			al = pow(dens, 0.95) * 0.96;
			if (opaque > 0.0) { surf *= 1.0 - shadowA; spec *= (1.0 - dens) * (1.0 - sh * 0.6); emit *= 1.0 - dens * 0.8; }
			else { col = mix(vec3(0.0), col, al / max(al + shadowA, 0.001)); al = al + shadowA; }
		}

		if (opaque > 0.0) { col = mix(surf, col, al); al = 1.0; }
		// halka gölgesi: halka düzlemi boyunca, ışığın ters yanına düşen iki ince koyu şerit
		if (ring_tilt > 0.0 && opaque > 0.0)
		{
			vec2 e = vec2(cos(ring_rot), sin(ring_rot)); vec2 ep = vec2(-e.y, e.x);
			float u = dot(p, e), v = dot(p, ep);
			float side = -sign(dot(light_dir, ep) + 0.0001);
			float arc = sqrt(max(1.0 - u * u, 0.0));
			float v0 = side * (0.06 + 0.3 * ring_tilt) * arc;
			float s1 = smoothstep(0.05, 0.015, abs(v - v0));
			float s2 = smoothstep(0.03, 0.008, abs(v - v0 * 1.55)) * 0.6;
			col *= 1.0 - 0.5 * max(s1, s2);
		}
		// halkanın ÖN yarısı gezegenin önünden geçer (yüzey artık opak olduğu için burada çizilir); çizimdeki halkacık düzeniyle aynı
		vec3 ringc = vec3(0.0); float ringa = 0.0;
		if (ring_tilt > 0.0)
		{
			vec2 e = vec2(cos(ring_rot), sin(ring_rot)); vec2 ep = vec2(-e.y, e.x);
			float u = dot(p, e), v = dot(p, ep);
			float rho = length(vec2(u, v / ring_tilt));
			if (v > 0.0 && rho > 1.3 && rho < 2.12)
			{
				float uu = clamp((rho - 1.32) / 0.78, 0.0, 1.0);
				float rnd = h3(vec3(floor(uu * 26.0), 3.0, 7.0));
				float gap = (uu > 0.56 && uu < 0.63) ? 0.08 : ((uu > 0.86 && uu < 0.89) ? 0.2 : 1.0);
				ringa = 0.72 * (0.35 + 0.65 * rnd) * gap * smoothstep(1.3, 1.34, rho) * smoothstep(2.12, 2.08, rho);
				ringc = mix(mix(base_col.rgb, vec3(1.0), 0.25 + 0.3 * rnd), vec3(0.8, 0.82, 0.88), uu * 0.35);
			}
		}

		// ışık: gündüz tam, terminatörde sıcak saçılma, gece karanlık
		float amb = opaque > 0.0 ? 0.025 : 0.05;
		vec3 lit = col * (amb + (1.0 - amb) * day) + col * vec3(0.35, 0.12, 0.0) * smoothstep(0.3, 0.0, abs(ndl)) * day;
		col = lit + vec3(1.0, 0.95, 0.85) * spec * day * hdr;
		// atmosfer saçılması: kenara doğru hava rengi (yalnız havası olan dolu yüzeylerde)
		if (kind == 3)
		{
			// Rayleigh: kenara doğru hava kalınlaşır; yüzey maviye boğulur, terminatörde mavi kaybolur ve kızıl-turuncu kalır (uzun yol)
			float path = pow(1.0 - n.z, 2.2);
			vec3 sky = mix(vec3(0.95, 0.42, 0.18), vec3(0.3, 0.55, 1.0), smoothstep(0.0, 0.45, ndl));
			col = mix(col, sky * (0.25 + 0.75 * day), path * 0.62 * smoothstep(-0.2, 0.15, ndl));
			col += vec3(0.1, 0.2, 0.42) * 0.1 * day;                         // ince genel mavi tül
		}
		if (kind == 5) col += vec3(0.9, 0.6, 0.35) * pow(1.0 - n.z, 3.0) * 0.3 * day;
		if (kind == 2) col += base_col.rgb * pow(1.0 - n.z, 4.0) * 0.25 * day;

		// şimşek: bulutlu hücrelerde kısa parlamalar (gece yüzünde belirgin)
		if (lightning > 0.0 && kind != 5)
		{
			vec3 cell = floor(b * 7.0);
			float tick = floor(t * 2.5);
			float rnd = h3(cell + tick * 1.37 + seed);
			float fl = step(0.965, rnd) * exp(-fract(t * 2.5) * 9.0) * step(0.5, h3(cell * 3.1 + tick));
			vec3 fc = fract(b * 7.0) - 0.5;
			float core = smoothstep(0.5, 0.0, length(fc));
			float cloudy = kind == 2 ? 1.0 : (kind == 4 ? al : (al > 0.2 && opaque == 0.0 ? 1.0 : 0.3));
			float boltAmt = fl * core * cloudy * lightning;
			emit += vec3(0.75, 0.85, 1.0) * boltAmt * (0.4 + 1.6 * night);
		}
		// aurora: gece yüzünde kutup halkası, dalgalanan perde
		if (aurora > 0.0)
		{
			float lon = atan(q.x, q.z);
			float wav = 0.04 * sin(lon * 6.0 + t * 0.7) + 0.03 * n3(vec3(lon * 3.0, t * 0.3, seed));
			float ring = smoothstep(0.04, 0.0, abs(abs(q.y) - (0.84 + wav)));
			float curtain = 0.55 + 0.45 * sin(lon * 16.0 + t * 1.2 + 5.0 * n3(vec3(lon * 4.0, t * 0.4, 1.0)));
			float a = ring * curtain * night * night * night * aurora * 0.6;
			emit += mix(aurora_col.rgb, vec3(0.75, 0.3, 1.0), smoothstep(0.78, 0.9, abs(q.y))) * a * (opaque > 0.0 ? 0.2 : 0.9);
		}
		float e2 = max(emit.r, max(emit.g, emit.b));
		col = col + emit * hdr;
		col = mix(col, ringc, ringa);
		al = clamp(al + e2 * 0.9, 0.0, 1.0);
		// kenarda yumuşak geçiş
		al *= smoothstep(1.0, 0.985, r);
		COLOR = vec4(col, al);
	}
}
