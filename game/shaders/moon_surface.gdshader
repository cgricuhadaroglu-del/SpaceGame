// Ay yüzeyi (kullanıcı 14.12): renk dokusu + normal dokusu, yıldız ışığı her karede.
// Regolit için Lommel-Seeliger (dolunayda kenar kararmaz), buz için Lambert + parlama.
// Gezegen gölgesi (tutulma), ışıyan volkanik noktalar ve ince pus halkası.
shader_type canvas_item;

uniform sampler2D normal_tex : filter_linear_mipmap;
uniform vec2 light_dir = vec2(1.0, 0.0);    // sprite yerel uzayında yıldıza doğru
uniform vec3 light_col : source_color = vec3(1.0, 0.97, 0.92);
uniform float lambert_mix = 0.25;
uniform float spec = 0.0;
uniform float eclipse = 0.0;                // 0 açık, 1 tam gezegen gölgesi
uniform vec3 emit_col : source_color = vec3(1.0, 0.45, 0.12);
uniform float emit_amt = 0.0;
uniform vec3 haze_col : source_color = vec3(0.9, 0.7, 0.45);
uniform float haze = 0.0;
uniform float ambient = 0.035;
uniform float sphere_term = 1.0;           // 0: düzensiz biçim (asteroit), gölge sınırı kabartmalı normalden

void fragment() {
	vec4 alb = texture(TEXTURE, UV);
	vec4 nt = texture(normal_tex, UV);
	vec3 n = normalize(nt.rgb * 2.0 - 1.0);
	vec3 L = normalize(vec3(light_dir, 0.32));
	float mu0 = max(dot(n, L), 0.0);
	float mu = max(n.z, 0.08);
	float ls = 2.0 * mu0 / (mu0 + mu);
	// gece/gündüz çizgisi kabartmadan değil küre normalinden: krater kenarları gece yüzünde parlamaz
	vec2 q = (UV * 2.0 - 1.0) / 0.97;
	vec3 ns = normalize(vec3(q, sqrt(max(0.0, 1.0 - dot(q, q)))));
	float term = mix(smoothstep(-0.08, 0.15, dot(n, L)), smoothstep(-0.03, 0.12, dot(ns, L)), sphere_term);
	float b = mix(min(ls, 1.3), mu0, lambert_mix) * term;
	float lit = 1.0 - eclipse;
	vec3 col = alb.rgb * (ambient + b * light_col * lit);
	vec3 H = normalize(L + vec3(0.0, 0.0, 1.0));
	col += spec * pow(max(dot(n, H), 0.0), 40.0) * light_col * term * lit;
	float rim = pow(clamp(1.0 - n.z, 0.0, 1.0), 3.0);
	col += haze_col * rim * haze * (0.15 + 0.85 * smoothstep(-0.2, 0.4, dot(n, L))) * (0.3 + 0.7 * lit);
	col += emit_col * nt.a * emit_amt * (0.55 + 0.6 * (1.0 - min(b, 1.0)));
	COLOR = vec4(col, alb.a);
}
