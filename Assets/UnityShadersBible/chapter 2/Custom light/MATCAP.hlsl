void Matcap_half (
in Texture2D<float4> Matcap,
in float3 Mask,
in float3 Normal,
in float3 Position,
in SamplerState SS,
out float3 Out)
{
    float3 projectedNormal = cross(Normal, normalize(Position));
    float2 matcapUV = float2(projectedNormal.y, projectedNormal.x * -1.0);
    matcapUV *= 0.5;
    matcapUV += 0.5;
    // 1
    half4 matcapColor = SAMPLE_TEXTURE2D(Matcap, SS, matcapUV);
    // 2
    matcapColor.rgb *= Mask;
    // 3
    Out = matcapColor.rgb;
}
