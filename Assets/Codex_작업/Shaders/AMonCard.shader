Shader "A-Mon/Card"
{
    Properties
    {
        [MainTexture]_BaseMap("앞면",2D)="white"{}
        _Back("뒷면",2D)="white"{}
        _Rim("테두리",Color)=(.85,.6,.17,1)
        _Fill("빈 자리 색",Color)=(.09,.035,.05,1)
        _Light("밝기",Range(0,2))=.62
        _Glow("발광",Range(0,1))=.06
        _RimGlow("테두리 발광",Range(0,3))=.45
        _Halo("강조",Range(0,1))=0
        _Turn("앞면 180도 회전",Float)=0
        _Slot("빈 자리",Float)=0
        _Size("너비 · 높이 · 모서리 · 테두리",Vector)=(.66,.88,.045,.017)
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest"}
        Cull Off
        HLSLINCLUDE
        #include "StageCommon.hlsl"
        TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_Back);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST,_Rim,_Fill,_Size;
        float _Light,_Glow,_RimGlow,_Halo,_Turn,_Slot;
        CBUFFER_END
        struct Input{float4 pos:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
        struct Pixel{float4 clip:SV_POSITION;float3 pos:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
        Pixel Vert(Input v){
            Pixel o;o.pos=TransformObjectToWorld(v.pos.xyz);o.n=TransformObjectToWorldNormal(v.n);
            o.clip=TransformWorldToHClip(o.pos);o.uv=v.uv;return o;
        }
        // Distance inside the rounded card outline. Negative is outside.
        float Inside(float2 uv){
            float2 q=abs(uv-.5)*_Size.xy-_Size.xy*.5+_Size.z;
            return _Size.z-length(max(q,0))-min(max(q.x,q.y),0);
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
            half4 Frag(Pixel i,bool front:SV_IsFrontFace):SV_Target{
                float d=Inside(i.uv);clip(d);
                half3 n=normalize(i.n)*(front?1:-1);
                half3 light=clamp(StageLight(i.pos,n,i.clip,.25),half3(.92,.9,.86),half3(1.66,1.64,1.6));
                float aa=max(fwidth(d),1e-5);
                half rim=1-smoothstep(_Size.w-aa,_Size.w+aa,d);
                half3 edge=_Rim.rgb*(light*.5+_RimGlow*(1+_Halo));
                half3 face;
                if(_Slot>.5)face=_Fill.rgb*light;
                else{
                    float2 uv=(i.uv-.5)*_Size.xy/(_Size.xy-_Size.w*2)*.976+.5;
                    if(front&&_Turn>.5)uv=1-uv;
                    if(!front)uv.x=1-uv.x;
                    half3 a=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb,b=SAMPLE_TEXTURE2D(_Back,sampler_BaseMap,uv).rgb;
                    face=front?a:b;
                    half3 paint=pow(saturate(face),1.2)*_Light;
                    face=paint*light+face*(_Glow+_Halo*.12);
                }
                return half4(lerp(face,edge,rim),1);
            }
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
            Pixel Shadow(Input v){
                Pixel o=Vert(v);
                o.clip=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.pos,float3(0,1,0),_LightDirection)));return o;
            }
            half4 Empty(Pixel i):SV_Target{clip(_Slot>.5?-1:Inside(i.uv));return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags{"LightMode"="DepthOnly"}
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            half Depth(Pixel i):SV_Target{clip(Inside(i.uv));return i.clip.z;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags{"LightMode"="DepthNormals"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Normals
            half4 Normals(Pixel i,bool front:SV_IsFrontFace):SV_Target{clip(Inside(i.uv));return half4(normalize(i.n)*(front?1:-1),0);}
            ENDHLSL
        }
    }
}
