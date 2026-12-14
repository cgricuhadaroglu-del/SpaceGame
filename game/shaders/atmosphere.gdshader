// Gezegen atmosferi (14.12 görsel tur, madde 11): yıldıza bakan kenarda ince saçılma hilali, gece tarafına sarkan alacakaranlık,
// dışa doğru sönen hale. Dörtgen gezegen yarıçapının quad_k katı; UV -1..1. Toplamalı.
shader_type canvas_item;
render_mode blend_add, unshaded;

uniform vec2 light_dir = vec2(1.0, 0.0); // yıldıza doğru (ekran yönü)
uniform vec4 tint : source_color = vec4(0.5, 0.75, 1.0, 1.0);
uniform float quad_k = 1.35;
uniform float strength = 1.0;
uniform float thickness = 0.12;

void fragment() {
	vec2 p = (UV * 2.0 - 1.0) * quad_k; // gezegen yarıçapı = 1
	float d = length(p);
	vec2 n = d > 0.0001 ? p / d : vec2(0.0);
	float facing = dot(n, normalize(light_dir));
	float lit = smoothstep(-0.35, 0.6, facing);            // alacakaranlık gece tarafına biraz sarkar
	float inner = smoothstep(1.0 - thickness * 2.2, 1.0, d) * step(d, 1.0);   // disk içinde kenar şeridi
	float outer = exp(-max(d - 1.0, 0.0) / thickness) * step(1.0, d);         // dışa sönen hale
	float a = (inner * 0.9 + outer * smoothstep(quad_k, quad_k * 0.8, d)) * lit; // dörtgen kenarında sıfıra in (kesik kenar olmasın)
	// kenarda gün batımı tonu (sıcak), merkeze doğru soğuk mavi
	vec3 c = mix(tint.rgb, vec3(1.0, 0.62, 0.35), smoothstep(0.35, -0.2, facing) * 0.6);
	COLOR = vec4(c * a * strength, 1.0);
}
