Shader "TrashEmpire/Daylight" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" }
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 struct V {float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 c:COLOR;};
 V vert(float3 p:POSITION,float3 n:NORMAL,half4 c:COLOR){
 V o;
 o.w=TransformObjectToWorld(p);
 o.p=TransformWorldToHClip(o.w);
 n=TransformObjectToWorldNormal(n);
 o.c=c.rgb*(0.68+0.12*n.y+0.42*saturate(dot(n,_MainLightPosition.xyz)));
 return o;
 }
 half4 frag(V i):SV_Target{
 half s=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w));
 return half4(i.c*lerp(half3(.57,.66,.82),half3(1,1,1),s),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}

