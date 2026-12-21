shader_type canvas_item;
// Paints the ground from the kind of each map tile. Borders are bent by noise, rock and mountains
// get cliffs that are tallest toward the south, and every picture repeats only after 16 tiles.

uniform sampler2D cells : repeat_disable, filter_nearest; // red rock, green dunes, blue mountain, alpha crystal
uniform sampler2D heights : repeat_disable, filter_nearest; // red: how far into a mountain the tile lies
uniform sampler2D sand : repeat_enable, filter_linear_mipmap;
uniform sampler2D dunes : repeat_enable, filter_linear_mipmap;
uniform sampler2D rock : repeat_enable, filter_linear_mipmap;
uniform sampler2D mountain : repeat_enable, filter_linear_mipmap;
uniform sampler2D cliff : repeat_enable, filter_linear_mipmap;
uniform sampler2D wobble : repeat_enable, filter_linear_mipmap;
uniform vec3 crystal_stain = vec3(0.60, 0.42, 0.74);

const float TILE = 32.0;
const float PERIOD = 16.0;

varying vec2 place;

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy / TILE;
}

const float RELIEF = 1.5;

// Smooth curves through 3x3 tiles, which round off the corners of the map.
void gather(vec2 at, out vec4 share, out vec4 slope_x, out vec4 slope_y, out vec2 rise) {
	ivec2 middle = ivec2(floor(at));
	vec2 f = at - floor(at) - 0.5;
	vec3 wx = vec3(0.5 * (0.5 - f.x) * (0.5 - f.x), 0.75 - f.x * f.x, 0.5 * (0.5 + f.x) * (0.5 + f.x));
	vec3 wy = vec3(0.5 * (0.5 - f.y) * (0.5 - f.y), 0.75 - f.y * f.y, 0.5 * (0.5 + f.y) * (0.5 + f.y));
	vec3 dx = vec3(f.x - 0.5, -2.0 * f.x, f.x + 0.5);
	vec3 dy = vec3(f.y - 0.5, -2.0 * f.y, f.y + 0.5);
	share = vec4(0.0);
	slope_x = vec4(0.0);
	slope_y = vec4(0.0);
	rise = vec2(0.0);
	ivec2 last = textureSize(cells, 0) - 1;
	for (int j = 0; j < 3; j++) {
		for (int i = 0; i < 3; i++) {
			ivec2 spot = clamp(middle + ivec2(i, j) - 1, ivec2(0), last);
			vec4 here = texelFetch(cells, spot, 0);
			share += here * wx[i] * wy[j];
			slope_x += here * dx[i] * wy[j];
			slope_y += here * wx[i] * dy[j];
			rise += texelFetch(heights, spot, 0).r * vec2(dx[i] * wy[j], wx[i] * dy[j]);
		}
	}
}

// Lays a raised kind of ground over what is there. share is 0.5 at its border.
vec3 raise(vec3 below, vec3 top, vec3 face, float share, vec2 slope, float height) {
	vec2 inward = slope / (length(slope) + 0.0001);
	float south = max(-inward.y, 0.0), east = max(-inward.x, 0.0), west = max(inward.x, 0.0);
	float lit = inward.x * 0.93 + inward.y * 0.37;
	float up = (share - 0.5) / (0.06 + height * south); // 0 at the foot of the cliff, 1 at its edge
	float cast = smoothstep(0.02, 0.5, share) * clamp(east + south * 0.6, 0.0, 1.0) * 0.62;
	below *= 1.0 - cast;
	face *= 0.50 + 0.55 * clamp(up, 0.0, 1.0) + 0.40 * west - 0.30 * east;
	top *= 1.0 + exp(-pow((up - 1.15) / 0.3, 2.0)) * (0.22 + 0.28 * lit);
	vec3 body = mix(face, top, smoothstep(0.90, 1.08, up));
	return mix(below, body, smoothstep(0.482, 0.518, share));
}

void fragment() {
	vec2 uv = place / PERIOD;
	vec3 bend = texture(wobble, uv).rgb - 0.5;
	vec3 broad = texture(wobble, uv * 0.23 + 0.37).rgb - 0.5;

	vec4 share, slope_x, slope_y;
	vec2 rise;
	gather(place + bend.rg * 0.9, share, slope_x, slope_y, rise);
	vec4 shaped = share + 4.0 * share * (1.0 - share) * (bend.b * 0.30);

	// The same picture at another size and place, so that a repeat is hard to spot
	vec3 color = mix(texture(sand, uv).rgb, texture(sand, uv.yx * 0.61 + 0.21).rgb, smoothstep(-0.12, 0.12, broad.g));
	float soft = share.g + share.g * (1.0 - share.g) * bend.g * 2.4;
	color = mix(color, texture(dunes, uv).rgb, smoothstep(0.22, 0.80, soft));
	color *= 1.0 + broad.b * 0.45;

	float stain = smoothstep(0.10, 0.95, share.a + share.a * (1.0 - share.a) * bend.g * 2.0);
	color = mix(color, color * crystal_stain, stain * 0.75);

	vec3 face = texture(cliff, uv).rgb;
	vec3 stone = mix(texture(rock, uv).rgb, texture(rock, uv.yx * 0.71 + 0.43).rgb, smoothstep(-0.12, 0.12, broad.r));
	stone *= 1.0 + broad.b * 0.35;
	// Sand has blown up over the edge of the rock
	float drift = smoothstep(0.92, 0.55, shaped.r) * smoothstep(-0.10, 0.22, bend.g + broad.g) * 0.75;
	stone = mix(stone, color * 0.92, drift);
	color = raise(color, stone, face, shaped.r, vec2(slope_x.r, slope_y.r), 0.34);
	// The side of a mountain that faces the sun is bright
	float sunny = dot(rise, vec2(0.93, 0.37)) * RELIEF + bend.r * 0.35;
	vec3 peak = texture(mountain, uv).rgb * 1.35 * clamp(1.0 + sunny, 0.35, 1.9);
	color = raise(color, peak, face * 0.75, shaped.b, vec2(slope_x.b, slope_y.b), 0.42);
	COLOR = vec4(color, 1.0);
}
