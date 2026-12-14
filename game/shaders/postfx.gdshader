// Ekran efekti (14.12 görsel tur, madde 8): vignette, bölge tonu, hasar anında renk ayrışması, hız/atlama ışınsal bulanıklığı,
// patlama ve kalkan isabetinde ısı dalgası (halka distorsiyonu). Dünya katmanının üstünde, arayüzün altında çizilir.
// Forward+ ve Compatibility'de çalışır (ekran dokusu okuma). Değerler GfxDirector/PostFx'ten gelir.
shader_type canvas_item;
render_mode unshaded;

uniform sampler2D screen_tex : hint_screen_texture, filter_linear, repeat_disable;
uniform vec2 screen_px = vec2(1920.0, 1080.0);
uniform float vignette = 0.35;
uniform vec4 tint : source_color = vec4(1.0, 1.0, 1.0, 0.0);
uniform float aberration = 0.0; // 0..1 hasar darbesi
uniform float radial = 0.0;     // 0..1 hız/atlama
uniform vec2 radial_center = vec2(0.5, 0.5);
uniform int wave_count = 0;
uniform vec4 waves[8];          // x,y ekran pikseli, z yarıçap px, w güç (0..1)

void fragment() {
	vec2 uv = SCREEN_UV;
	vec2 px = uv * screen_px;
	vec2 off = vec2(0.0);
	// ısı dalgası: halkanın çevresinde dışa doğru ince kırılma
	for (int i = 0; i < 8; i++) {
		if (i >= wave_count) break;
		vec4 w = waves[i];
		vec2 d = px - w.xy;
		float r = length(d);
		float band = w.z * 0.18 + 6.0;
		float k = 1.0 - smoothstep(0.0, band, abs(r - w.z));
		off += (r > 0.001 ? d / r : vec2(0.0)) * k * w.w * 9.0;
	}
	uv += off / screen_px;
	vec3 col;
	if (radial > 0.001) {
		// ışınsal bulanıklık: 12 örnek, piksel başına kaydırılmış başlangıç (etiketler ve yıldızlar ayrı ayrı kopyalar hâlinde
		// çiftlenmez, pürüzsüz bir ize dönüşür); yakın örnekler daha ağır, merkez net kalır
		vec2 dir = (uv - radial_center) * radial * 0.06;
		float jit = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
		col = vec3(0.0); float wsum = 0.0;
		for (int s = 0; s < 12; s++) {
			float f = (float(s) + jit) * 0.5;
			float w = 1.0 - float(s) / 14.0;
			col += texture(screen_tex, uv - dir * f).rgb * w; wsum += w;
		}
		col /= wsum;
	} else {
		col = texture(screen_tex, uv).rgb;
	}
	if (aberration > 0.001) {
		vec2 ca = (uv - 0.5) * aberration * 0.012;
		col.r = texture(screen_tex, uv + ca).r;
		col.b = texture(screen_tex, uv - ca).b;
	}
	col = mix(col, col * tint.rgb, tint.a);
	vec2 v = SCREEN_UV - 0.5;
	float vig = 1.0 - vignette * smoothstep(0.25, 0.85, length(v * vec2(1.0, screen_px.y / screen_px.x) * 1.35));
	COLOR = vec4(col * vig, 1.0);
}
