Shader "A-Mon/Stage"
{
    Properties
    {
        [MainTexture]_BaseMap("기본 그림",2D)="white"{}
        [MainColor]_Color("색",Color)=(1,1,1,1)
        _Tone("밝기 · 채도 · 발광 · 갈색",Vector)=(1,1,0,0)
        [Toggle]_Burn("쇼다운 맵 전환 사용",Float)=0
        _AngelMap("천사 그림",2D)="white"{}
        _AngelColor("천사 색",Color)=(1,1,1,1)
        _AngelTone("천사 밝기 · 채도 · 발광",Vector)=(1,1,0,0)
        _DevilMap("악마 그림",2D)="white"{}
        _DevilColor("악마 색",Color)=(1,1,1,1)
        _DevilTone("악마 밝기 · 채도 · 발광",Vector)=(1,1,0,0)
        [Toggle]_Painted("정점 색 사용",Float)=0
        _Sleeve("소매 색",Color)=(.12,.48,.3,1)
        _Toon("툰 음영",Range(0,1))=.55
        _Gloss("광택",Range(0,1))=0
        _Outline("외곽선 두께",Range(0,.04))=0
        _Ink("외곽선 색",Color)=(.165,.078,.063,1)
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "StageCommon.hlsl"
        TEXTURE2D(_BaseMap);TEXTURE2D(_AngelMap);TEXTURE2D(_DevilMap);SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST,_Color,_Tone,_AngelColor,_AngelTone,_DevilColor,_DevilTone,_Sleeve,_Ink;
        float _Burn,_Painted,_Toon,_Gloss,_Outline;
        CBUFFER_END
        struct Input{float4 pos:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float4 col:COLOR;};
        struct Pixel{float4 clip:SV_POSITION;float3 pos:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;half4 col:COLOR;};
        Pixel Vert(Input v){
            Pixel o;o.pos=TransformObjectToWorld(v.pos.xyz);o.n=TransformObjectToWorldNormal(v.n);
            o.clip=TransformWorldToHClip(o.pos);o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.col=v.col;return o;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            half4 Frag(Pixel i):SV_Target{
                half3 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half3 n=normalize(i.n);
                half3 col=Tone(tex*_Color.rgb,_Tone.x,_Tone.y);
                col=lerp(col,half3(.30,.10,.07),_Tone.w);
                half3 glow=tex*_Color.rgb*_Tone.z;
                if(_Painted>.5)col*=lerp(i.col.rgb,_Sleeve.rgb,i.col.a);
                half3 light=StageLight(i.pos,n,i.clip,_Toon);
                // Hands close to the lens keep a soft fill, so a backlit palm does not turn brown.
                if(_Painted>.5)light=max(light,half3(.80,.75,.72)*(.72+.28*saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.pos)))));
                half3 shade=col*light+glow;
                if(_Gloss>0){
                    half3 h=normalize(normalize(_StageLamp.xyz-i.pos)+GetWorldSpaceNormalizeViewDir(i.pos));
                    shade+=col*smoothstep(.55,.95,pow(saturate(dot(n,h)),28))*_Gloss;
                }
                if(_Burn>.5&&_StageTheme>.5){
                    bool devil=_StageTheme>1.5;
                    half3 next=devil?SAMPLE_TEXTURE2D(_DevilMap,sampler_BaseMap,i.uv).rgb*_DevilColor.rgb:SAMPLE_TEXTURE2D(_AngelMap,sampler_BaseMap,i.uv).rgb*_AngelColor.rgb;
                    half4 tone=devil?_DevilTone:_AngelTone;
                    half3 after=Tone(next,tone.x,tone.y)*light+next*tone.z;
                    float edge=_StageBurn.w-length(i.pos.xz-_StageBurn.xz)-1.8*Cloud(i.pos.xz*1.6+i.pos.y);
                    shade=lerp(shade,after,smoothstep(0,.05,edge));
                    half ember=smoothstep(-.10,0,edge)*(1-smoothstep(0,.60,edge));
                    shade+=(devil?half3(1,.22,.03):half3(1,.58,.14))*ember*2.4;
                }
                return half4(shade,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline" Tags{"LightMode"="SRPDefaultUnlit"}
            Cull Front
            HLSLPROGRAM
            #pragma vertex Ink
            #pragma fragment Fill
            float4 Ink(Input v):SV_POSITION{
                if(_Outline<=0)return float4(0,0,-10,1);
                float3 p=TransformObjectToWorld(v.pos.xyz)+TransformObjectToWorldNormal(v.n)*_Outline;
                return TransformWorldToHClip(p);
            }
            half4 Fill():SV_Target{return half4(_Ink.rgb,1);}
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags{"LightMode"="ShadowCaster"}
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Shadow
            #pragma fragment Empty
            float3 _LightDirection;
            float4 Shadow(Input v):SV_POSITION{
                float4 c=TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.pos.xyz),TransformObjectToWorldNormal(v.n),_LightDirection));
                return ApplyShadowClamping(c);
            }
            half4 Empty():SV_Target{return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags{"LightMode"="DepthOnly"}
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            half Depth(Pixel i):SV_Target{return i.clip.z;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags{"LightMode"="DepthNormals"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Normals
            half4 Normals(Pixel i):SV_Target{return half4(normalize(i.n),0);}
            ENDHLSL
        }
    }
}
