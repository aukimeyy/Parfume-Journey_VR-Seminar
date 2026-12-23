#ifndef PERFUME_COMMON_INCLUDED
#define PERFUME_COMMON_INCLUDED

// Phase 4 version: the swap between the entrance and a world is a soft fade through a warm-white glow, with no
// noise pattern. Shaders that fade with the glow (Perfume/Mote, Perfume/RingGlow, Perfume/Blob Shadow) test this.
#define PERFUME_TRANSITION_GLOW 1

// Set by PerfumeWorldManager every frame of a transition.
// _PerfumeDissolve: x = entrance dissolved (0 visible, 1 gone), y = world dissolved, z = haze strength.
// _PerfumeReveal: x/y/z = Top/Heart/Base spawn groups revealed (0 hidden, 1 shown).
float4 _PerfumeDissolve;
float4 _PerfumeReveal;
// _PerfumeTone: how much of each tone (dawn, midday, sunset) is showing; set by WorldRig, adds up to 1.
float4 _PerfumeTone;
float4 _PerfumeHazeColor;
float4 _PerfumeHead; // xyz: the visitor's head (centre eye), set by PerfumeWorldManager
float _PerfumeBloom;

// Entrance and world are dissolved by complementary amounts (x + y = 1 during a swap). Each one fades into the
// glow colour until PERFUME_GLOW_FULL and is cut away after PERFUME_SWAP_CUT. Between the two both are drawn,
// both in the plain glow colour, so the swap itself cannot be seen and no frame shows neither of them.
#define PERFUME_GLOW_FULL 0.48
#define PERFUME_SWAP_CUT 0.52

float PerfumeHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float PerfumeNoise(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(PerfumeHash(i + float3(0, 0, 0)), PerfumeHash(i + float3(1, 0, 0)), f.x),
                     lerp(PerfumeHash(i + float3(0, 1, 0)), PerfumeHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(PerfumeHash(i + float3(0, 0, 1)), PerfumeHash(i + float3(1, 0, 1)), f.x),
                     lerp(PerfumeHash(i + float3(0, 1, 1)), PerfumeHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

float3 PerfumeToneWeights()
{
    // Before a world sets it (Scene view), show dawn.
    return dot(_PerfumeTone.xyz, 1.0) < 0.01 ? float3(1, 0, 0) : _PerfumeTone.xyz;
}

// Group: 0 entrance, 1 world, 2/3/4 world Top/Heart/Base spawn group (stays once shown), 5/6/7 shown only
// during Top/Heart/Base, 9 never dissolves.
float PerfumeDissolveAmount(float group)
{
    if (group > 8.5) return 0.0;
    if (group < 0.5) return _PerfumeDissolve.x;
    float world = _PerfumeDissolve.y;
    if (group < 1.5) return world;
    if (group > 4.5)
    {
        float3 tone = PerfumeToneWeights();
        return max(world, 1.0 - (group < 5.5 ? tone.x : (group < 6.5 ? tone.y : tone.z)));
    }
    float reveal = group < 2.5 ? _PerfumeReveal.x : (group < 3.5 ? _PerfumeReveal.y : _PerfumeReveal.z);
    return max(world, 1.0 - reveal);
}

// True while this layer takes part in the entrance/world swap (not a spawn group appearing on its own).
bool PerfumeIsSwap(float group, float amount)
{
    return group < 0.5 || _PerfumeDissolve.y >= amount - 0.0001;
}

// The glow the view fades through. PerfumeWorldManager sets _PerfumeHazeColor; keep it equal to the Core camera's
// background colour, so the very first fade-in (with no world behind the entrance) is seamless as well.
float3 PerfumeGlowColor()
{
    return dot(_PerfumeHazeColor.rgb, 1.0) < 0.01 ? float3(0.86, 0.81, 0.72) : _PerfumeHazeColor.rgb;
}

// 0..1: how far this layer has faded into the glow (0 outside a swap and for group 9).
float PerfumeGlowAmount(float group)
{
    float amount = PerfumeDissolveAmount(group);
    if (amount <= 0.0001 || !PerfumeIsSwap(group, amount)) return 0.0;
    return smoothstep(0.0, PERFUME_GLOW_FULL, amount);
}

// Clips dissolved fragments; returns 0..1 edge glow for fragments close to the dissolve front.
// During the entrance/world swap there is no pattern: the layer is cut away whole once it has become plain glow
// (and returns no edge). A spawn group appearing on its own keeps the noise on its world position, as before.
float PerfumeDissolveClip(float group, float3 positionWS, float scale)
{
    float amount = PerfumeDissolveAmount(group);
    if (amount <= 0.0001) return 0.0;
    if (PerfumeIsSwap(group, amount))
    {
        clip(PERFUME_SWAP_CUT - amount);
        return 0.0;
    }
    float3 p = positionWS * scale;
    float n = 0.65 * PerfumeNoise(p) + 0.35 * PerfumeNoise(p * 3.7);
    float v = n - amount * 1.06 + 0.03;
    clip(v);
    return saturate(1.0 - v / 0.035) * step(0.001, amount);
}

// Less than one brightness step of the screen, up or down from pixel to pixel: a slow gradient (the light on the
// boutique's wall) then runs smoothly instead of in bands. The colour is linear, the screen's steps are sRGB.
float3 PerfumeDither(float3 color, float2 pixel)
{
    float noise = frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715)))) - 0.5;
    return max(0.0, color + noise / 255.0 * 2.275 * pow(max(color, 0.0001), 0.5833));
}

// The transition haze, then the fade into the glow. Call it last, after fog.
float3 PerfumeHaze(float3 color, float group)
{
    if (group > 8.5) return color;
    color = lerp(color, _PerfumeHazeColor.rgb, saturate(_PerfumeDissolve.z));
    return lerp(color, PerfumeGlowColor(), PerfumeGlowAmount(group));
}

#endif
