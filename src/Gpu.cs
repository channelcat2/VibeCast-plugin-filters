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
internal abstract class Layer(int width, int height, bool full, int sheets = 1) : IDisposable
{
    public int Width => width;
    public int Height => height;
    /// <summary>Full floats, and not half ones.</summary>
    public bool Full => full;
    /// <summary>One step can write up to four textures at once, which are one layer.</summary>
    public int Sheets => sheets;
    public abstract void Dispose();
}

/// <summary>What carries out the steps of a filter.</summary>
internal interface IStage
{
    Layer Make(int width, int height, bool full, int sheets);
    /// <summary>One step: a shader over the whole of a layer. With a part, only there, and the rest becomes black, which costs nothing.</summary>
    /// <param name="to">Null is where the finished picture goes.</param>
    void Step(string shader, in Constants c, Layer? to, int width, int height, Layer? source, Layer? a, Layer? b, (float X, float Y, float W, float H)? part);
}

/// <summary>How a filter is put together from its steps, wherever they are carried out.</summary>
internal abstract class Recipe : IDisposable
{
    private IStage _stage = null!;
    /// <summary>The picture that comes in.</summary>
    protected Layer Source { get; private set; } = null!;
    protected Constants C;

    public void Draw(IStage stage, Layer source, in FilterFrame f, IReadOnlyDictionary<string, double> values)
    {
        (_stage, Source) = (stage, source);
        var white = f.WhiteNits > 0 ? f.WhiteNits : 203;
        C = new()
        {
            SrcSize = new(f.SourceWidth, f.SourceHeight), SrcRect = new(f.SourceX, f.SourceY, f.SourceW, f.SourceH), DstRect = new(f.X, f.Y, f.W, f.H),
            From = (int)f.From, To = (int)f.To, White = white, Room = f.To == FrameColour.Sdr ? 1 : Math.Max(1, f.PeakNits / white),
            Time = (float)(f.Time % 3600), Number = (uint)f.Number, M0 = new(1, 0, 0, 0), M1 = new(0, 1, 0, 0), M2 = new(0, 0, 1, 0),
        };
        // Of a film, as many columns as lines give in its shape; of a game, its own.
        C.Grid = new(f.Columns > 0 ? f.Columns : f.SourceW, f.Lines > 0 ? f.Lines : f.SourceH);
        Draw(f, values);
    }

    protected abstract void Draw(in FilterFrame f, IReadOnlyDictionary<string, double> v);

    protected void Step(string shader, Layer to, Layer? source, Layer? a = null, Layer? b = null)
    {
        C.DstSize = new(to.Width, to.Height);
        _stage.Step(shader, C, to, to.Width, to.Height, source, a, b, null);
    }

    /// <summary>The last step, onto the screen.</summary>
    protected void Show(string shader, in FilterFrame f, Layer? source, Layer? a = null, Layer? b = null, bool part = false)
    {
        C.DstSize = new(f.TargetWidth, f.TargetHeight);
        _stage.Step(shader, C, null, f.TargetWidth, f.TargetHeight, source, a, b, part ? (f.X, f.Y, f.W, f.H) : null);
    }

    /// <summary>A layer of this size, made again when the size changed.</summary>
    protected Layer Fit(ref Layer? layer, int width, int height, bool full = false, int sheets = 1)
    {
        if (layer is not null && layer.Width == width && layer.Height == height && layer.Full == full && layer.Sheets == sheets) return layer;
        layer?.Dispose();
        return layer = _stage.Make(width, height, full, sheets);
    }

    public virtual void Dispose() { }
}

/// <summary>Carries out a filter with Direct3D, on one device.</summary>
internal sealed class Pass : IFilterPass, IStage
{
    private sealed class Texture(ID3D11Device device, int width, int height, bool full, int sheets) : Layer(width, height, full, sheets)
    {
        private readonly ID3D11Texture2D[] _textures = [.. Enumerable.Range(0, sheets).Select(_ => device.CreateTexture2D(new Texture2DDescription(full ? Format.R32G32B32A32_Float : Format.R16G16B16A16_Float, (uint)width, (uint)height, 1, 1, BindFlags.RenderTarget | BindFlags.ShaderResource)))];
        public ID3D11RenderTargetView[] Targets => field ??= [.. _textures.Select(t => device.CreateRenderTargetView(t))];
        public ID3D11ShaderResourceView[] Views => field ??= [.. _textures.Select(t => device.CreateShaderResourceView(t))];

        public override void Dispose()
        {
            foreach (var t in Targets) t.Dispose();
            foreach (var v in Views) v.Dispose();
            foreach (var t in _textures) t.Dispose();
        }
    }

    /// <summary>The picture of whoever calls, which is not ours to dispose of.</summary>
    private sealed class Given() : Layer(0, 0, false) { public override void Dispose() { } }

    private static readonly ConcurrentDictionary<string, byte[]> Code = [];
    private static readonly Given Source = new();
    private readonly Recipe _recipe;
    /// <summary>For a filter that can do with less when the graphics card is too slow.</summary>
    public Pace? Pace { get; init; }
    private readonly ID3D11Device _device;
    private readonly ID3D11VertexShader _whole;
    private readonly ID3D11Buffer _constants;
    private readonly ID3D11SamplerState _smooth, _point;
    private readonly ID3D11RasterizerState _solid;
    private readonly Dictionary<string, ID3D11PixelShader> _shaders = [];
    private readonly ID3D11ShaderResourceView?[] _views = new ID3D11ShaderResourceView?[9];
    // For the time of one call.
    private ID3D11DeviceContext _context = null!;
    private ID3D11ShaderResourceView _source = null!;
    private ID3D11RenderTargetView _target = null!;
    /// <summary>For tools/Cost: told after each step.</summary>
    internal static Action<string>? Mark;

    public Pass(nint device, Recipe recipe)
    {
        _recipe = recipe;
        Marshal.AddRef(device);
        _device = new(device);
        _whole = _device.CreateVertexShader(Bytes("Whole"));
        _constants = _device.CreateBuffer(new BufferDescription((uint)Marshal.SizeOf<Constants>(), BindFlags.ConstantBuffer, ResourceUsage.Dynamic, CpuAccessFlags.Write));
        _smooth = _device.CreateSamplerState(new SamplerDescription(Filter.MinMagMipLinear, TextureAddressMode.Clamp));
        _point = _device.CreateSamplerState(new SamplerDescription(Filter.MinMagMipPoint, TextureAddressMode.Clamp));
        _solid = _device.CreateRasterizerState(new RasterizerDescription(CullMode.None, FillMode.Solid));
    }

    private static byte[] Bytes(string name) => Code.GetOrAdd(name, static n =>
    {
        using var s = typeof(Pass).Assembly.GetManifestResourceStream(n)!;
        var b = new byte[s.Length];
        s.ReadExactly(b);
        return b;
    });

    private ID3D11PixelShader Shader(string name) => _shaders.TryGetValue(name, out var s) ? s : _shaders[name] = _device.CreatePixelShader(Bytes(name));

    public void Draw(in FilterFrame f, IReadOnlyDictionary<string, double> values)
    {
        // Borrowed for this call: the wrappers are made without a reference, and must not release one.
        var context = _context = Borrow.Context(f.Context);
        _source = Borrow.View(f.Source);
        _target = Borrow.Target(f.Target);
        try
        {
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
            Pace?.Begin(_device, context, f.Time);
            _recipe.Draw(this, Source, f, values);
            Pace?.End(context);
            // Nothing stays bound, or whoever owns the target could not resize it.
            Array.Clear(_views);
            context.PSSetShaderResources(0, _views!);
            context.OMSetRenderTargets((ID3D11RenderTargetView?)null!);
        }
        finally
        {
            Borrow.Return(_context);
            Borrow.Return(_source);
            Borrow.Return(_target);
        }
    }

    Layer IStage.Make(int width, int height, bool full, int sheets) => new Texture(_device, width, height, full, sheets);

    void IStage.Step(string shader, in Constants c, Layer? to, int width, int height, Layer? source, Layer? a, Layer? b, (float X, float Y, float W, float H)? part)
    {
        var (context, targets) = (_context, to is Texture t ? t.Targets : [_target]);
        var map = context.Map(_constants, MapMode.WriteDiscard);
        unsafe { *(Constants*)map.DataPointer = c; }
        context.Unmap(_constants);
        // The old sources go first: one of them may be the new target.
        Array.Clear(_views);
        context.PSSetShaderResources(0, _views!);
        context.OMSetRenderTargets(targets);
        var (x, y, w, h) = (0f, 0f, (float)width, (float)height);
        if (part is { } p && (p.X >= 1 || p.Y >= 1 || p.X + p.W <= width - 1 || p.Y + p.H <= height - 1))
        {
            context.ClearRenderTargetView(targets[0], new Color4(0, 0, 0, 1));
            (x, y) = (MathF.Max(0, MathF.Floor(p.X)), MathF.Max(0, MathF.Floor(p.Y)));
            (w, h) = (MathF.Min(width, MathF.Ceiling(p.X + p.W)) - x, MathF.Min(height, MathF.Ceiling(p.Y + p.H)) - y);
        }
        context.RSSetViewport(new Viewport(x, y, w, h));
        // The first textures of all three, and then the others of A and of B.
        _views[0] = View(source, 0);
        for (var i = 0; i < 4; i++) (_views[i == 0 ? 1 : 2 + i], _views[i == 0 ? 2 : 5 + i]) = (View(a, i), View(b, i));
        context.PSSetShaderResources(0, _views!);
        context.PSSetShader(Shader(shader));
        context.Draw(3, 0);
        Mark?.Invoke(shader);

        ID3D11ShaderResourceView? View(Layer? l, int sheet) => l is null || sheet >= l.Sheets ? null : l is Texture own ? own.Views[sheet] : _source;
    }

    public void Dispose()
    {
        _recipe.Dispose();
        Pace?.Dispose();
        foreach (var s in _shaders.Values) s.Dispose();
        _whole.Dispose();
        _constants.Dispose();
        _smooth.Dispose();
        _point.Dispose();
        _solid.Dispose();
        _device.Dispose();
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
