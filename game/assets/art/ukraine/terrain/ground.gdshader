shader_type canvas_item;
// Paints the ground of Ukraine and western Russia from the kind of each map tile. Borders are bent
// by noise, rivers lie below their banks, and every picture repeats only after 16 tiles.
// Trees, houses, crops and bridges are pictures on top, see TerrainView.cs.

uniform sampler2D cells : repeat_disable, filter_nearest; // red firm ground, green mud, blue mountain, alpha crops
uniform sampler2D scenery : repeat_disable, filter_nearest; // red water, green bridge, blue forest, alpha town
uniform sampler2D sand : repeat_enable, filter_linear_mipmap; // grass
uniform sampler2D dunes : repeat_enable, filter_linear_mipmap; // mud
uniform sampler2D rock : repeat_enable, filter_linear_mipmap; // firm ground
uniform sampler2D mountain : repeat_enable, filter_linear_mipmap; // forest floor
uniform sampler2D cliff : repeat_enable, filter_linear_mipmap; // river bank
uniform sampler2D town : repeat_enable, filter_linear_mipmap;
uniform sampler2D water : repeat_enable, filter_linear_mipmap; // red and green ripples, blue depth
uniform sampler2D wobble : repeat_enable, filter_linear_mipmap;

const float TILE = 32.0;
const float PERIOD = 16.0;
const vec2 SUN = vec2(0.93, 0.37);

varying vec2 place;

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy / TILE;
}

// Smooth curves through 3x3 tiles, which round off the corners of the map.
void gather(vec2 at, out vec4 kind, out vec4 wild, out vec2 shore) {
	ivec2 middle = ivec2(floor(at));
	vec2 f = at - floor(at) - 0.5;
	vec3 wx = vec3(0.5 * (0.5 - f.x) * (0.5 - f.x), 0.75 - f.x * f.x, 0.5 * (0.5 + f.x) * (0.5 + f.x));
	vec3 wy = vec3(0.5 * (0.5 - f.y) * (0.5 - f.y), 0.75 - f.y * f.y, 0.5 * (0.5 + f.y) * (0.5 + f.y));
	vec3 dx = vec3(f.x - 0.5, -2.0 * f.x, f.x + 0.5);
	vec3 dy = vec3(f.y - 0.5, -2.0 * f.y, f.y + 0.5);
	kind = vec4(0.0);
	wild = vec4(0.0);
	shore = vec2(0.0);
	ivec2 last = textureSize(cells, 0) - 1;
	for (int j = 0; j < 3; j++) {
		for (int i = 0; i < 3; i++) {
			ivec2 spot = clamp(middle + ivec2(i, j) - 1, ivec2(0), last);
			vec4 here = texelFetch(scenery, spot, 0);
			kind += texelFetch(cells, spot, 0) * wx[i] * wy[j];
			wild += here * wx[i] * wy[j];
			shore += here.r * vec2(dx[i] * wy[j], wx[i] * dy[j]);
		}
	}
}

// How much of a kind of ground shows, with a border that noise has frayed
float cover(float share, float rough, float soft) {
	return smoothstep(0.5 - soft, 0.5 + soft, share + 4.0 * share * (1.0 - share) * rough);
}

vec3 river(vec2 uv, float share, vec2 shore) {
	vec2 a = texture(water, uv * 1.7 + vec2(TIME * 0.0045, TIME * 0.0020)).rg - 0.5;
	vec2 b = texture(water, uv.yx * 2.3 - vec2(TIME * 0.0035, TIME * 0.0050)).gr - 0.5;
	vec2 ripple = a + b;
	float deep = smoothstep(0.55, 1.0, share + ripple.x * 0.05) * (0.75 + 0.5 * texture(water, uv * 0.6).b);
	vec3 color = mix(vec3(0.285, 0.275, 0.180), vec3(0.085, 0.140, 0.150), clamp(deep, 0.0, 1.0));
	float lean = dot(ripple, SUN);
	color *= 1.0 + lean * 0.9;
	color += vec3(0.42, 0.47, 0.50) * smoothstep(0.16, 0.42, lean) * 0.34; // The sky in the waves
	return color;
}

void fragment() {
	vec2 uv = place / PERIOD;
	vec3 bend = texture(wobble, uv).rgb - 0.5;
	vec3 broad = texture(wobble, uv * 0.23 + 0.37).rgb - 0.5;

	vec4 kind, wild;
	vec2 shore;
	gather(place, kind, wild, shore);
	float straight = clamp(wild.g * 5.0, 0.0, 1.0); // Banks run straight where a bridge begins
	gather(place + bend.rg * 0.9 * (1.0 - straight), kind, wild, shore);

	// The same picture at another size and place, so that a repeat is hard to spot
	vec3 color = mix(texture(sand, uv).rgb, texture(sand, uv * vec2(-0.71, 0.71) + 0.21).rgb, smoothstep(-0.12, 0.12, broad.g));
	color *= 1.0 + broad.b * 0.50;

	vec3 mud = texture(dunes, uv).rgb;
	color = mix(color, mud, cover(kind.g, bend.g * 0.9, 0.22));
	color = mix(color, mix(mud, vec3(0.50, 0.40, 0.23), 0.35), cover(kind.a, bend.g * 0.25, 0.20) * 0.85);

	vec3 firm = mix(texture(rock, uv).rgb, texture(rock, uv * vec2(0.77, -0.77) + 0.43).rgb, smoothstep(-0.12, 0.12, broad.r));
	color = mix(color, firm * (1.0 + broad.b * 0.35), cover(kind.r, bend.b * 0.5 + bend.g * 0.7, 0.16));
	color = mix(color, firm, smoothstep(0.02, 0.24, wild.g + bend.g * 0.12)); // The road up to a bridge
	color = mix(color, texture(town, uv).rgb * (1.0 + broad.b * 0.3), cover(wild.a, bend.g * 0.8, 0.20));
	float woods = max(wild.b, kind.b);
	color *= 1.0 - 0.35 * smoothstep(0.05, 0.6, woods);
	color = mix(color, texture(mountain, uv).rgb, cover(woods, bend.g * 0.7, 0.25));

	// The river lies lower than the land. The bank that faces the viewer, on its north side, shows most.
	float share = wild.r;
	if (share > 0.001) {
		vec2 out_way = shore / (length(shore) + 0.0001); // Toward the middle of the river
		float facing = max(out_way.y, 0.0);
		float lit = dot(out_way, SUN);
		float drop = clamp((share - 0.5) / (0.05 + 0.16 * facing), 0.0, 1.0); // 0 at the edge of the land, 1 at the water
		vec3 wet = river(uv, share, shore);
		wet *= 1.0 - 0.45 * smoothstep(0.85, 0.5, share) * clamp(lit + 0.35, 0.0, 1.0); // Shadow of the bank
		wet *= 1.0 - 0.55 * smoothstep(0.0, 0.7, wild.g);
		vec3 face = texture(cliff, uv).rgb * (0.95 - 0.45 * drop - 0.25 * lit);
		vec3 foam = vec3(0.50, 0.50, 0.43) * smoothstep(0.30, 0.0, abs(drop - 1.0)) * 0.12;
		color *= mix(1.0, 0.72, smoothstep(0.30, 0.5, share)); // Damp soil by the water
		color = mix(color, mix(face, wet + foam, smoothstep(0.75, 1.0, drop)), smoothstep(0.485, 0.515, share));
	}
	COLOR = vec4(color, 1.0);
}
