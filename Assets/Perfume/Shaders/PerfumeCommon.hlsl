#ifndef PERFUME_COMMON_INCLUDED
#define PERFUME_COMMON_INCLUDED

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

// Clips dissolved fragments; returns 0..1 edge glow for fragments close to the dissolve front.
// While the entrance and the world swap, both use noise on the view direction from the head, and the
// world uses its complement: every direction shows exactly one of the two, so no hole ever opens onto
// the empty background. A spawn group appearing on its own uses noise on its world position instead.
float PerfumeDissolveClip(float group, float3 positionWS, float scale)
{
    float amount = PerfumeDissolveAmount(group);
    if (amount <= 0.0001) return 0.0;
    bool swap = group < 0.5 || _PerfumeDissolve.y >= amount - 0.0001;
    float3 p = swap ? normalize(positionWS - _PerfumeHead.xyz) * 9.0 : positionWS * scale;
    float n = 0.65 * PerfumeNoise(p) + 0.35 * PerfumeNoise(p * 3.7);
    if (swap && group > 0.5) n = 1.0 - n;
    float v = n - amount * 1.06 + 0.03;
    clip(v);
    return saturate(1.0 - v / 0.035) * step(0.001, amount);
}

float3 PerfumeHaze(float3 color, float group)
{
    return group > 8.5 ? color : lerp(color, _PerfumeHazeColor.rgb, saturate(_PerfumeDissolve.z));
}

#endif
