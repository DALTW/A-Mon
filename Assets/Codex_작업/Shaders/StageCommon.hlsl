#ifndef AMON_STAGE_COMMON
#define AMON_STAGE_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
// Written every frame by Stage3D. Positions are in world space.
float4 _StageLamp,_StageFill,_StageAim,_StageAmbient,_StageBurn;
float _StageTheme;

float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
float Noise(float2 p){
    float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
}
float Cloud(float2 p){return Noise(p)*.55+Noise(p*2.1+7)*.3+Noise(p*4.3+19)*.15;}
half3 Tone(half3 c,half value,half sat){
    half m=max(c.r,max(c.g,c.b));
    return max(0,lerp(half3(m,m,m),c,sat))*value;
}
// One warm lamp above the table, a weak fill and the hall's ambient, as in the v11 set.
half3 StageLight(float3 pos,half3 n,float4 clip,half toon){
    float4 shadow=TransformWorldToShadowCoord(pos);
    half lit=MainLightRealtimeShadow(shadow);
    float3 d=_StageLamp.xyz-pos;float d2=dot(d,d);d/=sqrt(d2);
    half ndl=saturate(dot(n,d));
    half cone=saturate(dot(d,normalize(_StageLamp.xyz-_StageAim.xyz)));
    half ramp=lerp(ndl,smoothstep(.34,.52,ndl)*.94,toon);
    half3 light=half3(1,.955,.89)*(_StageLamp.w/d2*cone*ramp*lit);
    d=_StageFill.xyz-pos;d2=dot(d,d);
    light+=half3(.86,.9,1)*(_StageFill.w/d2*saturate(dot(n,d/sqrt(d2))));
    half ao=1;
    #if defined(_SCREEN_SPACE_OCCLUSION)
    ao=SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(clip));
    #endif
    half pool=saturate(1-length(pos.xz-_StageAim.xz)*.055);
    light+=_StageAmbient.rgb*(.55+.45*n.y)*lerp(.6,1.25,pool);
    return light*lerp(.35,1,ao);
}
#endif
