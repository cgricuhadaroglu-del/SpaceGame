shader_type canvas_item;
render_mode unshaded;

// Colour and coverage always come from the authored square and half-square layers.
// Each simulation cell has one surface record and one neighbour record.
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
uniform bool gentle_gloss;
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
vec3 shade(vec3 albedo, vec2 p) {
    // The second half of the relief atlas packs W, N, E, S neighbour heights.
    // One exact fetch per plane avoids filtering between adjacent materials.
    ivec2 cell = ivec2(p) + ivec2(1);
    vec4 m = texelFetch(relief,cell,0);
    if (m.a == 0.0 || m.r < 0.01) return albedo;
    vec4 adjacent = texelFetch(relief,cell + ivec2(0,int(span.y)+2),0);
    vec2 f = fract(p);
    vec4 gap = vec4(f,1.0-f);
    vec4 step_h = m.x - adjacent;
    vec4 approach = vec4(-light_dir,light_dir);
    vec4 lip = smoothstep(vec4(0.015),vec4(0.27),step_h);
    vec4 near_edge = 1.0-smoothstep(vec4(0.012),vec4(0.16),gap);
    vec4 ridge = near_edge*lip;
    // A raised plate casts a short umbra down-light. Its projected length
    // depends on its actual height above this receiver and incidence.
    float contact = dot(near_edge,clamp(-step_h*2.8,0.0,1.0));
    float shadow = 0.0;
    if (detailed) {
        vec4 obstruction = max(-step_h,vec4(0.0))*max(approach,vec4(0.0));
        vec4 umbra = smoothstep(vec4(0.0),vec4(0.11),0.75*obstruction-gap+0.025);
        umbra *= smoothstep(vec4(0.01),vec4(0.15),obstruction);
        shadow = max(max(umbra.x,umbra.y), max(umbra.z,umbra.w));
    }
    float slope = clamp(dot(ridge,approach),-1.0,1.0);
    float soot = 1.0-m.a;
    float rough = clamp(m.g+rough_bias+0.51*soot,0.15,1.0);
    float metal = m.b*(1.0-0.82*soot);
    vec2 bow = p/span - vec2(0.5);
    float exposure = dot(bow,light_dir);
    float value = max(max(albedo.r,albedo.g),albedo.b);
    float chroma = value - min(min(albedo.r,albedo.g),albedo.b);
    float lit = smoothstep(0.18,0.60,chroma)*smoothstep(0.68,1.0,value);
    float ao = min(0.59,0.24*contact+0.42*shadow + 0.14*dot(ridge,vec4(1.0)));
    float wrap = clamp(0.46+exposure*0.95+0.62*slope+0.35*(m.x-0.5),0.0,1.0);
    vec3 sky = mix(vec3(0.50,0.61,0.78),vec3(1.17,1.12,1.01),wrap);
    // Broad glaze on ceramic and enamel, narrow highlights on brushed alloy.
    // Keep bright paint saturated and retain detail in dark recesses.
    float ramp = exposure + 0.22*(m.x-0.5) + 0.18*slope;
    float gloss = 1.0 - smoothstep(0.0,0.035+rough*0.27,abs(ramp-0.14));
    float spec = (0.14*gloss+0.43*max(slope,0.0))*(0.23+metal*0.85)*(1.16-rough);
    spec *= smoothstep(0.09,0.51,value)*(1.0-shadow)*(gentle_gloss?0.38:1.0);
    vec3 finish = albedo * mix(vec3(1.0),vec3(0.73,0.53,0.41),soot);
    vec3 rgb = finish * sky * (1.0-ao);
    float response_gain = 0.0;
    if (detailed) {
        // A closed hull returns two lighting components. The exposed facet
        // reflects the sun, while the substrate returns a cooler sky tone.
        // Read the already authored metal values, not texture derivatives or
        // screen coordinates. Small hulls don't pay for either contribution.
        float polish = (1.0-rough)*metal;
        float hull_facing = clamp(0.5 + exposure*1.55 + slope*0.37,0.0,1.0);
        float body = cover*(1.0-lit)*(1.0-soot);
        float key = body*(0.54+0.46*metal);
        rgb *= mix(vec3(1.0),mix(vec3(0.66,0.77,0.94),vec3(1.26,1.16,1.02),hull_facing),key);
        // Only the raised, polished part of the original colour picks up
        // this reflection. Deep slots and soot absorb it even in direct light.
        float bevel = max(0.0,slope);
        float polish_mask = smoothstep(0.22,0.76,value)*(1.0-ao)*body;
        float gleam = (gloss*0.155+bevel*0.215)*polish_mask;
        response_gain = 0.32*polish*polish_mask;
        spec += gleam*(0.22+polish)*(gentle_gloss ? 0.29 : 1.0);
        // A secondary polished shoulder lives just inside raised panel edges.
        // The two opposing faces respond separately as the ship turns. Cast
        // only onto the existing albedo, preserving paint and all alpha.
        vec4 shoulder = (1.0 - smoothstep(vec4(0.0),vec4(0.065),abs(gap-0.075))) * lip;
        float facing_key = clamp(dot(shoulder,approach),-1.0,1.0);
        float sheen = max(0.0,facing_key) * metal * (1.0-rough) * (1.0-shadow);
        spec += sheen * value * (gentle_gloss ? 0.055 : 0.205);
        // Dark steel returns a cool ambient reflection. The warmer sunward
        // side picks up a broad highlight, strongest on polished plate.
        float grazing = clamp(0.5 + 1.65*exposure + 0.24*slope,0.0,1.0);
        vec3 return_tint = mix(vec3(0.69,0.83,1.09),vec3(1.14,1.06,0.92),grazing);
        rgb *= mix(vec3(1.0),return_tint,metal*(1.0-0.45*rough));
        rgb *= 1.0-0.11*max(-facing_key,0.0);
        // A cool return along the bevel facing away from the key light.
        float rim = max(-slope,0.0) * (1.0-rough) * metal * (1.0-ao);
        rgb += vec3(0.08,0.16,0.23)*rim*value;
        rgb *= 1.0+0.14*(metal-0.4)*(2.0*wrap-1.0);
    }
    rgb += mix(vec3(0.92,0.97,1.0),albedo,metal*0.32) * spec;
    rgb = mix(rgb,albedo,lit*0.62);
    if (detailed) {
        vec3 bounce = vec3(0.0);
        for(int k=0;k<10;k++) {
            if(k>=source_count) break;
            vec4 src = sources[k];
            vec2 offset = (p-src.xy)*src.z;
            float lobe = 1.0-dot(offset,offset);
            if(lobe <= 0.0) continue;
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
            if(r2 >= 1.0) continue;
            float spill = 1.0-r2;
            float facing = dot(normal,delta)*inversesqrt(0.065+r2);
            float lip_light = clamp(1.0 + facing*(0.6 + 0.45*metal),0.25,1.85);
            flash += pulses[j*2+1].rgb * event_light.w * spill*spill * lip_light;
        }
        // Limit overlapping hits without replacing the base material colours.
        flash /= vec3(1.0)+0.64*flash;
        rgb += flash*(albedo*0.51+vec3(0.31))*(0.70+0.42*metal-0.11*rough);
        // Retain the colour of reflected engine and reactor light. The
        // matte base scatters it, a clean metal shoulder concentrates it.
        float local_response = mix(0.64,1.0,metal)+response_gain;
        rgb += min(bounce,vec3(0.92))*(albedo*0.64+vec3(0.17))*local_response;
    }
    // Preserve the tonal steps in the authored metalwork even when the
    // sun, an engine and a local impact all illuminate the same flange.
    vec3 shoulder_high = max(rgb-0.86,vec3(0.0));
    rgb = min(rgb,vec3(0.86)) + shoulder_high/(1.0+7.15*shoulder_high);
    return mix(albedo, rgb, 0.53+cover*0.47);
}
void fragment() {
    if (enabled_surface && TEXTURE_PIXEL_SIZE.x < 0.5 && COLOR.a > 0.001 && all(greaterThanEqual(pos,vec2(0.0))) && all(lessThan(pos,span))) {
        COLOR.rgb = shade(COLOR.rgb,pos);
    }
}
