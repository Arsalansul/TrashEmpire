Shader "Hidden/TrashEmpire/WebCopy"
{
    SubShader
    {
        // Blitter selects the single-sample path when the copy material has one pass.
        Pass
        {
            Name "Copy"
            Cull Off ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Copy
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            FRAMEBUFFER_INPUT_X_FLOAT(0);
            float4 Copy(Varyings input) : SV_Target
            {
                return LOAD_FRAMEBUFFER_INPUT_X(0, input.positionCS.xy);
            }
            ENDHLSL
        }
    }
}
