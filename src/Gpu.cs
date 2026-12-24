using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.InteropServices;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Vortice.Mathematics;

namespace VibeCast.Filters;

/// <summary>What the shaders know, laid out as in common.hlsli.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct Constants
{
    public Vector2 SrcSize, DstSize;
    public Vector4 SrcRect, DstRect;
    public Vector2 Grid;
    public int From, To;
    public float White, Room, Time;
    public uint Number;
    public Parameters P;
    public Vector4 M0, M1, M2;
}

[System.Runtime.CompilerServices.InlineArray(8)]
internal struct Parameters { private Vector4 _first; }

/// <summary>A texture that one step draws and the next one reads.</summary>
internal sealed class Layer(ID3D11Device device, int width, int height, Format format = Format.R16G16B16A16_Float) : IDisposable
{
    public int Width => width;
    public int Height => height;
    public Format Format => format;
    public readonly ID3D11Texture2D Texture = Make(device, width, height, format);
    public ID3D11RenderTargetView Target => field ??= device.CreateRenderTargetView(Texture);
    public ID3D11ShaderResourceView View => field ??= device.CreateShaderResourceView(Texture);

    private static ID3D11Texture2D Make(ID3D11Device device, int width, int height, Format format) =>
        device.CreateTexture2D(new Texture2DDescription(format, (uint)width, (uint)height, 1, 1, BindFlags.RenderTarget | BindFlags.ShaderResource));

    public void Dispose()
    {
        Target.Dispose();
        View.Dispose();
        Texture.Dispose();
    }
}

/// <summary>The part of Direct3D that every filter needs, on one device.</summary>
internal abstract class Pass : IFilterPass
{
    private static readonly ConcurrentDictionary<string, byte[]> Code = [];
    protected readonly ID3D11Device Device;
    private readonly ID3D11VertexShader _whole;
    private readonly ID3D11Buffer _constants;
    private readonly ID3D11SamplerState _smooth, _point;
    private readonly ID3D11RasterizerState _solid;
    private readonly Dictionary<string, ID3D11PixelShader> _shaders = [];
    private readonly ID3D11ShaderResourceView?[] _views = new ID3D11ShaderResourceView?[3];
    protected Constants C;
    /// <summary>For tools/Cost: told after each step.</summary>
    internal static Action<string>? Mark;

    protected Pass(nint device)
    {
        Marshal.AddRef(device);
        Device = new(device);
        _whole = Device.CreateVertexShader(Bytes("Whole"));
        _constants = Device.CreateBuffer(new BufferDescription((uint)Marshal.SizeOf<Constants>(), BindFlags.ConstantBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));
        _smooth = Device.CreateSamplerState(new SamplerDescription(Filter.MinMagMipLinear, TextureAddressMode.Clamp));
        _point = Device.CreateSamplerState(new SamplerDescription(Filter.MinMagMipPoint, TextureAddressMode.Clamp));
        _solid = Device.CreateRasterizerState(new RasterizerDescription(CullMode.None, FillMode.Solid));
    }

    private static byte[] Bytes(string name) => Code.GetOrAdd(name, static n =>
    {
        using var s = typeof(Pass).Assembly.GetManifestResourceStream(n)!;
        var b = new byte[s.Length];
        s.ReadExactly(b);
        return b;
    });

    private ID3D11PixelShader Shader(string name) => _shaders.TryGetValue(name, out var s) ? s : _shaders[name] = Device.CreatePixelShader(Bytes(name));

    public void Draw(in FilterFrame f, IReadOnlyDictionary<string, double> values)
    {
        // Borrowed for this call: the wrappers are made without a reference, and must not release one.
        var context = Borrow.Context(f.Context);
        var source = Borrow.View(f.Source);
        var target = Borrow.Target(f.Target);
        try
        {
            var white = f.WhiteNits > 0 ? f.WhiteNits : 203;
            C = new()
            {
                SrcSize = new(f.SourceWidth, f.SourceHeight), SrcRect = new(f.SourceX, f.SourceY, f.SourceW, f.SourceH), DstRect = new(f.X, f.Y, f.W, f.H),
                From = (int)f.From, To = (int)f.To, White = white, Room = f.To == FrameColour.Sdr ? 1 : Math.Max(1, f.PeakNits / white),
                Time = (float)(f.Time % 3600), Number = (uint)f.Number, M0 = new(1, 0, 0, 0), M1 = new(0, 1, 0, 0), M2 = new(0, 0, 1, 0),
            };
            // Of a film, as many columns as lines give in its shape; of a game, its own.
            C.Grid = new(f.Columns > 0 ? f.Columns : f.SourceW, f.Lines > 0 ? f.Lines : f.SourceH);
            context.VSSetShader(_whole);
            context.IASetInputLayout(null);
            context.IASetPrimitiveTopology(PrimitiveTopology.TriangleList);
            context.GSSetShader(null);
            context.HSSetShader(null);
            context.DSSetShader(null);
            context.RSSetState(_solid);
            context.OMSetBlendState(null);
            context.OMSetDepthStencilState(null);
            context.PSSetConstantBuffer(0, _constants);
            context.PSSetSampler(0, _smooth);
            context.PSSetSampler(1, _point);
            Draw(context, source, target, f, values);
            // Nothing stays bound, or whoever owns the target could not resize it.
            Array.Clear(_views);
            context.PSSetShaderResources(0, _views!);
            context.OMSetRenderTargets((ID3D11RenderTargetView?)null!);
        }
        finally
        {
            Borrow.Return(context);
            Borrow.Return(source);
            Borrow.Return(target);
        }
    }

    protected abstract void Draw(ID3D11DeviceContext context, ID3D11ShaderResourceView source, ID3D11RenderTargetView target, in FilterFrame f, IReadOnlyDictionary<string, double> v);

    /// <summary>One step: a shader over the whole of a target. With a part, only there, and the rest becomes black, which costs nothing.</summary>
    protected void Step(ID3D11DeviceContext context, string shader, ID3D11RenderTargetView target, int width, int height, ID3D11ShaderResourceView? source, ID3D11ShaderResourceView? a = null, ID3D11ShaderResourceView? b = null, (float X, float Y, float W, float H)? part = null)
    {
        C.DstSize = new(width, height);
        var map = context.Map(_constants, MapMode.WriteDiscard);
        unsafe { *(Constants*)map.DataPointer = C; }
        context.Unmap(_constants);
        // The old sources go first: one of them may be the new target.
        Array.Clear(_views);
        context.PSSetShaderResources(0, _views!);
        context.OMSetRenderTargets(target);
        var (x, y, w, h) = (0f, 0f, (float)width, (float)height);
        if (part is { } p && (p.X >= 1 || p.Y >= 1 || p.X + p.W <= width - 1 || p.Y + p.H <= height - 1))
        {
            context.ClearRenderTargetView(target, new Color4(0, 0, 0, 1));
            (x, y) = (MathF.Max(0, MathF.Floor(p.X)), MathF.Max(0, MathF.Floor(p.Y)));
            (w, h) = (MathF.Min(width, MathF.Ceiling(p.X + p.W)) - x, MathF.Min(height, MathF.Ceiling(p.Y + p.H)) - y);
        }
        context.RSSetViewport(new Viewport(x, y, w, h));
        (_views[0], _views[1], _views[2]) = (source, a, b);
        context.PSSetShaderResources(0, _views!);
        context.PSSetShader(Shader(shader));
        context.Draw(3, 0);
        Mark?.Invoke(shader);
    }

    /// <summary>A layer of this size, made again when the size changed.</summary>
    protected Layer Fit(ref Layer? layer, int width, int height, Format format = Format.R16G16B16A16_Float)
    {
        if (layer is not null && layer.Width == width && layer.Height == height && layer.Format == format) return layer;
        layer?.Dispose();
        return layer = new(Device, width, height, format);
    }

    public virtual void Dispose()
    {
        foreach (var s in _shaders.Values) s.Dispose();
        _whole.Dispose();
        _constants.Dispose();
        _smooth.Dispose();
        _point.Dispose();
        _solid.Dispose();
        Device.Dispose();
    }
}

/// <summary>Wrappers around objects that belong to someone else.</summary>
internal static class Borrow
{
    public static ID3D11DeviceContext Context(nint p) { Marshal.AddRef(p); return new(p); }
    public static ID3D11ShaderResourceView View(nint p) { Marshal.AddRef(p); return new(p); }
    public static ID3D11RenderTargetView Target(nint p) { Marshal.AddRef(p); return new(p); }
    public static void Return(SharpGen.Runtime.ComObject o) => o.Dispose();
}
