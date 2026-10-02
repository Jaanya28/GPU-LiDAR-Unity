Shader "LiDAR/Depth"
{
    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Position of the LiDAR sensor in world space.
            float3 _LiDARSensorPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                // Convert object-space vertex position to world space.
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);

                // Convert world-space position to clip space.
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);

                return OUT;
            }

            float4 frag(Varyings IN) : SV_Target
            {
                // Calculate the real 3D distance from the LiDAR sensor
                // to the visible surface point.
                float distanceFromSensor =
                    distance(
                        IN.positionWS,
                        _LiDARSensorPosition
                    );

                // Convert distance to the 0-1 range expected by
                // the compute shader.
                float normalizedDistance =
                    saturate(
                        distanceFromSensor / 100.0
                    );

                // Store the normalized range in the red channel.
                return float4(
                    normalizedDistance,
                    normalizedDistance,
                    normalizedDistance,
                    1.0
                );
            }

            ENDHLSL
        }
    }
}