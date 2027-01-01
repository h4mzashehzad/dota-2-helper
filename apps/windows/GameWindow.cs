using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using Windows.Graphics.Imaging;
using WinRT;

namespace Helper;

// Desktop interop for Windows.Graphics.Capture. No desktop/display capture path.
sealed class GameWindow : IDisposable
{
    const DirectXPixelFormat Format = DirectXPixelFormat.B8G8R8A8UIntNormalized;
    readonly nint handle;
    readonly GraphicsCaptureItem item;
    readonly IDirect3DDevice device;
    readonly Direct3D11CaptureFramePool pool;
    readonly GraphicsCaptureSession session;
    volatile bool closed;
    long lastFrame;
    Pixels? buffer;
    public bool Active => !closed && IsForeground(handle);

    static bool IsForeground(nint hwnd) => hwnd != 0 && GetForegroundWindow() == hwnd && !IsIconic(hwnd);

    public static nint Find(string exe)
    {
        var hwnd = GetForegroundWindow();
        if (!IsForeground(hwnd)) return 0;
        GetWindowThreadProcessId(hwnd, out var pid);
        if (pid == 0) return 0;
        using var process = Process.GetProcessById((int)pid);
        return process.MainWindowHandle == hwnd && process.ProcessName.Equals("dota2", StringComparison.OrdinalIgnoreCase)
            && string.Equals(process.MainModule?.FileName, exe, StringComparison.OrdinalIgnoreCase) ? hwnd : 0;
    }

    public GameWindow(nint hwnd)
    {
        if (!GraphicsCaptureSession.IsSupported()) throw new NotSupportedException();
        handle = hwnd;
        item = ItemForWindow(hwnd);
        item.Closed += OnClosed;
        device = CreateDevice();
        pool = Direct3D11CaptureFramePool.CreateFreeThreaded(device, Format, 2, item.Size);
        session = pool.CreateCaptureSession(item);
        session.IsCursorCaptureEnabled = false;
        session.StartCapture();
    }

    void OnClosed(GraphicsCaptureItem sender, object args) => closed = true;

    public async Task<Pixels?> Read()
    {
        if (!Active) return null;
        using var frame = pool.TryGetNextFrame();
        if (frame == null || frame.SystemRelativeTime.Ticks <= lastFrame) return null;
        lastFrame = frame.SystemRelativeTime.Ticks;
        var size = frame.ContentSize;
        if (size.Width != frame.Surface.Description.Width || size.Height != frame.Surface.Description.Height ||
            buffer != null && (buffer.Width != size.Width || buffer.Height != size.Height))
        {
            closed = true; // Recreate against the new window dimensions on the next tick.
            return null;
        }
        using var image = await SoftwareBitmap.CreateCopyFromSurfaceAsync(frame.Surface);
        if (!Active || image.BitmapPixelFormat != BitmapPixelFormat.Bgra8) return null;
        // One consumer reads and clears the buffer before requesting the next frame.
        // Reuse the allocation rather than creating 32 MiB of garbage per 4K sample.
        buffer ??= new Pixels(image.PixelWidth, image.PixelHeight);
        image.CopyToBuffer(buffer.Data.AsBuffer());
        return buffer;
    }

    public void Dispose()
    {
        if (buffer != null) Array.Clear(buffer.Data);
        item.Closed -= OnClosed;
        session.Dispose();
        pool.Dispose();
        device.Dispose();
    }

    static GraphicsCaptureItem ItemForWindow(nint hwnd)
    {
        const string name = "Windows.Graphics.Capture.GraphicsCaptureItem";
        Marshal.ThrowExceptionForHR(WindowsCreateString(name, name.Length, out var hstring));
        try
        {
            var factoryId = typeof(IItemInterop).GUID;
            Marshal.ThrowExceptionForHR(RoGetActivationFactory(hstring, ref factoryId, out var factory));
            try
            {
                var iid = new Guid("79C3F95B-31F7-4EC2-A464-632EF5D30760");
                var ptr = factory.CreateForWindow(hwnd, ref iid);
                try { return MarshalInterface<GraphicsCaptureItem>.FromAbi(ptr); }
                finally { Marshal.Release(ptr); }
            }
            finally { Marshal.ReleaseComObject(factory); }
        }
        finally { WindowsDeleteString(hstring); }
    }

    static IDirect3DDevice CreateDevice()
    {
        Marshal.ThrowExceptionForHR(D3D11CreateDevice(0, 1, 0, 32, 0, 0, 7, out var d3d, 0, 0));
        try
        {
            var iid = new Guid("54EC77FA-1377-44E6-8C32-88FD5F44C84C");
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(d3d, in iid, out var dxgi));
            try
            {
                Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi, out var ptr));
                try { return MarshalInterface<IDirect3DDevice>.FromAbi(ptr); }
                finally { Marshal.Release(ptr); }
            }
            finally { Marshal.Release(dxgi); }
        }
        finally { Marshal.Release(d3d); }
    }

    [ComImport, Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IItemInterop { nint CreateForWindow(nint window, ref Guid iid); }

    [DllImport("combase.dll")] static extern int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string value, int length, out nint hstring);
    [DllImport("combase.dll")] static extern int WindowsDeleteString(nint hstring);
    [DllImport("combase.dll")] static extern int RoGetActivationFactory(nint name, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IItemInterop factory);
    [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(nint adapter, int driver, nint software, uint flags, nint levels, uint count, uint sdk, out nint device, nint level, nint context);
    [DllImport("d3d11.dll")] static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgi, out nint device);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
}
