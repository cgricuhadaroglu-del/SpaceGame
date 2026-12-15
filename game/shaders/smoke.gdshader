// Duman topağı (v0.64). SmokeFx her topağı dörtgen olarak çizer; köşe UV'sine topak verisi gömülüdür:
//   u = fx + 2 * (çeşit + 8 * dönüş adımı)   çeşit 0..7 (4x2 atlas), dönüş 0..31 (ışık yönünü topağın yerel eksenine çevirmek için)
//   v = fy + 2 * yaş adımı                    yaş 0..127 (ömrün oranı)
// Renk gerçek renktir (COLOR.rgb), COLOR.a tepe saydamlığı. Gölgelendirici şunları yapar:
//   - doğarken hızlı belirir, yaşlandıkça kenarından AŞINIR (düz solma değil: topak tutamlara ayrılır),
//   - yıldıza bakan yüzü açık, arka yüzü koyu (yoğunluk farkından), kalın çekirdek biraz daha koyu,
//   - içi yavaşça kaynar (küçük UV dalgası).
shader_type canvas_item;
render_mode unshaded;

uniform vec2 light_dir = vec2(-0.6, -0.8); // ekranda ışığa doğru yön (y aşağı)
uniform float churn = 1.0;

varying vec4 vcol;

void vertex() { vcol = COLOR; }

void fragment() {
	float a_id = floor(UV.x * 0.5);
	float fx = UV.x - a_id * 2.0;
	float age_q = floor(UV.y * 0.5);
	float fy = UV.y - age_q * 2.0;
	float variant = mod(a_id, 8.0);
	float rot = floor(a_id / 8.0) / 32.0 * 6.2831853;
	float age = age_q / 127.0;
	vec2 cell = vec2(0.25, 0.5);
	vec2 base = vec2(mod(variant, 4.0), floor(variant / 4.0)) * cell;
	vec2 f = vec2(fx, fy);
	float ph = TIME * 0.55 * churn + variant * 2.3;
	vec2 w = f + 0.016 * vec2(sin(f.y * 8.0 + ph), cos(f.x * 7.0 - ph * 0.8));
	w = clamp(w, vec2(0.02), vec2(0.98));
	float d = texture(TEXTURE, base + w * cell).a;
	// ışık: topağın yerel eksenine çevrilmiş yönde yoğunluk farkı
	float cs = cos(-rot), sn = sin(-rot);
	vec2 l = vec2(light_dir.x * cs - light_dir.y * sn, light_dir.x * sn + light_dir.y * cs);
	float d2 = texture(TEXTURE, base + clamp(w + l * 0.075, vec2(0.02), vec2(0.98)) * cell).a;
	float lit = clamp(0.5 + (d - d2) * 1.9, 0.0, 1.0);
	// aşınma: eşik yaşla yükselir, ince kenarlar önce kaybolur
	float thr = smoothstep(0.15, 1.0, age) * 0.62;
	float dens = smoothstep(thr, thr + 0.5, d) * mix(0.75, 1.0, d);
	float env = smoothstep(0.0, 0.07, age) * (1.0 - smoothstep(0.82, 1.0, age));
	vec3 col = vcol.rgb * mix(0.5, 1.45, lit) * mix(1.0, 0.82, d * d);
	COLOR = vec4(col, vcol.a * dens * env);
}
