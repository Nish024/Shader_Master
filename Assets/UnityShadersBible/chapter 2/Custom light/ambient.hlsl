void Custom_ambient_float (
in float3 BaseColor,
in float3 Sky,
in float3 Equator,
in float3 Ground,
in float3 Normal,
out float3 Out)
{
    float t = Normal.y * 0.5 + 0.5;
    float t_AB = saturate(t * 2.0);
    float t_BC = saturate((t - 0.5) * 2.0);
    float3 color_AB = lerp(Ground, Equator, t_AB);
    float3 color_BC = lerp(color_AB, Sky, t_BC);
    Out = BaseColor * color_BC;
}



