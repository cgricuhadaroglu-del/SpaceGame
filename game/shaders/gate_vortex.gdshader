// Kapı girdabı (14.12 görsel tur, madde 11): kutupsal koordinatta içeri kıvrılan ışık kolları, akan gürültü, parlak göz.
// UV -1..1 disk; dışta yumuşakça söner. power: 0 uzak/pasif, 1 kullanılabilir. Toplamalı.
shader_type canvas_item;
render_mode blend_add, unshaded;

uniform vec4 tint : source_color = vec4(0.5, 0.95, 1.0, 1.0);
uniform float power = 0.3;
uniform float spin = 0.0;

float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 p) {
	vec2 i = floor(p); vec2 f = fract(p);
	float a = hash(i), b = hash(i + vec2(1, 0)), c = hash(i + vec2(0, 1)), d = hash(i + vec2(1, 1));
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	if (r > 1.0) discard;
	float a = atan(p.y, p.x);
	float tw = a + log(r + 0.05) * 2.4 - spin;               // logaritmik sarmal
	float arms = 0.5 + 0.5 * sin(tw * 3.0);
	float n = noise(vec2(tw * 2.0, r * 6.0 - spin * 2.0)) * 0.6 + noise(vec2(tw * 5.0, r * 14.0 - spin * 3.5)) * 0.4;
	float body = pow(arms, 2.2) * (0.5 + n) * smoothstep(1.0, 0.55, r);
	float eye = exp(-r * 7.0) * 1.6;
	float rim = smoothstep(0.75, 0.97, r) * smoothstep(1.0, 0.95, r) * 0.6;
	float v = (body * 0.8 + eye + rim) * (0.25 + 0.75 * power);
	vec3 c = mix(tint.rgb, vec3(1.0), clamp(eye * 0.6, 0.0, 1.0));
	COLOR = vec4(c * v * 1.3, 1.0);
}
