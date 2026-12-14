// Akan bulutsu (14.12 görsel tur, madde 9/11): ekran uzayında, kameraya göre paralaks kayan, alan bükülmeli fbm gürültü.
// İki renk + koyu toz damarları + parlak düğümler; zamanla ağır ağır akar. Düşük kalitede oktav azalır.
// Arka plan katmanında yıldızların arkasında çizilir (toplamalı). Forward+ ve Compatibility.
shader_type canvas_item;
render_mode blend_add, unshaded;

uniform vec2 offset = vec2(0.0);      // kamera konumu × paralaks katsayısı (piksel)
uniform vec2 screen_px = vec2(1920.0, 1080.0);
uniform float scale = 0.0011;
uniform vec4 col_a : source_color = vec4(0.35, 0.2, 0.6, 1.0);
uniform vec4 col_b : source_color = vec4(0.15, 0.3, 0.65, 1.0);
uniform float density = 0.55;
uniform float seed = 0.0;
uniform int octaves = 5;
uniform float flow = 1.0;
uniform bool local_disc = false;     // oyun içi bulutsu bölgesi: dünya uzayında daire, kenarda söner
uniform vec2 world_center = vec2(0.0);
uniform float radius_px = 500.0;
uniform float brightness = 0.42;

float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 p) {
	vec2 i = floor(p); vec2 f = fract(p);
	float a = hash(i), b = hash(i + vec2(1, 0)), c = hash(i + vec2(0, 1)), d = hash(i + vec2(1, 1));
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}
float fbm(vec2 p) {
	float v = 0.0, a = 0.5;
	mat2 r = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8));
	for (int i = 0; i < 6; i++) {
		if (i >= octaves) break;
		v += a * noise(p); p = r * p * 2.03 + 11.7; a *= 0.5;
	}
	return v;
}

void fragment() {
	vec2 px = SCREEN_UV * screen_px + offset;
	float edge = 1.0;
	if (local_disc) {
		vec2 l = UV * 2.0 - 1.0;
		px = l * radius_px + world_center;
		edge = smoothstep(1.0, 0.55, length(l));
	}
	vec2 p = px * scale + vec2(seed * 17.13, seed * 7.77);
	float t = TIME * 0.03 * flow;   // 14.12: akış gözle seçilsin (yavaş ama canlı)
	// alan bükme: iki katman fbm birbirini iter (akış)
	vec2 q = vec2(fbm(p + vec2(0.0, t)), fbm(p + vec2(5.2, 1.3) - vec2(t, 0.0)));
	vec2 r = vec2(fbm(p + 3.5 * q + vec2(1.7, 9.2) + t * 0.6), fbm(p + 3.5 * q + vec2(8.3, 2.8)));
	float n = fbm(p + 3.0 * r);
	// büyük ölçekli bölge maskesi: bulutsu ekranı eşit kaplamasın, arada gerçek boşluk (siyah) kalsın
	float region = smoothstep(0.38, 0.72, fbm(p * 0.28 + vec2(seed, -seed) + t * 0.2));
	float mask = smoothstep(1.0 - density, 1.0, n * 1.25) * (local_disc ? 1.0 : region);
	// koyu toz damarları: ince, yüksek frekanslı negatif
	float dust = smoothstep(0.55, 0.75, fbm(p * 2.6 + r * 1.5 - t));
	vec3 c = mix(col_a.rgb, col_b.rgb, clamp(r.x * 1.4 - 0.2, 0.0, 1.0));
	c *= mask * (1.0 - 0.65 * dust);
	// parlak düğümler: yoğun bölgelerde açık ton
	c += mix(c, vec3(1.0), 0.5) * pow(mask, 4.0) * 0.6;
	COLOR = vec4(c * brightness * edge, 1.0);
}
