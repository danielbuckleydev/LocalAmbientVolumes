using UnityEngine;

[ExecuteAlways]
public class AmbientVolume : MonoBehaviour
{
    [Header("Shape")]
    [SerializeField] private Vector3 size = Vector3.one;
    [SerializeField] private float blendDistance = 1.0f;

    [Header("Color")]
    [SerializeField, ColorUsage(false, true)] private Color skyColor = Color.lightSkyBlue;
    [SerializeField, ColorUsage(false, true)] private Color groundColor = Color.saddleBrown;

    [Header("Other")]
    [SerializeField, Min(0.0f)] private float intensity = 1.0f;
    [SerializeField] private int priority = 0;

    // Getters for GPU data
    public Vector4 HalfExtents => size * 0.5f;
    public Vector4 Sky => skyColor * intensity;
    public Vector4 Ground => groundColor * intensity;
    public float InverseBlendDistance => 1.0f / Mathf.Max(blendDistance, 0.0001f);
    public int Priority => priority;

    void OnEnable() => AmbientVolumeManager.Register(this);
    void OnDisable() => AmbientVolumeManager.Unregister(this);

    void OnDrawGizmosSelected ()
    {
        Matrix4x4 prevMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;

        // Volume Bounds
        Gizmos.color = Color.white;
        Gizmos.DrawWireCube(Vector3.zero, size);

        // Blend Distance
        Gizmos.color = new Color(1.0f, 1.0f, 1.0f, 0.3f);
        Gizmos.DrawWireCube(Vector3.zero, size + Vector3.one * blendDistance);

        Gizmos.matrix = prevMatrix;
    }
}
