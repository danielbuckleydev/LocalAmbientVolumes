
// Has Unity read this file?
// If not defined, then read this block (#endif at bottom).
#ifndef LOCAL_AMBIENT_VOLUMES_INCLUDED 

// Include this file when compiling.
#define LOCAL_AMBIENT_VOLUMES_INCLUDED

struct Volume
{
    float4x4 worldToLocal;  // 64 bytes
    float4 halfExtents;     // 16 bytes
    float4 sky;             // 16 bytes
    float4 ground;          // 16 bytes
    float inverseBlendDistance; // 4 bytes
                            // = 116 bytes stride
};

StructuredBuffer<Volume> _LAV_Volumes; // Data of all volumes in the scene.
int _LAV_Count; // How many volumes there are.

float LAV_Weight(float3 positionWS, Volume v)
{
    // Convert pos to volume's local space.
    float3 localPos = mul(v.worldToLocal, float4(positionWS, 1.0)).xyz;
    
    // How far out the bounds the pos sits along all axis.
    float3 outside = max(abs(localPos) - v.halfExtents.xyz, 0.0);
    
    // Get total distance sticking out.
    float distanceOutside = length(outside);

    // LINEAR
    //return 1.0 - saturate(distanceOutside * v.inverseBlendDistance);

    // HERMITE SMOOTH STEP
    return 1.0 - smoothstep(0.0, 1.0, distanceOutside * v.inverseBlendDistance);
}


float3 LAV_Apply (float3 positionWS, float3 normalWS, float3 ambientGI)
{   
    if (_LAV_Count <= 0)
        return ambientGI;

    // Determine how much of the sky color is used.
    // 0 = all ground, 1 = all sky, 0.5 = 50/50
    // Converts y normal from range of -1 to 1 --> 0 to 1
    float skyWeight = saturate(normalWS.y * 0.5 + 0.5); // saturate = clamp01

    [loop]
    for (int i = 0; i < _LAV_Count; i++)
    {
        Volume v = _LAV_Volumes[i];
        
        // Calculate volume weight at this position.
        float weight = LAV_Weight(positionWS, v);
        
        if (weight <= 0.0)
            continue;

        // Get ambient light from that volume.
        float3 ambient = lerp(v.ground.rgb, v.sky.rgb, skyWeight);
        
        ambientGI = lerp(ambientGI, ambient, weight);
    }

    return ambientGI;
}

#endif
