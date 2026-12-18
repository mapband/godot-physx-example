using Godot;

namespace GodotPhysxExample;

/// <summary>
/// Cached render-time text for demo HUDs. Avoids synchronously waiting on the
/// render thread every frame when rendering is configured on a separate thread.
/// </summary>
public static class RenderTime
{
    private const ulong SeparateRefreshMsec = 500;
    private static float _cpu;
    private static float _gpu;
    private static long _readAt = -(long)SeparateRefreshMsec;

    private static void Refresh(Rid viewport)
    {
        ulong now = Time.GetTicksMsec();
        if (!RenderingServer.IsOnRenderThread() &&
            (long)now - _readAt < (long)SeparateRefreshMsec)
            return;

        _readAt = (long)now;
        _cpu = RenderingServer.ViewportGetMeasuredRenderTimeCpu(viewport) +
               RenderingServer.GetFrameSetupTimeCpu();
        _gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport);
    }

    public static string CpuGpu(Rid viewport)
    {
        Refresh(viewport);
        return $"render cpu {_cpu:F2} ms   gpu {_gpu:F2} ms";
    }

    public static string Gpu(Rid viewport)
    {
        Refresh(viewport);
        return $"render gpu {_gpu:F2} ms";
    }
}
