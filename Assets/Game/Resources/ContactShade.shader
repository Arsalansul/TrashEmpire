Shader "TrashEmpire/ContactShade" {
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Cull Off
 Offset -1, -1
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V { float4 p:SV_POSITION; half2 uv:TEXCOORD0; };
 V vert(float3 p:POSITION,float2 uv:TEXCOORD0){
 V o;
 o.p=TransformObjectToHClip(p);
 o.uv=uv*2-1;
 return o;
 }
 half4 frag(V i):SV_Target {
 half a=1-smoothstep(.08h,1.0h,dot(i.uv,i.uv));
 return half4(.045h,.034h,.068h,.42h*a);
 }
 ENDHLSL
 }
 }
}
