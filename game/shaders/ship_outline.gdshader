// Gemi/parça sprite'larına otomatik kalın kontur (karar 417).
// Sprite'ların çevresinde saydam pay vardır (araç: Pad2x = 8 px), kontur bu paya çizilir.
// outline_px Main tarafından yakınlaştırmaya göre ayarlanır, ekranda kalınlık sabit kalır.
shader_type canvas_item;

uniform vec4 outline_color : source_color = vec4(0.118, 0.102, 0.09, 1.0);
uniform float outline_px = 4.0; // doku pikseli (@2x)
uniform float paint_k = 0.0;    // boya dokusu gücü (v0.70; ShipView ırka göre verir)
uniform float paint_unit = 32.0; // hücre başına yerel piksel
#include "res://shaders/paint.gdshaderinc"
varying vec2 lp;

void vertex() {
	lp = VERTEX / paint_unit;
}

void fragment() {
	vec4 c = texture(TEXTURE, UV);
	bool body = c.a >= 0.5;
	if (c.a < 0.5 && outline_px > 0.0) {
		float m = 0.0;
		vec2 px = TEXTURE_PIXEL_SIZE * outline_px;
		for (int i = 0; i < 12; i++) {
			float a = float(i) * 0.5235988; // 30 derece adım
			vec2 off = vec2(cos(a), sin(a)) * px;
			m = max(m, texture(TEXTURE, UV + off).a);
			m = max(m, texture(TEXTURE, UV + off * 0.5).a);
		}
		if (m > 0.5) {
			c = vec4(outline_color.rgb, outline_color.a * m);
		}
	}
	c *= COLOR;
	if (body) c.rgb = paint_apply(c.rgb, lp, paint_k, max(fwidth(lp.x), fwidth(lp.y)));
	COLOR = c;
}
