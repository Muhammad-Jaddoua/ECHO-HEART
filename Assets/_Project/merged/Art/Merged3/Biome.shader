Shader "Echoheart/Merged3 Biome"
{
    Properties { _BaseColor("Tint", Color)=(1,1,1,1) _ZWrite("Depth write",Float)=0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_ZWrite]
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;};
            struct V {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half4 color:COLOR;};
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            V Vert(A input){V o;o.positionWS=TransformObjectToWorld(input.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(input.normalOS);o.color=input.color*_BaseColor;return o;}
            half4 Frag(V i):SV_Target
            {
                Light light=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half diffuse=saturate(dot(normalize(i.normalWS),light.direction))*.55h+.45h;
                half3 illumination=SampleSH(normalize(i.normalWS))*.5h+light.color*lerp(.55h,1.h,light.shadowAttenuation)*diffuse;
                half ripple=i.color.b>i.color.r+.25h?sin(i.positionWS.x*3+i.positionWS.z*2+_Time.y*1.5h)*.035h:0;
                return half4((i.color.rgb+ripple)*illumination,i.color.a);
            }
            ENDHLSL
        }
    }
}
