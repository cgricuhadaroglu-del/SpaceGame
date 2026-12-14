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
		float day = smoothstep(-0.12, 0.35, ndl);
		float night = 1.0 - smoothstep(-0.25, 0.05, ndl);
		float t = TIME;
		vec3 b = spinY(q, t * spin + seed);                  // gövde çerçevesi (gezegenle döner)
		vec3 col = vec3(0.0); float al = 0.0; vec3 emit = vec3(0.0);

		// fırtına merkezleri (gövdeye bağlı)
		vec3 st1 = sph(0.35 + 0.2 * sin(seed), seed * 1.7);
		vec3 st2 = sph(-0.5, seed * 2.9 + 2.0);
		vec3 st3 = sph(0.1, seed * 0.7 + 4.0);

		if (kind == 2)
		{
			// gaz devi: enleme göre farklı hızda dönen bantlar (kesme), bant kenarında girdaplar, büyük oval fırtına
			float lat = q.y;
			float diff = spin * (1.0 + 0.9 * sin(lat * 9.0 + seed));
			vec3 g = spinY(q, t * diff + seed);
			g = swirl(g, st1, 0.32 * storms, 4.5);
			g = swirl(g, st2, 0.18 * storms, -5.0);
			g = swirl(g, st3, 0.12 * storms, 6.0);
			float w = fbm(g * vec3(2.2, 7.5, 2.2) + vec3(0, t * 0.01, 0), octaves);
			float band = 0.5 + 0.5 * sin(lat * 14.0 + w * 3.5 + seed);
			float wisps = smoothstep(0.42, 0.72, w);
			float belts = smoothstep(0.35, 0.15, w);
			// açık bölgeler beyazımsı tüy, koyu kuşaklar kahverengi girdap
			col = mix(cloud_col.rgb * vec3(0.62, 0.5, 0.42), mix(cloud_col.rgb, vec3(1.0), 0.15) * 0.92, wisps);
			al = max(wisps * (0.45 + 0.4 * band), belts * 0.5) * cover * 1.4;
			// oval fırtına gövdesi
			float spot = smoothstep(0.22 * storms, 0.08 * storms, distance(spinY(q, t * spin + seed), st1));
			col = mix(col, cloud_col.rgb * vec3(1.15, 0.7, 0.55), spot * 0.7);
			al = max(al, spot * 0.55 * cover);
		}
		else if (kind == 4)
		{
			// lav: kül sütunları (sıcak noktalardan yükselir, rüzgârla sürüklenir), altı kor ışıklı
			vec3 g = swirl(b, st1, 0.5, 2.0);
			float ash = fbm(g * 3.0 + vec3(t * 0.03, 0, 0), octaves);
			float vent = smoothstep(0.45, 0.0, distance(b, st1)) + smoothstep(0.35, 0.0, distance(b, st2)) + smoothstep(0.3, 0.0, distance(b, st3));
			float d = smoothstep(0.5, 0.75, ash) * clamp(vent * 1.3 + 0.25, 0.0, 1.0);
			col = vec3(0.16, 0.13, 0.12);
			al = d * cover * 1.4;
			emit += vec3(1.0, 0.35, 0.1) * smoothstep(0.55, 0.85, ash) * vent * (0.35 + 0.65 * night) * 0.9;
		}
		else
		{
			// bulut katmanları: alçak (gövdeyle) + yüksek (daha hızlı, ince); sarmal fırtınalar
			vec3 g = b;
			g = swirl(g, st1, 0.42 * storms, 7.0);
			g = swirl(g, st2, 0.3 * storms, -6.0);
			float c1 = fbm(g * 2.6, octaves);
			float eye = smoothstep(0.035, 0.0, distance(b, st1)) * storms;
			float d1 = smoothstep(1.0 - cover - 0.05, 1.0 - cover + 0.25, c1) * (1.0 - eye);
			vec3 h = spinY(q, t * spin * 1.7 + seed * 1.3);
			float c2 = fbm(h * vec3(3.0, 9.0, 3.0) + 11.0, max(octaves - 1, 2));
			float d2 = smoothstep(0.58, 0.8, c2) * 0.55;
			float dens = clamp(d1 + d2 * (1.0 - d1), 0.0, 1.0);
			if (kind == 5)
			{
				// çöl: ince bulut az, kum fırtınası cepheleri (hızlı, alçak enlemde, koyu sarı)
				dens *= 0.35;
				vec3 sd = spinY(q, t * spin * 3.0 + seed);
				float front = fbm(sd * vec3(2.0, 6.0, 2.0) + vec3(t * 0.06, 0, 0), octaves);
				float dust = smoothstep(0.44, 0.66, front) * smoothstep(0.8, 0.15, abs(q.y));
				col = mix(cloud_col.rgb, vec3(0.78, 0.58, 0.34), dust / max(dust + dens, 0.001));
				dens = max(dens, dust * 0.9);
			}
			else col = cloud_col.rgb;
			if (kind == 1) dens *= 0.55;                         // buz: ince pus
			// bulut gölgesi: yıldızdan uzağa kaymış bulut yoğunluğu yüzeyi karartır
			vec3 gs = swirl(spinY(vec3(pa - light_dir * 0.035, n.z), t * spin + seed), st1, 0.42 * storms, 7.0);
			float sh = smoothstep(1.0 - cover - 0.05, 1.0 - cover + 0.25, fbm(gs * 2.6, max(octaves - 2, 2)));
			float shadowA = sh * (1.0 - dens) * 0.42 * day;
			// bulut tepesi rölyefi: komşu yoğunluktan basit normal
			float relief = clamp((c1 - fbm(g * 2.6 + vec3(L.xy * 0.04, 0.0), max(octaves - 2, 2))) * 6.0, -0.4, 0.4);
			col *= 1.0 + relief * 0.5;
			al = dens * 0.92;
			col = mix(vec3(0.0), col, al / max(al + shadowA, 0.001));
			al = al + shadowA;
		}

		// ışık: gündüz tam, terminatörde sıcak saçılma, gece karanlık
		vec3 lit = col * (0.05 + 0.95 * day) + col * vec3(0.35, 0.12, 0.0) * smoothstep(0.3, 0.0, abs(ndl)) * day;
		col = lit;

		// şimşek: bulutlu hücrelerde kısa parlamalar (gece yüzünde belirgin)
		if (lightning > 0.0 && kind != 5)
		{
			vec3 cell = floor(b * 7.0);
			float tick = floor(t * 2.5);
			float rnd = h3(cell + tick * 1.37 + seed);
			float fl = step(0.965, rnd) * exp(-fract(t * 2.5) * 9.0) * step(0.5, h3(cell * 3.1 + tick));
			vec3 fc = fract(b * 7.0) - 0.5;
			float core = smoothstep(0.5, 0.0, length(fc));
			float boltAmt = fl * core * (al > 0.2 ? 1.0 : 0.2) * lightning;
			emit += vec3(0.75, 0.85, 1.0) * boltAmt * (0.6 + 1.6 * night);
		}
		// aurora: gece yüzünde kutup halkası, dalgalanan perde
		if (aurora > 0.0)
		{
			float lon = atan(q.x, q.z);
			float wav = 0.04 * sin(lon * 6.0 + t * 0.7) + 0.03 * n3(vec3(lon * 3.0, t * 0.3, seed));
			float ring = smoothstep(0.08, 0.0, abs(abs(q.y) - (0.8 + wav)));
			float curtain = 0.55 + 0.45 * sin(lon * 16.0 + t * 1.2 + 5.0 * n3(vec3(lon * 4.0, t * 0.4, 1.0)));
			float a = ring * curtain * night * night * aurora;
			emit += mix(aurora_col.rgb, vec3(0.75, 0.3, 1.0), smoothstep(0.78, 0.9, abs(q.y))) * a * 0.9;
		}
		float e = max(emit.r, max(emit.g, emit.b));
		col = col + emit * hdr;
		al = clamp(al + e * 0.9, 0.0, 1.0);
		// kenarda yumuşak geçiş
		al *= smoothstep(1.0, 0.985, r);
		COLOR = vec4(col, al);
	}
}
