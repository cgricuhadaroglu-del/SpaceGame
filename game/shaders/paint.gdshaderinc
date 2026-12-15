// Boya dokusu (v0.70): kodla çizilen yüzeylere (çatı, kare gövde, oda, koridor) ve sprite'lara gemi yerel uzayında
// fırça izi, pigment dalgası ve kâğıt greni bindirir. Doku yok; iz gemiyle birlikte döner. Uzak zumda ince katmanlar
// kendiliğinden söner (fwidth), böylece kırpışma olmaz. p = hücre biriminde yerel konum, k = güç (ırka göre 0..1).
float pt_h(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float pt_n(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(pt_h(i), pt_h(i + vec2(1.0, 0.0)), f.x), mix(pt_h(i + vec2(0.0, 1.0)), pt_h(i + vec2(1.0, 1.0)), f.x), f.y);
}
vec3 paint_apply(vec3 c, vec2 p, float k, float fw) {
	if (k <= 0.0) return c;
	// fırça yönü yama yama değişir (yaklaşık 1,5 hücrelik darbeler)
	float sel = pt_n(p * 0.42 + 7.0);
	float ang = floor(sel * 4.0) * 0.82 + 0.25;
	vec2 d = vec2(cos(ang), sin(ang));
	vec2 q = vec2(dot(p, d), dot(p, vec2(-d.y, d.x)));
	float f1 = clamp(1.0 - fw * 9.0, 0.0, 1.0);      // kıl izi
	float f2 = clamp(1.0 - fw * 22.0, 0.0, 1.0);     // ince kıl + gren
	float f0 = clamp(1.0 - fw * 2.5, 0.0, 1.0);      // geniş darbe
	float s = (pt_n(q * vec2(1.3, 9.0)) - 0.5) * f1;
	float s2 = (pt_n(q * vec2(2.6, 24.0) + 3.1) - 0.5) * f2;
	float wide = (pt_n(q * vec2(0.5, 2.2) + 11.0) - 0.5) * f0;
	float pig = pt_n(p * 0.7 + 13.0) - 0.5;
	float g = (pt_n(p * 46.0) - 0.5) * f2;
	float lum = dot(c, vec3(0.2126, 0.7152, 0.0722));
	float body = smoothstep(0.02, 0.16, lum) * (1.0 - smoothstep(0.82, 1.0, lum));   // çok koyu çizgi ve parlak ışık boyanmaz
	float v = s * 0.30 + s2 * 0.12 + wide * 0.22 + pig * 0.14 + g * 0.05;
	c *= 1.0 + k * body * v;
	c += k * body * (s + wide) * 0.06 * vec3(1.0, 0.25, -0.9) * (0.4 + lum);        // iz tepesi ısınır, çukuru soğur
	return c;
}
