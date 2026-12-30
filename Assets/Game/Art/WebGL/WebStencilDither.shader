Shader "Hidden/TrashEmpire/WebStencilDither"
{
    Properties
    {
        _StencilRefDitherMask ("Reference", Int) = 0
        _StencilWriteDitherMask ("Write mask", Int) = 0
    }
    SubShader
    {
        Pass
        {
            Name "StencilDitherMaskSeed"
            Cull Off ZWrite Off ZTest Always ColorMask 0
            Stencil
            {
                Ref [_StencilRefDitherMask]
                WriteMask [_StencilWriteDitherMask]
                Comp Always
                Pass Replace
            }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Seed
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            uint _StencilDitherPattern;
            half4 Seed(Varyings input) : SV_Target
            {
                // URP's three stencil draws use the 2x2 pattern [0,3; 2,1].
                uint2 cell = uint2(input.positionCS.xy) & 1u;
                uint index = cell.y == 0u ? 3u * cell.x : 2u - cell.x;
                if (index != _StencilDitherPattern) discard;
                return 0;
            }
            ENDHLSL
        }
    }
}
