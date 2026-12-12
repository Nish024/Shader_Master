#ifndef GGX_HLSL_INCLUDED
#define GGX_HLSL_INCLUDED

float ggx_schlick_fresnel(float f0, float u)
{
    return f0 + (1.0 - f0) * pow(1.0 - u, 5.0);
}

float distribution(float a, float u)    
{
    float d = (u * u) * (a * a - 1.0) + 1.0;
    return (a * a) / (PI * d * d);
}

float geometry(float a, float u, float v)
{
    float k = (a + 1.0) * (a + 1.0) / 8.0;
    float gv = u / (u * (1.0 - k) + k);
    float gl = v / (v * (1.0 - k) + k);
    return gv * gl;
}

void GGX_float(
in float3 Color,
in float SpecularFactor,
in float Roughness,
in float3 Normal,
in float3 ViewDirection,
in float3 LightDirection,
out float3 Out)
{
    float3 h = normalize(ViewDirection + LightDirection);
    float NdotL = saturate(dot(Normal, LightDirection));
    float NdotV = saturate(dot(Normal, ViewDirection));
    float NdotH = saturate(dot(Normal, h));
    float VdotH = saturate(dot(ViewDirection, h));

    float a = Roughness * Roughness;
    float D = distribution(a, NdotH);
    float F = ggx_schlick_fresnel(SpecularFactor, VdotH);

    float G = geometry(a, NdotV, NdotL);
    float3 specular = (D * F * G) / (4.0 * NdotV * NdotL);
    specular *= Color;
    specular = saturate(specular);

    Out = specular;
}
#endif
