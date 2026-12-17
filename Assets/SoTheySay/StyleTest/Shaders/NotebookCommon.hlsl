// Shared look for the "Coloured in" style test: noise, crayon, the night wash and Pip's torchlight.
#ifndef NOTEBOOK_COMMON_INCLUDED
#define NOTEBOOK_COMMON_INCLUDED

// Set once a frame by StyleTestDirector (NotebookGlobals.cs).
float _NB_Night;         // 0 day .. 1 night (page washed biro blue)
float4 _NB_Torch;        // xy: Pip on screen (0..1), z: radius as a fraction of screen height, w: aspect
float _NB_Warm;          // 0 .. 1 evening warmth of the paper
float _NB_Time;          // time stepped at 8 fps, for line boil
float4 _NB_NightPaper;   // linear
float4 _NB_NightInk;     // linear
float4 _NB_WarmPaper;    // linear multiplier for warm paper

float NB_Hash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float NB_Noise(float3 x)
{
    float3 i = floor(x);
    float3 f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(NB_Hash(i + float3(0, 0, 0)), NB_Hash(i + float3(1, 0, 0)), f.x),
                     lerp(NB_Hash(i + float3(0, 1, 0)), NB_Hash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(NB_Hash(i + float3(0, 0, 1)), NB_Hash(i + float3(1, 0, 1)), f.x),
                     lerp(NB_Hash(i + float3(0, 1, 1)), NB_Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

float NB_Noise2(float2 p) { return NB_Noise(float3(p, 0.37)); }

float NB_Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

// Crayon coverage (0..1) for a stroke coordinate `u` (strokes run across it) and a grain position.
float NB_Crayon(float u, float3 grainPos)
{
    float band = abs(frac(u) - 0.5);
    float aa = max(fwidth(u), 1e-4);
    float stroke = 1.0 - smoothstep(0.30 - aa, 0.42 + aa, band);
    float grain = NB_Noise(grainPos) * 0.55 + NB_Noise(grainPos * 2.3 + 7.1) * 0.45;
    return saturate(0.34 + 0.66 * stroke * smoothstep(0.22, 0.62, grain));
}

// Torchlight mask: 1 inside the circle around Pip, 0 outside. Edge wobbles like crayon.
float NB_TorchMask(float2 screenUV)
{
    float2 d = screenUV - _NB_Torch.xy;
    d.x *= _NB_Torch.w;
    float ang = atan2(d.y, d.x);
    float r = _NB_Torch.z * (1.0 + 0.035 * sin(ang * 7.0 + 1.3) + 0.02 * sin(ang * 13.0));
    float dist = length(d);
    return 1.0 - smoothstep(r - 0.004, r + 0.004, dist);
}

// The night page: paper becomes deep biro blue, ink becomes pale blue, colours keep a little hue.
float3 NB_NightOf(float3 c)
{
    float l = pow(saturate(NB_Luma(c)), 1.0 / 2.2);
    float3 night = lerp(_NB_NightInk.rgb, _NB_NightPaper.rgb, smoothstep(0.22, 0.88, l));
    float3 chroma = c - NB_Luma(c);
    return max(night + chroma * 0.25, 0);
}

// Applies evening warmth, the night wash, the torchlight and a little paper grain.
float3 NB_Finish(float3 c, float2 screenUV, float2 pixel)
{
    float3 warmC = c * lerp(float3(1, 1, 1), _NB_WarmPaper.rgb, _NB_Warm);
    float torch = NB_TorchMask(screenUV);
    float3 lit = c * float3(1.04, 0.98, 0.80);   // torchlight: warm, from the day colours
    float3 night = NB_NightOf(c);               // from the day colours, so evening warmth can't tint it
    c = lerp(warmC, lerp(night, lit, torch), _NB_Night);
    float grain = NB_Noise(float3(pixel * 0.45, 3.0)) * 0.6 + NB_Noise(float3(pixel * 1.3, 9.0)) * 0.4;
    c *= 1.0 - 0.045 * grain;
    return c;
}

#endif
