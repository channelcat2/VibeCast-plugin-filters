using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;

namespace VibeCast.Filters.Tests;

/// <summary>Draws filters without a window, and reads back what they drew.</summary>
internal sealed class Bench : IDisposable
{
    public readonly ID3D11Device Device;
    public readonly ID3D11DeviceContext Context;
    /// <summary>With VIBECAST_SHOTS, a folder, the pictures of the tests are kept there.</summary>
    public static readonly string? Shots = Environment.GetEnvironmentVariable("VIBECAST_SHOTS");

    public Bench()
    {
        // The software renderer is the fallback, for computers without a graphics card. VIBECAST_SOFTWARE=1 asks for it.
        if (Environment.GetEnvironmentVariable("VIBECAST_SOFTWARE") == "1" || D3D11.D3D11CreateDevice(null, DriverType.Hardware, DeviceCreationFlags.BgraSupport, [FeatureLevel.Level_11_0], out Device!, out Context!).Failure)
            D3D11.D3D11CreateDevice(null, DriverType.Warp, DeviceCreationFlags.BgraSupport, [FeatureLevel.Level_11_0], out Device!, out Context!).CheckError();
    }

    public void Dispose() { Context.Dispose(); Device.Dispose(); }

    /// <summary>A picture as a texture, from bytes in the order blue, green, red, alpha.</summary>
    public ID3D11ShaderResourceView Load(int width, int height, byte[] bgra)
    {
        var pin = GCHandle.Alloc(bgra, GCHandleType.Pinned);
        try
        {
            using var t = Device.CreateTexture2D(new Texture2DDescription(Format.B8G8R8A8_UNorm, (uint)width, (uint)height, 1, 1, BindFlags.ShaderResource), [new SubresourceData(pin.AddrOfPinnedObject(), (uint)width * 4)]);
            return Device.CreateShaderResourceView(t);
        }
        finally { pin.Free(); }
    }

    public static (int Width, int Height, byte[] Bgra) Open(string file)
    {
        var b = new FormatConvertedBitmap(BitmapFrame.Create(new Uri(Path.GetFullPath(file)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad), PixelFormats.Bgra32, null, 0);
        var bytes = new byte[b.PixelWidth * b.PixelHeight * 4];
        b.CopyPixels(bytes, b.PixelWidth * 4, 0);
        return (b.PixelWidth, b.PixelHeight, bytes);
    }

    /// <summary>What the filter makes of a picture. In HDR the numbers are nits, else light from 0 to 1. Three for each pixel.</summary>
    public (float[] Light, double Milliseconds) Draw(VideoFilter filter, FilterChoice choice, (int Width, int Height, byte[] Bgra) picture, int width, int height, int lines = 0, int columns = 0,
        FrameColour to = FrameColour.Sdr, float white = 200, float peak = 1000, int times = 1, string? shot = null, bool boxed = false, (int W, int H) made = default)
    {
        using var source = Load(picture.Width, picture.Height, picture.Bgra);
        using var texture = Device.CreateTexture2D(new Texture2DDescription(to == FrameColour.Pq ? Format.R10G10B10A2_UNorm : Format.R8G8B8A8_UNorm, (uint)width, (uint)height, 1, 1, BindFlags.RenderTarget));
        using var target = Device.CreateRenderTargetView(texture);
        using var pass = filter.Create(Device.NativePointer);
        var w = boxed ? height * 4f / 3 : width;
        var values = filter.Values(choice);
        using var query = Device.CreateQuery(new QueryDescription(QueryType.Event));
        double ms = 0;
        for (var i = 0; i < times + (times > 1 ? 10 : 0); i++)
        {
            var frame = new FilterFrame
            {
                Context = Context.NativePointer, Source = source.NativePointer, SourceWidth = picture.Width, SourceHeight = picture.Height, SourceW = picture.Width, SourceH = picture.Height,
                Target = target.NativePointer, TargetWidth = width, TargetHeight = height, X = (width - w) / 2, W = w, H = height, From = FrameColour.Sdr, To = to, WhiteNits = white, PeakNits = peak,
                Lines = lines, Columns = columns, Time = i / 60.0, Number = i, MadeWidth = made.W, MadeHeight = made.H,
            };
            var clock = Stopwatch.StartNew();
            pass.Draw(frame, values);
            if (times > 1)
            {
                Context.End(query);
                while (!Context.IsDataAvailable(query)) Thread.SpinWait(50);
                if (i >= 10) ms += clock.Elapsed.TotalMilliseconds / times;
            }
        }
        return (Read(texture, width, height, to, white, shot), ms);
    }

    private float[] Read(ID3D11Texture2D texture, int width, int height, FrameColour to, float white, string? shot)
    {
        using var copy = Device.CreateTexture2D(new Texture2DDescription(texture.Description.Format, (uint)width, (uint)height, 1, 1, BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));
        Context.CopyResource(copy, texture);
        var map = Context.Map(copy, 0, MapMode.Read);
        var light = new float[width * height * 3];
        var curve = Enumerable.Range(0, 1024).Select(i => to == FrameColour.Pq ? Nits(i / 1023.0) : MathF.Pow(i / 255f, 2.2f)).ToArray();
        unsafe
        {
            Parallel.For(0, height, y =>
            {
                var row = (uint*)(map.DataPointer + y * (nint)map.RowPitch);
                for (var x = 0; x < width; x++)
                    for (var c = 0; c < 3; c++) light[(y * width + x) * 3 + c] = curve[to == FrameColour.Pq ? row[x] >> (10 * c) & 1023 : row[x] >> (8 * c) & 255];
            });
        }
        Context.Unmap(copy, 0);
        if (Shots is not null && shot is not null)
        {
            // HDR is shown darker, so that its brightest parts fit.
            var top = to == FrameColour.Pq ? white * 3 : 1;
            var bytes = light.Select(l => (byte)Math.Clamp(MathF.Pow(l / top, 1 / 2.2f) * 255 + 0.5f, 0, 255)).ToArray();
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(BitmapSource.Create(width, height, 96, 96, PixelFormats.Rgb24, null, bytes, width * 3)));
            Directory.CreateDirectory(Shots);
            using var file = File.Create(Path.Combine(Shots, shot + ".png"));
            png.Save(file);
        }
        return light;
    }

    private static float Nits(double v)
    {
        var p = Math.Pow(v, 1 / 78.84375);
        return (float)(10000 * Math.Pow(Math.Max(p - 0.8359375, 0) / (18.8515625 - 18.6875 * p), 1 / 0.1593017578125));
    }
}
