shader_type canvas_item;
// 14.12 eleştiri 2: hiperuzay tüneli. Kutupsal koordinatta derinlik (1/r) boyunca akan ışık çizgileri,
// dönen burgu, renk bantları, merkezde beyaz çekirdek. cover 0..1 tünelin görünürlüğü, speed akış hızı.
uniform float cover = 1.0;
uniform float speed = 1.0;
uniform float twist = 0.6;
uniform vec4 tint_a : source_color = vec4(0.35, 0.7, 1.0, 1.0);
uniform vec4 tint_b : source_color = vec4(0.75, 0.45, 1.0, 1.0);
uniform vec2 aspect = vec2(1.7778, 1.0);

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
// açıda periyodik gürültü (per = hücre sayısı): atan2 dikişi görünmez
float noise(vec2 p, float per)
{
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	vec2 i1 = vec2(mod(i.x + 1.0, per), i.y);
	i = vec2(mod(i.x, per), i.y);
	return mix(mix(hash(i), hash(vec2(i1.x, i.y)), f.x), mix(hash(i + vec2(0, 1)), hash(vec2(i1.x, i.y + 1.0)), f.x), f.y);
}

void fragment()
{
	vec2 p = (UV - 0.5) * aspect;
	float r = length(p) + 1e-3;
	float a = atan(p.y, p.x) / 6.2831853 + 0.5;
	float z = 0.35 / r;                      // derinlik
	float t = TIME * speed;
	float ang = a + z * twist * 0.15 + t * 0.05;
	// ince ışık çizgileri: açıda sık hücre, derinlikte akan
	float n1 = noise(vec2(ang * 90.0, z * 2.0 - t * 3.5), 90.0);
	float n2 = noise(vec2(ang * 34.0, z * 1.2 - t * 2.2), 34.0);
	float streak = pow(n1, 7.0) * 2.4 + pow(n2, 5.0) * 1.2;
	// geniş enerji bulutu
	float cloud = noise(vec2(ang * 8.0, z * 0.6 - t * 0.9), 8.0) * noise(vec2(ang * 15.0, z * 0.9 - t * 1.3), 15.0);
	vec3 col = mix(tint_a.rgb, tint_b.rgb, smoothstep(0.2, 0.8, noise(vec2(ang * 5.0, z * 0.3 - t * 0.4), 5.0)));
	vec3 c = col * (cloud * 1.3 + streak) * smoothstep(0.02, 0.25, r);
	// halka dalgaları (derinlikte geçen kapı halkaları)
	float ring = pow(0.5 + 0.5 * sin((z * 0.8 - t * 1.6) * 6.2831853), 14.0);
	c += col * ring * 0.6 * smoothstep(0.05, 0.3, r);
	// merkez çekirdek ve kenar kararması
	c += vec3(1.0, 0.98, 0.95) * pow(max(0.0, 1.0 - r * 3.2), 3.0) * 2.5;
	c *= mix(1.0, 0.45, smoothstep(0.55, 1.0, r));
	vec3 bg = vec3(0.01, 0.015, 0.05);
	COLOR = vec4(bg + c, cover);
}
