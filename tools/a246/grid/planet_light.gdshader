shader_type canvas_item;
render_mode unshaded;

// All silhouettes, mapped colours, cloud edges and shadow profiles come
// from the cell sheets. This pass only projects them and computes light.
uniform sampler2D relief_map : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D wind_map : source_color, filter_linear_mipmap, repeat_enable;
uniform float relief_gain;
uniform sampler2D terrain : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D lower_sky : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D jet_stream : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D penumbra : filter_linear, repeat_disable;
uniform vec3 sunshine;
uniform vec3 phase;
uniform vec4 air : source_color;
uniform vec4 stone : source_color;
uniform vec4 effects;
uniform vec4 transit[5];
uniform int count;
uniform float exposure;
uniform float resolution;

float cover(vec2 p, vec4 cast) {
    vec2 offset = (p - cast.xy) * cast.z;
    return texture(penumbra, vec2(0.5) + offset).a * cast.w;
}

void fragment() {
    float mask = COLOR.a;
    // The two samples of a cell correspond to its diagonal halves.
    vec2 local = UV * resolution;
    vec2 pos = (floor(local) + (fract(local.x)+fract(local.y) > 1.0 ? vec2(.6667) : vec2(.3333))) / resolution;
    vec2 p = pos*2.0-1.0;
    vec3 normal = normalize(vec3(p, sqrt(max(.00001, 1.0-dot(p,p)))));
    vec2 coord = vec2(.5 + atan(normal.x, normal.z)/TAU, .5 + asin(clamp(normal.y,-1.0,1.0))/PI);
    coord.y = clamp(coord.y, .009, .991);
    vec2 surface_uv = coord + vec2(phase.x,0.);
    vec3 pigment = texture(terrain, surface_uv).rgb * stone.rgb;
    float direct = dot(normal,sunshine);
    float daylight = smoothstep(-.12,.28,direct);
    float limb = 1.0-normal.z;
    float rim = limb*limb;
    float shade = 1.;
    for (int k=0; k<5; k++){
        if (k>=count) break;
        shade *= 1.0 - .88*cover(p,transit[k]);
    }
    vec3 atmosphere = air.rgb;
    vec3 ambient = vec3(.16,.18,.255);
    vec3 radiance = vec3(.96,.91,.86)*sqrt(max(0.,direct))*shade;
    // Ridgelines rotate with the crust. Shadow offsets follow the projected star.
    vec2 displacement = (sunshine.xy - p * direct)*vec2(.008,.014);
    vec3 rock = pigment * (ambient + radiance);
    if (relief_gain > 0.) {
        vec4 ridge = texture(relief_map, surface_uv);
        float wet = smoothstep(.05,.27,pigment.b-pigment.r)*effects.z;
        float dry = relief_gain*(1.-wet);
        float shadow = texture(relief_map, surface_uv + displacement*.72).a;
        float slope = ridge.r-.53;
        rock *= 1. - .42*shadow*dry*daylight*(1.-ridge.a);
        rock *= 1. + slope*1.4*ridge.a*dry;
        rock += ridge.rgb*max(0.,slope)*radiance*.38*ridge.a*dry;
    }
    // Light over seas or ice only reflects on the star-facing side.
    float ocean = smoothstep(.025,.28,pigment.b-pigment.r);
    float spec = max(0., dot(normal,normalize(sunshine+vec3(0.,0.,1.03))));
    rock += vec3(.65,.9,1.) * pow(spec,42.) * shade * daylight * effects.z * ocean;
    float hot = smoothstep(.31,.75,pigment.r-pigment.b);
    rock += pigment*hot*effects.w*(1.0-.64*daylight);
    if (effects.x>0.) {
        vec2 low = coord + vec2(phase.y,0.);
        vec2 high = coord + vec2(phase.z,0.);
        vec4 deck = texture(lower_sky,low);
        vec4 cirrus = texture(jet_stream,high);
        vec2 front = relief_gain == 0. ? low : high;
        vec4 storm = texture(wind_map,front);
        float weather = min(1.,effects.x*1.12);
        float shadow = texture(wind_map, front + displacement*1.45).a;
        float cast = texture(lower_sky, low + displacement).a;
        rock *= 1.0 - .52 * cast * effects.x * daylight;
        vec3 lit_cloud = vec3(.16,.23,.35) + radiance;
        rock = mix(rock, deck.rgb*lit_cloud, min(.99,deck.a*effects.x));
        rock *= 1. - .50*shadow*weather*daylight;
        rock = mix(rock, storm.rgb*lit_cloud, storm.a*weather);
        rock = mix(rock, cirrus.rgb*lit_cloud, min(.95,cirrus.a*effects.y));
    }
    vec3 glow = atmosphere * air.a * (.07*limb + .73*rim + .21*rim*rim) * (.13 + .87*daylight*shade);
    COLOR = vec4((rock+glow) * exposure, mask);
}
