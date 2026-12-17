float schlick_fresnel(float f0, float u)
{
    return f0 + (1.0 - f0) * pow(1.0 - u, 5.0);
}

void Ashikhmin_float(
    in float3 Color,
    in float Specular,
    in float AU,
    in float AV,
    in float3 Normal,
    in float3 LightDirection,
    in float3 ViewDirection,
    in float3 Tangent,
    in float3 BiTangent,
    out float3 Out)
{
    
    float3 h = normalize(LightDirection + ViewDirection);
    float e = 1e-4;
    float NdotL = max(dot(Normal, LightDirection), e);
    float NdotV = max(dot(Normal, ViewDirection), e);
    float NdotH = max(dot(Normal, h), e);
    float VdotH = max(dot(ViewDirection, h), e);
    float HdotT = dot(h, Tangent);
    float HdotB = dot(h, BiTangent);
    float denom = max(1.0 - NdotH * NdotH, e);
    float exponent = (AU * HdotT * HdotT + AV * HdotB * HdotB) / denom;
    float3 specular = sqrt((AU + 1.0) * (AV + 1.0)) * pow(NdotH, exponent);
    specular /= (8.0 * PI) * VdotH * max(NdotL, NdotV);
    // 1
    float fresnel = schlick_fresnel(Specular, VdotH);
    // 2
    specular *= fresnel;
    // 3
    specular *= max(0.0, dot(Normal, LightDirection));
    // 4
    specular = saturate(specular);
    // 5
    specular *= Color;
    Out = specular;
}
