shader_type canvas_item;
render_mode unshaded;

// Colour and coverage always come from the authored square and half-square layers.
// The lookup table contains physical properties, one sample per simulation cell.
uniform sampler2D relief : filter_nearest, repeat_disable;
uniform vec4 local_basis;
uniform vec2 world_origin;
uniform vec2 light_dir;
uniform vec2 span;
// Two vectors per light. Position in hull cells, inverse reach, power, then colour.
uniform vec4 pulses[12];
uniform int pulse_count;
uniform vec4 energy; // engine command, available power, shield charge, heat
uniform vec4 sources[10]; // centre in cells, inverse reach, lamp family
uniform int source_count;
uniform float cover;
uniform float rough_bias;
uniform bool detailed;
uniform bool enabled_surface;
uniform float outline_px;
uniform float paint_unit;
uniform float paint_k;
uniform vec2 sun_local;
uniform vec3 gate_light;
varying vec2 pos;
void vertex() {
    vec2 w = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy - world_origin;
    pos = vec2(dot(local_basis.xy,w),dot(local_basis.zw,w));
}
vec3 traits(vec2 q) {
    // Godot's transparent colour can carry white RGB. Empty hull cells
    // must not receive light or cast shadows onto the adjacent plate.
    vec4 material_data = texture(relief,(floor(q)+vec2(1.5))/(span+vec2(2.0)));
    return material_data.rgb*material_data.a;
}
vec3 shade(vec3 albedo, vec2 p) {
    vec3 m = traits(p);
    if (m.r < 0.01) return albedo;
    vec2 f = fract(p);
    vec4 adjacent = vec4(traits(p-vec2(1,0)).x,traits(p-vec2(0,1)).x,
                         traits(p+vec2(1,0)).x,traits(p+vec2(0,1)).x);
    vec4 gap = vec4(f,1.0-f);
    vec4 step_h = m.x - adjacent;
    vec4 approach = vec4(-light_dir,light_dir);
    vec4 lip = smoothstep(vec4(0.015),vec4(0.27),step_h);
    vec4 near_edge = 1.0-smoothstep(vec4(0.012),vec4(0.16),gap);
    vec4 ridge = near_edge*lip;
    // Tall modules occlude nearby plating. Sample along the projected light ray
    // for the cast shadow, separately from the narrow, directionless contact shadow.
    float contact = dot(near_edge,clamp(-step_h*2.8,0.0,1.0));
    float shadow = 0.0;
    if (detailed) {
        shadow += smoothstep(0.04,0.21,traits(p+light_dir*0.075).r-m.x)*0.45;
        shadow += smoothstep(0.13,0.33,traits(p+light_dir*0.17).r-m.x)*0.34;
        shadow += smoothstep(0.22,0.43,traits(p+light_dir*0.29).r-m.x)*0.21;
    }
    float slope = clamp(dot(ridge,approach),-1.0,1.0);
    float rough = clamp(m.g+rough_bias,0.15,1.0);
    float metal = m.b;
    vec2 bow = p/span - vec2(0.5);
    float exposure = dot(bow,light_dir);
    float value = max(max(albedo.r,albedo.g),albedo.b);
    float chroma = value - min(min(albedo.r,albedo.g),albedo.b);
    float lit = smoothstep(0.18,0.60,chroma)*smoothstep(0.68,1.0,value);
    float ao = min(0.54,0.26*contact+0.35*shadow + 0.16*dot(ridge,vec4(1.0)));
    float wrap = clamp(0.45+exposure*0.95+0.52*slope+0.27*(m.x-0.5),0.0,1.0);
    vec3 sky = mix(vec3(0.57,0.67,0.81),vec3(1.16,1.12,1.02),wrap);
    // Satin paint gives a broad response. Glazed windows and machined edges
    // catch a narrow reflection, tied to the local slope and direction to the star.
    float ramp = dot(bow,light_dir) + 0.22*(m.x-0.5) + 0.18*slope;
    float gloss = 1.0 - smoothstep(0.0,0.055+rough*0.27,abs(ramp-0.14));
    float spec = (0.085*gloss+0.31*max(slope,0.0))*metal*(1.25-rough)*smoothstep(0.09,0.51,value);
    vec3 rgb = albedo * sky * (1.0-ao) + vec3(0.87,0.95,1.0)*spec;
    rgb = mix(rgb,albedo,lit*0.55);
    if (detailed) {
        vec3 bounce = vec3(0.0);
        for(int k=0;k<10;k++) {
            if(k>=source_count) break;
            vec4 src = sources[k];
            vec2 offset = (p-src.xy)*src.z;
            float lobe = max(0.0,1.0-dot(offset,offset));
            vec3 col;
            if (src.w<1.5) col=vec3(0.12,0.71,1.0)*(0.15*energy.y+0.76*energy.x);
            else if (src.w<2.5) col=vec3(1.0,0.44,0.105)*(0.45+energy.w*0.48)*energy.y;
            else if (src.w<3.5) col=vec3(0.06,0.76,1.0)*energy.z*0.30;
            else {
                vec3 plume=src.w<4.5 ? vec3(1.0,0.52,0.12) :
                    (src.w<5.5 ? vec3(0.74,0.31,1.0) : vec3(0.22,1.0,0.76));
                col = vec3(0.02,0.09,0.16)*energy.y + plume*energy.x*0.9;
            }
            bounce += col*lobe*lobe;
        }
        // Combat events reflect off the existing relief only. The facing side
        // of a lip catches more light and the opposite bevel stays in shadow.
        vec2 normal = ridge.zw-ridge.xy;
        vec3 flash = vec3(0.0);
        for(int j=0;j<6;j++) {
            if(j>=pulse_count) break;
            vec4 event_light = pulses[j*2];
            vec2 delta = (event_light.xy-p)*event_light.z;
            float r2 = dot(delta,delta);
            float spill = max(0.0,1.0-r2);
            float facing = dot(normal,delta)*inversesqrt(0.065+r2);
            float lip_light = clamp(1.0 + facing*(0.6 + 0.45*metal),0.25,1.85);
            flash += pulses[j*2+1].rgb * event_light.w * spill*spill * lip_light;
        }
        // Limit overlapping hits without replacing the base material colours.
        flash /= vec3(1.0)+0.64*flash;
        rgb += flash*(albedo*0.51+vec3(0.31))*(0.70+0.42*metal-0.11*rough);
        rgb += min(bounce,vec3(0.92))*(albedo*0.64+vec3(0.17))*mix(0.64,1.0,metal);
    }
    return mix(albedo, rgb, 0.53+cover*0.47);
}
void fragment() {
    if (enabled_surface && TEXTURE_PIXEL_SIZE.x < 0.5 && COLOR.a > 0.001 && all(greaterThanEqual(pos,vec2(0.0))) && all(lessThan(pos,span))) {
        COLOR.rgb = shade(COLOR.rgb,pos);
    }
}
