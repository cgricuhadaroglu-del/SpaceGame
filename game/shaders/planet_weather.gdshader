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
uniform float time_mul = 1.0;    // demo: hızlandırılmış hava (zaman atlamalı çekim)
uniform float detail = 1.0;      // 1 = yüksek kalite (ince bulut aşındırma, krater ikinci ölçek), 0 = düşük

// Blender dokuları (14.12): equirect albedo + teğet normal (B = su/parlak buz maskesi) + gece ışığı/lav ışıması.
// use_tex = 1 iken yüzey dokudan gelir; dönüş, bulut, fırtına, atmosfer, terminatör ve halka aynı kalır.
uniform float use_tex = 0.0;
uniform float has_emit = 0.0;
uniform float tex_lod = 0.0;
uniform sampler2D surf_tex : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D surf_nrm : filter_linear_mipmap, repeat_enable;
uniform sampler2D surf_emit : source_color, filter_linear_mipmap, repeat_enable;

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
// krater profili: x = merkeze uzaklık / yarıçap. Düz taban, dik iç duvar, kenar sırtı, dışa sönen ejekta eteği.
// dönen: x = ışığa göre eğim gölgesi (iç duvarın güneşe bakan yanı aydınlık), y = kenar/ejekta parlaklığı, z = taban maskesi
vec3 craterProf(vec3 d, float rr, vec3 Lb)
{
	float x = length(d) / max(rr, 0.0001);
	if (x > 2.0) return vec3(0.0);
	float wall = smoothstep(0.5, 0.92, x) * smoothstep(1.04, 0.95, x);      // iç duvar (yukarı eğim)
	float outer = smoothstep(0.98, 1.08, x) * smoothstep(1.7, 1.08, x);     // dış yamaç (aşağı eğim)
	float fac = dot(normalize(d + 0.00001), Lb);
	float sh = (-wall * 1.0 + outer * 0.45) * fac;
	float rim = smoothstep(0.86, 1.0, x) * smoothstep(1.16, 1.02, x) + 0.35 * smoothstep(2.0, 1.1, x) * step(1.0, x);
	return vec3(sh, rim, smoothstep(0.75, 0.5, x));
}
// krater alanı: hücre başına en çok bir krater, yarıçap güç yasasıyla (çok küçük, az büyük). young = genç (parlak haleli) krater oranı
vec3 craters(vec3 b, float freq, vec3 Lb, float fill)
{
	vec3 g = b * freq; vec3 id = floor(g); vec3 f = fract(g) - 0.5;
	vec3 acc = vec3(0.0);
	for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) for (int k = -1; k <= 1; k++)
	{
		vec3 o = vec3(float(i), float(j), float(k));
		vec3 hid = id + o;
		if (h3(hid + 1.3) > fill) continue;
		vec3 c = o + (vec3(h3(hid), h3(hid + 3.7), h3(hid + 9.1)) - 0.5) * 0.6;
		float u = h3(hid + 5.5);
		float rr = 0.07 + 0.3 * u * u * u;                              // güç yasası: çoğu küçük
		vec3 pr = craterProf(f - c, rr, Lb);
		float young = step(0.8, h3(hid + 7.7));
		acc += vec3(pr.x, pr.y * (0.6 + 1.6 * young), pr.z * (0.5 - young));
	}
	return acc;
}
// genç büyük kraterden saçılan ışın sistemi: açıya göre gürültülü çizgiler, uzaklıkla söner, kesik kesik
float rays(vec3 b, vec3 c, float rr, float sd)
{
	vec3 d = b - c; float dist = length(d);
	if (dist > rr * 14.0) return 0.0;
	vec3 t1 = normalize(cross(c, vec3(0.31, 0.9, 0.22))); vec3 t2 = cross(c, t1);
	float ang = atan(dot(d, t2), dot(d, t1));
	vec2 cs = vec2(cos(ang), sin(ang));
	float st = n3(vec3(cs * 6.0, sd)) * 0.5 + n3(vec3(cs * 17.0, sd + 4.0)) * 0.5;
	st = smoothstep(0.56, 0.78, st);
	float len = 0.4 + 0.6 * n3(vec3(cs * 4.0, sd + 8.0));                  // her ışının boyu başka
	float fall = smoothstep(1.0, 0.08, dist / (rr * 14.0 * len));
	float broken = smoothstep(0.28, 0.62, n3(b * 9.0 + sd));               // yer yer kesilir
	return st * fall * fall * (0.3 + 0.7 * broken) * smoothstep(rr * 1.0, rr * 1.6, dist);
}
float stormAge(int k, float t, float sd) { float fk = float(k); return fract(t / (64.0 + 19.0 * fk) + h3(vec3(fk, sd, 2.0)) * 7.0); }
// fırtına yuvası: her yuva kendi süresinde doğar, büyür, sürüklenir, dağılır; sonraki döngüde başka yerde doğar. w = güç (0..1)
vec4 stormSlot(int k, float t, float sd, float latLo, float latHi)
{
	float fk = float(k);
	float T = 64.0 + 19.0 * fk;
	float ph = t / T + h3(vec3(fk, sd, 2.0)) * 7.0;
	float cyc = floor(ph), u = fract(ph);
	float env = smoothstep(0.0, 0.32, u) * smoothstep(1.0, 0.62, u);
	float hs = h3(vec3(cyc, fk, sd + 5.0)) > 0.5 ? 1.0 : -1.0;
	float lat = hs * (mix(latLo, latHi, h3(vec3(cyc, fk, sd))) + u * 0.1);     // yaşlandıkça kutba kayar
	float lon = 6.2832 * h3(vec3(cyc, fk, sd + 9.0)) + u * 0.45;
	return vec4(sph(lat, lon), env);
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
		float day = kind == 6 ? smoothstep(-0.02, 0.1, ndl) * (0.55 + 0.45 * smoothstep(0.0, 0.7, ndl)) : smoothstep(-0.14, 0.4, ndl);   // havasız cisimde keskin, atmosferde yumuşak terminatör
		float night = 1.0 - smoothstep(-0.25, 0.05, ndl);
		float t = TIME * time_mul;
		vec3 b = spinY(q, t * spin + seed);                  // gövde çerçevesi (gezegenle döner)
		vec3 col = vec3(0.0); float al = 0.0; vec3 emit = vec3(0.0);
		vec3 surf = vec3(0.0); float opaque = 0.0; float spec = 0.0; float cloudK = 1.0;
		vec2 lpa = vec2(ca * light_dir.x - sa * light_dir.y, sa * light_dir.x + ca * light_dir.y);

		vec3 Lb = normalize(spinY(vec3(lpa, 0.28), t * spin + seed));   // gövde çerçevesinde ışık yönü
		// fırtına merkezleri (gövdeye bağlı)
		vec3 st1 = sph(kind == 2 ? -0.36 : 0.35 + 0.2 * sin(seed), seed * 1.7);
		vec3 st2 = sph(-0.5, seed * 2.9 + 2.0);
		vec3 st3 = sph(0.1, seed * 0.7 + 4.0);

		if (use_tex > 0.5)
		{
			opaque = 1.0;
			cloudK = (kind == 3 || kind == 5 || kind == 1) ? 1.0 : 0.0;
			vec3 bb = b; vec3 bb2 = b; float w1 = 1.0; float fineA = 1.0;
			if (kind == 2)
			{
				// gaz devi: komşu kuşaklar jetle ters yöne kayar (iki evreli, sınırlı kesme); ince lif dokusu canlı akar
				float lat = q.y;
				float jet = 0.62 * sin(lat * 11.0 + seed) + 0.38 * sin(lat * 23.0 + seed * 2.3);
				float ph1 = fract(t / 46.0), ph2 = fract(t / 46.0 + 0.5);
				w1 = 1.0 - abs(2.0 * ph1 - 1.0);
				float base = t * spin + seed;
				bb = spinY(q, base + jet * 0.1 * (ph1 - 0.5));
				bb2 = spinY(q, base + jet * 0.1 * (ph2 - 0.5));
				vec3 g1 = spinY(q, base + jet * 1.3 * (ph1 - 0.5)), g2 = spinY(q, base + jet * 1.3 * (ph2 - 0.5) + 2.1);
				fineA = fbm(g1 * vec3(5.0, 17.0, 5.0) + 7.0, max(octaves - 1, 2)) * w1 + fbm(g2 * vec3(5.0, 17.0, 5.0) + 7.0, max(octaves - 1, 2)) * (1.0 - w1);
				fineA = 0.9 + 0.2 * fineA;
			}
			vec2 uv = vec2(atan(bb.x, bb.z) / 6.2831853 + 0.5, 0.5 - asin(clamp(bb.y, -1.0, 1.0)) / 3.14159265);
			surf = textureLod(surf_tex, uv, tex_lod).rgb;
			if (kind == 2)
			{
				vec2 uv2 = vec2(atan(bb2.x, bb2.z) / 6.2831853 + 0.5, 0.5 - asin(clamp(bb2.y, -1.0, 1.0)) / 3.14159265);
				surf = mix(textureLod(surf_tex, uv2, tex_lod).rgb, surf, w1) * fineA;
				surf = pow(surf, vec3(1.45)) * 1.05;                              // bulut tepeleri: doygun, koyu kuşaklar derin
				surf *= 0.25 + 0.75 * pow(n.z, 0.55);
			}
			vec4 nm = textureLod(surf_nrm, uv, max(tex_lod - 1.0, 0.0));
			vec3 east = normalize(vec3(bb.z, 0.0, -bb.x) + vec3(1e-5, 0.0, 0.0));
			vec3 north = cross(bb, east);
			vec2 nxy = nm.rg * 2.0 - 1.0;
			vec3 nb = normalize(bb + (east * nxy.x + north * nxy.y) * 1.4);
			float d0 = dot(bb, Lb), d1 = dot(nb, Lb);
			float graze = 1.0 / (0.35 + 0.65 * max(d0, 0.0));                 // alçak güneşte kabartma derinleşir
			surf *= 1.0 + clamp((d1 - d0) * (kind == 6 ? 0.85 : (kind == 2 ? 0.0 : 0.6)) * graze, -0.55, 0.5);
			vec3 Hh = normalize(L + vec3(0.0, 0.0, 1.0));
			float nh = max(dot(n, Hh), 0.0);
			if (kind == 3) spec = (pow(nh, 160.0) * 0.42 + pow(nh, 26.0) * 0.055 + pow(nh, 5.0) * 0.03) * nm.b;
			if (kind == 1) spec = pow(nh, 40.0) * 0.3 * nm.b;
			if (has_emit > 0.5)
			{
				vec3 em = textureLod(surf_emit, uv, max(tex_lod - 1.0, 0.0)).rgb;
				if (kind == 4) emit += em * (0.8 + 0.25 * sin(t * 0.7 + surf.r * 40.0 + bb.y * 9.0)) * (0.3 + 0.7 * night) * 0.6;
				else emit += em * night * 1.3;
			}
		}
		else if (kind == 2)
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
			float chaos = 0.085 + 0.14 * smoothstep(0.45, 0.9, abs(lat));
			g1 += warp3(g1, 7.0) * chaos + warp3(g1, 17.0) * 0.022; g2 += warp3(g2, 7.0) * chaos + warp3(g2, 17.0) * 0.022;
			float tu = fbm(g1 * vec3(2.8, 6.5, 2.8), octaves) * w1 + fbm(g2 * vec3(2.8, 6.5, 2.8), octaves) * w2;
			float fine = fbm(g1 * vec3(5.0, 17.0, 5.0) + 7.0, max(octaves - 1, 2)) * w1 + fbm(g2 * vec3(5.0, 17.0, 5.0) + 7.0, max(octaves - 1, 2)) * w2;
			if (detail > 1.5) fine = fine * 0.72 + 0.28 * (fbm(g1 * vec3(11.0, 70.0, 11.0) + 3.0, 3) * w1 + fbm(g2 * vec3(11.0, 70.0, 11.0) + 3.0, 3) * w2) + 0.02;   // yakın plan: ince lif
			// büyük oval fırtına: kuşakları çevresinden dolandırır
			vec3 dv = (g0 - st1) * vec3(1.0, 1.9, 1.0);
			float sd = length(dv) / max(storms, 0.2);
			float wake = smoothstep(0.55, 0.2, sd);
			float iso = fbm(g1 * 6.5 + 13.0, max(octaves - 2, 2)) * w1 + fbm(g2 * 6.5 + 13.0, max(octaves - 2, 2)) * w2;   // kuşak kenarını dalgalandıran girdaplar
			float latw = lat + (tu - 0.5) * 0.11 + (iso - 0.5) * 0.07 + wake * (g0.y - st1.y) * 0.35;
			float bandv = 0.5 + 0.5 * sin(latw * 13.0 + 2.2 * sin(latw * 5.0 + seed) + seed);
			float band2 = 0.5 + 0.5 * sin(latw * 41.0 + seed * 3.0);
			// fotoğraf paleti: doygunluk düşük, açık kuşak krem-gri, koyu kuşak kızıl kahve
			vec3 bc = mix(base_col.rgb, vec3(dot(base_col.rgb, vec3(0.33))), 0.3);
			vec3 zone = mix(bc, vec3(0.93, 0.88, 0.78), 0.55) * 0.8;
			vec3 belt = bc * vec3(0.4, 0.26, 0.2);
			vec3 accent = mix(base_col.rgb, vec3(0.78, 0.3, 0.16), 0.62);
			float bz = smoothstep(0.38, 0.62, bandv + (tu - 0.5) * 0.7);
			surf = mix(belt, zone, bz);
			surf *= 0.9 + 0.12 * band2;                                       // ince ikincil şeritler
			surf *= 0.7 + 0.62 * fine;
			surf *= 0.8 + 0.42 * smoothstep(0.3, 0.7, iso) * (1.0 - bz * 0.5);                     // kuşak içinde kabaran eşyönlü girdap dokusu                                       // lifli akış dokusu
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
			// konvektif patlama: kuşakta parlak beyaz bir tüy belirir, jet onu boylam boyunca uzun bir şeride çeker, sonra söner
			for (int k = 0; k < 3; k++)
			{
				vec4 s4 = stormSlot(k + 3, t, seed, 0.12, 0.5);
				if (s4.w < 0.01) continue;
				vec3 east = normalize(cross(vec3(0.0, 1.0, 0.0), s4.xyz));
				vec3 dd = g0 - s4.xyz;
				float along = dot(dd, east), across = dd.y;
				float stretch = 1.0 + 9.0 * smoothstep(0.15, 0.95, stormAge(k + 3, t, seed));
				float od = length(vec2(along / stretch + across * 1.5, across * 2.6 + (fine - 0.5) * 0.05));
				float pl = smoothstep(0.075, 0.02, od) * s4.w * (0.55 + 0.6 * fine);
				surf = mix(surf, vec3(1.0, 0.97, 0.9), clamp(pl, 0.0, 0.85));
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
			spec = (pow(nh, 160.0) * 0.42 + pow(nh, 26.0) * 0.055 + pow(nh, 5.0) * 0.03) * (1.0 - land) * (1.0 - ice);   // dar çekirdek + geniş parıltı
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
			float e1 = 0.25 + 0.75 * stormSlot(11, t, seed, 0.0, 0.1).w, e2v = 0.25 + 0.75 * stormSlot(12, t, seed, 0.0, 0.1).w, e3 = 0.25 + 0.75 * stormSlot(13, t, seed, 0.0, 0.1).w;
			float vent = e1 * smoothstep(0.45, 0.0, distance(b, st1)) + e2v * smoothstep(0.35, 0.0, distance(b, st2)) + e3 * smoothstep(0.3, 0.0, distance(b, st3));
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
			vec3 sand = mix(vec3(0.6, 0.3, 0.13), vec3(0.4, 0.15, 0.06), smoothstep(0.35, 0.65, m));     // pas rengi (demir oksit)
			sand = mix(sand, base_col.rgb * 0.6, 0.2);
			float dune = sin(dot(b, vec3(31.0, 74.0, 22.0)) + fbm(b * 4.0 + 5.0, 3) * 16.0);
			sand *= 1.0 + 0.07 * dune * (octaves >= 5 ? 1.0 : 0.0);
			float pv = fbm(b * 2.4 + wv + 20.0, octaves);
			float plat = smoothstep(0.56, 0.62, pv);
			float h2 = fbm(spinY(vec3(pa + lpa * 0.02, n.z), t * spin + seed) * 2.4 + wv + 20.0, max(octaves - 1, 2));
			vec3 rock = vec3(0.2, 0.11, 0.08) * (0.75 + 0.6 * pv) * (1.0 + clamp((pv - h2) * 10.0, -0.45, 0.45));
			surf = mix(sand, rock, plat);
			float salt = smoothstep(0.36, 0.3, m) * (1.0 - plat);
			surf = mix(surf, vec3(0.75, 0.62, 0.48), salt * 0.6);
			// koyu albedo bölgeleri (rüzgârın açtığı bazalt düzlükleri): büyük, yumuşak kenarlı
			float prov = smoothstep(0.5, 0.6, fbm(b * 1.15 + wv * 0.8 + 33.0, octaves));
			surf = mix(surf, vec3(0.1, 0.055, 0.04) * (0.8 + 0.5 * pv), prov * 0.75 * (1.0 - salt));
			// kanyon sistemi: birkaç geniş çukur vadi (taban koyu, güneşe bakan yamaç aydınlık), kıl gibi çizgi değil
			float cv = ridge(fbm(b * 1.3 + wv * 1.2 + 50.0, 4));
			float cmask = smoothstep(0.48, 0.62, n3(b * 1.7 + 9.0));
			float cany = smoothstep(0.05, 0.012, cv) * cmask;
			surf *= 1.0 - 0.5 * cany;
			surf *= 1.0 + 0.3 * smoothstep(0.085, 0.055, cv) * smoothstep(0.04, 0.055, cv) * cmask;
			// seyrek çarpma kraterleri
			vec3 dc = craters(b + 2.2, 5.0, Lb, 0.3);
			if (detail > 0.5) dc += craters(b + 6.1, 12.0, Lb, 0.35) * 0.7;
			surf *= 1.0 + clamp(dc.x * 0.5, -0.5, 0.4);
			surf += sand * clamp(dc.y, 0.0, 1.5) * 0.07;
			surf = mix(surf, vec3(0.93, 0.92, 0.9), smoothstep(0.9, 0.94, abs(b.y) + (n3(b * 8.0) - 0.5) * 0.08) * 0.85);
		}

		else if (kind == 6)
		{
			// KAYALIK (havasız). Fotoğraf gözlemi (Ay, Merkür): açık dağlık bölgeler ve koyu, düz bazalt denizleri (yuvarlak havzalar);
			// her ölçekte krater (çoğu küçük); genç kraterlerden yüzeyi boydan boya geçen parlak ışınlar; gölge sınırında kabartma
			// birden derinleşir; kenar kararması çok az (toz ışığı geri saçar).
			opaque = 1.0; cloudK = 0.0;
			vec3 bw = b + warp3(b, 2.0) * 0.22;
			float m = fbm(bw * 1.5, octaves);
			// dev çarpma havzaları: içi denizle dolar (deniz sınırı yuvarlak olur)
			float basin = 0.0;
			for (int k = 0; k < 4; k++)
			{
				vec3 bc = sph(0.9 * sin(seed * 1.3 + float(k) * 2.1), seed * 2.1 + float(k) * 1.9);
				basin = max(basin, smoothstep(0.36 + 0.1 * h3(vec3(float(k), seed, 1.0)), 0.2, distance(bw, bc)));
			}
			float mm = clamp(smoothstep(0.455, 0.42, m) * 0.9 + basin * smoothstep(0.6, 0.48, m), 0.0, 1.0);
			vec3 tintv = mix(vec3(1.04, 1.0, 0.94), vec3(0.94, 0.98, 1.05), n3(b * 2.7 + 5.0));        // sıcak/soğuk mineral tonu
			vec3 hi = mix(vec3(0.34, 0.325, 0.3), base_col.rgb * 0.6, 0.2) * tintv;
			hi *= 0.78 + 0.44 * fbm(b * 3.4 + 11.0, max(octaves - 1, 2));           // dağlık bölgede açık yamalar
			vec3 mare = mix(vec3(0.085, 0.085, 0.097), base_col.rgb * 0.16, 0.2) * (0.8 + 0.4 * n3(b * 5.0 + 2.0));
			surf = mix(hi, mare, mm);
			surf *= 0.86 + 0.28 * fbm(b * 12.0, max(octaves - 2, 2));                                     // regolit dokusu
			// deniz kırışık sırtları
			surf *= 1.0 - 0.1 * mm * smoothstep(0.03, 0.0, ridge(fbm(b * 4.0 + 60.0, 4)));
			// kraterler: beş ölçek; denizlerde küçükler seyrek (genç yüzey)
			vec3 cr = craters(b, 1.7, Lb, 0.42) * 1.0 + craters(b + 1.7, 3.6, Lb, 0.6) * 0.9;
			vec3 cs = craters(b + 3.3, 7.5, Lb, 0.7) * 0.8;
			if (detail > 0.5) cs += craters(b + 5.1, 15.0, Lb, 0.75) * 0.65;
			if (detail > 1.5) cs += craters(b + 8.9, 31.0, Lb, 0.75) * 0.5;
			cr += cs * (1.0 - 0.55 * mm);
			// genç ışınlı kraterler (3 adet)
			float ry = 0.0; vec3 fresh = vec3(0.0);
			for (int k = 0; k < 3; k++)
			{
				float fk = float(k);
				vec3 cc = sph(0.75 * sin(seed * 2.7 + fk * 2.4), seed * 1.1 + fk * 2.3 + 0.7);
				float rr = 0.05 + 0.03 * h3(vec3(fk, seed, 4.0));
				ry += rays(b, cc, rr, seed + fk * 3.0);
				vec3 pr = craterProf(b - cc, rr, Lb);
				fresh += vec3(pr.x * 1.3, pr.y * 2.2, pr.z * 0.2);
				// merkez tepesi
				fresh.y += smoothstep(rr * 0.16, 0.0, distance(b, cc)) * 1.2;
			}
			cr += fresh;
			float graze = 1.0 / (0.2 + 0.8 * max(ndl, 0.0));                                            // alçak güneşte gölgeler uzar
			surf *= 1.0 + clamp(cr.x * 0.7 * graze, -0.85, 0.7);
			surf *= 1.0 - 0.14 * clamp(cr.z, -0.5, 1.0);                                                 // eski krater tabanı koyu
			surf += hi * clamp(cr.y, 0.0, 2.5) * 0.11 * (1.0 - mm * 0.35);
			surf += vec3(0.4, 0.39, 0.38) * ry * 0.22;
			surf *= 1.0;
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
			vec3 g = b; vec3 gsh = spinY(vec3(pa - lpa * 0.03, n.z), t * spin + seed);
			float stormCover = 0.0, eye = 0.0;
			for (int k = 0; k < 6; k++)
			{
				vec4 s4 = stormSlot(k, t, seed, 0.22, 0.62);
				float pw = s4.w * storms; if (pw < 0.01) continue;
				float rad = (0.26 + 0.05 * float(k % 3)) * (0.45 + 0.55 * pw);
				float amt = (6.0 + float(k % 2)) * pw * (s4.y > 0.0 ? 1.0 : -1.0);
				stormCover += 0.2 * pw * smoothstep(rad * 1.1, 0.0, distance(g, s4.xyz));
				eye = max(eye, smoothstep(0.03, 0.0, distance(b, s4.xyz)) * smoothstep(0.75, 1.0, pw));
				g = swirl(g, s4.xyz, rad, amt);
				gsh = swirl(gsh, s4.xyz, rad, amt);
			}
			vec3 drift = vec3(0.0, t * 0.0045, t * 0.003);                 // bükme alanı yavaşça kayar: bulut kütleleri biçim değiştirir
			vec3 gw = g + warp3(g + drift, 2.2) * 0.45;
			float c1 = fbm(gw * 2.6, octaves);
			float la = abs(q.y);
			float climate = kind == 3 ? 0.16 * exp(-la * la / 0.004) - 0.14 * exp(-(la - 0.3) * (la - 0.3) / 0.03) + 0.1 * exp(-(la - 0.64) * (la - 0.64) / 0.04) : 0.0;
			float d1 = smoothstep(1.0 - cover - 0.05, 1.0 - cover + 0.22, c1 + climate + stormCover) * (1.0 - eye);
			if (detail > 0.5)
			{
				float er = fbm(gw * 9.0 + 5.0 + drift * 2.5, max(octaves - 1, 3));        // kenar aşındırma: pamuksu, delikli doku
				d1 = clamp(d1 - (1.0 - d1) * smoothstep(0.62, 0.3, er) * 0.9, 0.0, 1.0) * (0.72 + 0.4 * er);
				float cu = smoothstep(0.6, 0.75, fbm(gw * 24.0 + 9.0, 3));  // açık denizde küçük kümülüs benekleri
				d1 = max(d1, cu * 0.45 * smoothstep(0.25, 0.5, c1 + climate));
				if (detail > 1.5) d1 *= 0.8 + 0.4 * fbm(gw * 46.0 + drift * 6.0, 3);   // yakın plan: hücresel doku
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
				float region = 0.25;
				for (int k = 0; k < 3; k++) { vec4 s4 = stormSlot(k + 7, t, seed, 0.05, 0.5); region += s4.w * smoothstep(0.75, 0.1, distance(b, s4.xyz)); }
				float dust = smoothstep(0.5, 0.7, front + (region - 0.6) * 0.22) * smoothstep(0.8, 0.15, abs(q.y)) * clamp(region, 0.0, 1.0);
				col = mix(cloud_col.rgb, vec3(0.78, 0.58, 0.34), dust / max(dust + dens, 0.001));
				dens = max(dens, dust * 0.8);
			}
			else col = cloud_col.rgb * 0.86;
			if (kind == 1) dens *= 0.55;                         // buz: ince pus
			// bulut gölgesi: yıldızdan uzağa kaymış bulut yoğunluğu yüzeyi karartır
			vec3 gs = gsh + warp3(gsh + drift, 2.2) * 0.45;
			float sh = smoothstep(1.0 - cover - 0.05, 1.0 - cover + 0.22, fbm(gs * 2.6, max(octaves - 1, 2)) + climate + stormCover);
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
		float amb = kind == 6 ? 0.004 : (opaque > 0.0 ? 0.025 : 0.05);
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
		if (kind == 5) col += vec3(0.9, 0.55, 0.3) * pow(1.0 - n.z, 3.0) * 0.16 * day;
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
