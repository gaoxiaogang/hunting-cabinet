Shader "Shoot/TerrainTriplanar"
{
    Properties
    {
        _MainTex ("Sand", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.05
        _Scale ("World Scale", Float) = 13
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        // 峡谷的台地几乎是垂直的，平面投影 UV 会拉成木纹一样的条纹，
        // 所以按世界坐标做三平面混合：三个面各采一次再按法线权重叠加。
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness;
        float _Scale;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 blend = abs(normalize(IN.worldNormal));
            blend /= max(0.0001, blend.x + blend.y + blend.z);

            float3 p = IN.worldPos / max(0.001, _Scale);
            fixed4 cx = tex2D(_MainTex, p.zy);
            fixed4 cy = tex2D(_MainTex, p.xz);
            fixed4 cz = tex2D(_MainTex, p.xy);

            fixed3 albedo = cx.rgb * blend.x + cy.rgb * blend.y + cz.rgb * blend.z;
            o.Albedo = albedo * _Color.rgb;
            o.Smoothness = _Glossiness;
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
