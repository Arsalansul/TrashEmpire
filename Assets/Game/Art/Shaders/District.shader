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
 struct V {float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 c:COLOR; half paving:TEXCOORD1;};
 V vert(float3 p:POSITION,float3 n:NORMAL,half4 c:COLOR){
 V o;
 o.w=TransformObjectToWorld(p);
 o.p=TransformWorldToHClip(o.w);
 n=TransformObjectToWorldNormal(n);
 // Only the warm, horizontal pavement near ground level gets tile joints.
 o.paving=(o.w.y>=0 && o.w.y<.14 && n.y>.98 && c.r>.8 && c.g>.46 && c.b>.25 && c.r>c.g*1.08 && c.g>c.b*1.1) ? 1 : 0;
 // Orthographic camera: the view direction is constant over each flat face.
 half3 sun=_MainLightPosition.xyz;
 half3 view=UNITY_MATRIX_V[2].xyz;
 half sky=saturate(n.y*.5h+.5h);
 half diffuse=saturate(dot(n,sun)*.94h+.06h);
 half3 fill=lerp(half3(.39,.28,.23),half3(.52,.61,.76),sky);
 half3 direct=half3(.84,.69,.49)*diffuse;
 half glint=saturate(dot(n,SafeNormalize(sun+view)));
 glint*=glint;
 glint*=glint;
 glint*=glint;
 // Keep the roadway matte and give the lower part of upright walls a darker base.
 half upright=1-abs(n.y);
 half baseShade=1-.29h*upright*saturate(1-o.w.y*.65);
 half sheen=glint*glint*saturate(o.w.y-.18)*.11h;
 // CrewMotion uses low alpha bytes as part IDs. Baked visibility occupies 32..255.
 half visibility=c.a>=.125h ? lerp(.34h,1.0h,(c.a*255.h-32.h)/223.h) : 1.0h;
 o.c=(c.rgb*(fill+direct)+sheen)*baseShade*visibility;
 return o;
 }
 half4 frag(V i):SV_Target{
 half s=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.w));
 float2 tile=abs(frac(i.w.xz)-.5);
 float2 pixel=max(fwidth(i.w.xz),.001);
 float2 seam=saturate((tile-.48)/pixel+.5);
 i.c*=1-.12*i.paving*max(seam.x,seam.y)*saturate(1-4*max(pixel.x,pixel.y));
 return half4(i.c*lerp(half3(.49,.59,.76),half3(1,1,1),s),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}

