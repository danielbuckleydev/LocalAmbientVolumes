using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

[ExecuteAlways]
public class AmbientVolumeManager : MonoBehaviour
{
    private struct VolumeGPUData
    {
        public Matrix4x4 worldToLocal;
        public Vector4 halfExtents;
        public Vector4 sky;
        public Vector4 ground;
        public float inverseBlendDistance;
    }

    [SerializeField, Min(1)] private int maxVolumes = 32;

    private static readonly HashSet<AmbientVolume> allVolumes = new HashSet<AmbientVolume>();
    private readonly List<AmbientVolume> sortedVolumes = new List<AmbientVolume>();

    // Total size (bytes) of each volume data we send to the GPU.
    private static readonly int stride = Marshal.SizeOf<VolumeGPUData>();

    // Shader property ID's.
    private static readonly int VolumesID = Shader.PropertyToID("_LAV_Volumes");
    private static readonly int CountID = Shader.PropertyToID("_LAV_Count");

    private VolumeGPUData[] data;
    private GraphicsBuffer buffer;

    private static AmbientVolumeManager active;

    void OnEnable ()
    {
        if(active != null && active != this)
        {
            Debug.LogError("Only one AmbientVolumeManager can be active!", this);
            enabled = false;
            return;
        }

        active = this;
    }

    void OnDisable ()
    {
        if(active != this)
            return;

        active = null;
        ReleaseBuffer();
        Shader.DisableKeyword("_LAV_ENABLED");
    }

    public static void Register (AmbientVolume volume)
    {
        allVolumes.Add(volume);
    }

    public static void Unregister (AmbientVolume volume)
    {
        allVolumes.Remove(volume);
    }

    void CreateBuffer (int capacity)
    {
        data = new VolumeGPUData[capacity];
        buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, capacity, stride);
        Shader.SetGlobalBuffer(VolumesID, buffer);
    }

    void ReleaseBuffer ()
    {
        Shader.SetGlobalInt(CountID, 0);
        buffer?.Dispose();
        buffer = null;
    }

    void EnsureBuffer ()
    {
        int capacity = Mathf.Max(maxVolumes, 1);
        
        // Ignore if buffer exists and capacity hasn't changed.
        if(buffer != null && buffer.count == capacity)
            return;

        ReleaseBuffer();
        CreateBuffer(capacity);
    }

    void SortVolumes ()
    {
        sortedVolumes.Clear();

        // Only use a volume if it exists and is active.
        foreach(AmbientVolume volume in allVolumes)
        {
            if(volume != null && volume.isActiveAndEnabled)
                sortedVolumes.Add(volume);
        }

        // Sort the volumes from lowest to highest priority.
        sortedVolumes.Sort((a, b) =>
        {
            if(a.Priority == b.Priority)
                return a.GetEntityId().CompareTo(b.GetEntityId());

            return a.Priority.CompareTo(b.Priority);
        });
    }

    void UploadVolumes ()
    {
        // If there are more volumes than expected, skip over the lower priority ones.
        int count = Mathf.Min(sortedVolumes.Count, buffer.count);
        int first = sortedVolumes.Count - count;

        for(int i = 0; i < count; i++)
        {
            AmbientVolume volume = sortedVolumes[first + i];

            data[i] = new VolumeGPUData
            {
                worldToLocal = volume.transform.worldToLocalMatrix,
                halfExtents = volume.HalfExtents,
                sky = volume.Sky,
                ground = volume.Ground,
                inverseBlendDistance = volume.InverseBlendDistance
            };
        }

        if(count > 0)
            buffer.SetData(data, 0, 0, count);

        Shader.SetGlobalInt(CountID, count);

        if(count > 0)
            Shader.EnableKeyword("_LAV_ENABLED");
        else
            Shader.DisableKeyword("_LAV_ENABLED");
    }

    void LateUpdate ()
    {
        EnsureBuffer();
        SortVolumes();
        UploadVolumes();
    }

}
