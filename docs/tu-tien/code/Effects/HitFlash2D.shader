// =====================================================================================
//  HIT FLASH 2D — nháy trắng sprite khi trúng đòn (URP 2D Sprite Unlit).
//
//  Dùng:
//    1. Tạo Material "M_HitFlash" từ shader này, gán vào SpriteRenderer.material (tạo bản riêng).
//    2. Trong code (EnemyAI.OnHitFeedback):
//         private static readonly int FlashID = Shader.PropertyToID("_FlashAmount");
//         private MaterialPropertyBlock _mpb;
//         _mpb ??= new MaterialPropertyBlock();
//         sr.GetPropertyBlock(_mpb);
//         _mpb.SetFloat(FlashID, 1f);          // 1 = trắng hoàn toàn, 0 = bình thường
//         sr.SetPropertyBlock(_mpb);
//       rồi lerp về 0 trong ~0.08s.
//
//  Vì sao MaterialPropertyBlock: mỗi quái dùng CÙNG 1 material ⇒ vẫn gộp draw call,
//  nhưng mỗi instance có giá trị _FlashAmount riêng. Nếu nhân bản material cho từng quái
//  (sr.material = new Material), draw call tăng theo số quái và không gộp được.
//
//  Ghi chú: đây là shader "sprite unlit" tối giản — đủ cho pixel art, không dùng lighting.
//  Nếu project đang bật 2D Lights, thay Sprite-Unlit bằng Sprite-Lit và giữ nguyên
//  đoạn flash ở fragment (ánh sáng do URP lo, ta chỉ cộng trắng).
// =====================================================================================
Shader "TuTien/HitFlash2D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _FlashColor ("Flash Color", Color) = (1,1,1,1)
        _FlashAmount ("Flash Amount", Range(0,1)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "HitFlash"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Color;
                float4 _FlashColor;
                float  _FlashAmount;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS);
                OUT.uv         = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color      = IN.color * _Color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                half4 col = tex * IN.color;

                // Cộng trắng theo _FlashAmount nhưng GIỮ alpha gốc (không làm sprite phình viền).
                col.rgb = lerp(col.rgb, _FlashColor.rgb, _FlashAmount);
                return col;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
