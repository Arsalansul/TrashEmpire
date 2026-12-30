Shader "TrashEmpire/Daylight" {
 Properties {
    [NoScaleOffset] _CityLight ("Baked face lighting", 2D) = "gray" {}
    [NoScaleOffset] _CityShade ("Baked city occluders", 2D) = "black" {}
    _Projection ("Sun projection", Vector) = (0,0,0,0)
 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" }
 Pass {
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_CityLight); SAMPLER(sampler_CityLight);
 TEXTURE2D(_CityShade); SAMPLER(sampler_CityShade);
 CBUFFER_START(UnityPerMaterial)
 float4 _Projection;
 CBUFFER_END
 struct V {float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 c:COLOR; half paving:TEXCOORD1; float2 shade:TEXCOORD2;};
 V vert(float3 p:POSITION,float3 n:NORMAL,half4 c:COLOR){
 V o;
 o.w=TransformObjectToWorld(p);
 o.p=TransformWorldToHClip(o.w);
 n=TransformObjectToWorldNormal(n);
 o.paving=(o.w.y>=0 && o.w.y<.14 && n.y>.98 && c.r>.8 && c.g>.46 && c.b>.25 && c.r>c.g*1.08 && c.g>c.b*1.1) ? 1 : 0;
 float2 oct=n.xy/max(dot(abs(n),float3(1,1,1)),.0001);
 if(n.z<0) oct=(1-abs(oct.yx))*lerp(-1.0,1.0,step(0,oct));
 half4 light=SAMPLE_TEXTURE2D_LOD(_CityLight,sampler_CityLight,oct*.5+.5,0);
 half baseShade=1-.29h*(1-abs(n.y))*saturate(1-o.w.y*.65);
 half sheen=light.a*saturate(o.w.y-.18)*.11h;
 // CrewMotion stores part IDs below 32, environment AO occupies 32..255.
 half visibility=c.a>=.125h ? lerp(.34h,1.0h,(c.a*255.h-32.h)/223.h) : 1.0h;
 o.c=(c.rgb*light.rgb*2+sheen)*baseShade*visibility;
 o.shade=(o.w.xz-_Projection.xy*o.w.y+float2(80,58))*_Projection.zw;
 return o;
 }
 half4 frag(V i):SV_Target{
 half height=SAMPLE_TEXTURE2D(_CityShade,sampler_CityShade,i.shade).r*16;
 half shade=saturate((height-i.w.y-.105)*9);
 float2 tile=abs(frac(i.w.xz)-.5);
 float2 pixel=max(fwidth(i.w.xz),.001);
 float2 seam=saturate((tile-.48)/pixel+.5);
 i.c*=1-.12*i.paving*max(seam.x,seam.y)*saturate(1-4*max(pixel.x,pixel.y));
 return half4(i.c*lerp(half3(1,1,1),half3(.49,.59,.76),shade),1);
 }
 ENDHLSL
 }
 }
}
