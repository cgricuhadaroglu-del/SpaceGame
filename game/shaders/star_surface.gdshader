// Sanat turu 7 (kullanıcı 14.12 "yıldızlar yansın"): yanan yıldız yüzeyi.
// Konveksiyon hücreleri (iki katman fbm, zamanla akar), kenar kararması, yavaş dönen lekeler, kenarda ince sıcak halka.
shader_type canvas_item;
render_mode unshaded;
uniform vec4 base_col : source_color = vec4(1.0, 0.84, 0.4, 1.0);
uniform float seed = 0.0;

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
}
float fbm(vec2 p) {
    float v = 0.0, a = 0.5;
    for (int i = 0; i < 5; i++) { v += a * noise(p); p = p * 2.03 + vec2(1.7, 9.2); a *= 0.5; }
    return v;
}
void fragment() {
    vec2 p = UV * 2.0 - 1.0;
    float r = length(p);
    if (r > 1.0) discard;
    float z = sqrt(max(0.0, 1.0 - r * r));
    // küre izdüşümü: kenara doğru doku sıkışır, yavaş döner
    vec2 sp = p / (0.35 + z) ;
    float t = TIME;
    vec2 q = sp * 2.2 + vec2(t * 0.025 + seed, seed * 0.7);
    float warp = fbm(q + vec2(0.0, t * 0.04));
    float cells = fbm(sp * 6.0 + warp * 2.4 + vec2(-t * 0.06, t * 0.03));
    float fine = noise(sp * 22.0 + vec2(t * 0.4, -t * 0.3));
    float heat = 0.55 * cells + 0.3 * warp + 0.15 * fine;
    // lekeler: soğuk, koyu
    float spots = smoothstep(0.30, 0.22, fbm(sp * 1.6 + vec2(t * 0.01 + 3.0, seed)));
    vec3 hot = mix(base_col.rgb, vec3(1.0, 0.98, 0.9), 0.65);
    vec3 cool = base_col.rgb * vec3(1.0, 0.74, 0.52);
    vec3 col = mix(cool, hot, smoothstep(0.2, 0.66, heat));
    col = mix(col, cool * 0.45, spots * 0.8);
    float limb = pow(z, 0.42);
    col *= 0.68 + 0.42 * limb;
    // kenarda ince sıcak halka (taç tabanı)
    col += base_col.rgb * smoothstep(0.82, 1.0, r) * 0.35;
    COLOR = vec4(col, smoothstep(1.0, 0.975, r));
}
